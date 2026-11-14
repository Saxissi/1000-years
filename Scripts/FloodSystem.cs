using UnityEngine;

/// <summary>
/// Now and then the river floods: a warning first, then the water rises over the low ground beside it.
/// Buildings in the water are damaged unless a pump covers them. Floods are likelier in spring and in rain.
/// For testing, put "flood" in test.txt.
/// </summary>
public class FloodSystem : MonoBehaviour
{
    // metres above the normal river at the peak; the valley floor is only just above it. In the green age the river runs higher
    static float Peak { get { return Eras.On && Eras.Current >= Eras.Modern ? 1.9f : 1.5f; } }

    Transform water;
    int phase;          // 0 calm, 1 warning, 2 rising, 3 peak, 4 falling
    float t, cooldown = 200f;

    void Start()
    {
        var go = GameObject.Find("Water");
        if (go != null) water = go.transform;
        if (DevSettings.TestHas("flood")) cooldown = 14f;
    }

    /// <summary>How far the river is above its normal level right now (0 .. 1.5 m).</summary>
    public static float Rise;

    void SetLevel(float rise)
    {
        Rise = rise;
        if (water == null) return;
        var p = water.position; p.y = Terra.WaterLevel + rise; water.position = p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        switch (phase)
        {
            case 0:
                bool wet = GameState.season == 0 || GameState.weather == 1;
                if (!GameState.disasters) break;
                cooldown -= dt * (wet ? 2f : 0.6f);
                if (cooldown <= 0f && (GameState.population > 300 || GameState.demo))
                {
                    phase = 1; t = 18f; GameState.floodState = 1;
                    GameState.Disaster("Flood warning! The river is rising", new Vector3(Terra.RiverX(20f), 0f, 20f));
                }
                break;
            case 1:
                t -= dt;
                if (t <= 0f) { phase = 2; t = 12f; GameState.floodState = 2; }
                break;
            case 2:
                t -= dt;
                SetLevel(Mathf.Lerp(0f, Peak, 1f - Mathf.Clamp01(t / 12f)));
                if (t <= 0f) { phase = 3; t = 20f; Hit(); }
                break;
            case 3:
                t -= dt;
                if (t <= 0f) { phase = 4; t = 12f; }
                break;
            case 4:
                t -= dt;
                SetLevel(Mathf.Lerp(Peak, 0f, 1f - Mathf.Clamp01(t / 12f)));
                if (t <= 0f)
                {
                    phase = 0; GameState.floodState = 0; SetLevel(0f);
                    cooldown = Random.Range(240f, 400f);
                    GameState.Toast("The flood has gone down");
                }
                break;
        }
    }

    void Hit()
    {
        if (ZoneSystem.Instance == null) return;
        int dmg = ZoneSystem.Instance.FloodHit(Terra.WaterLevel + Peak, out int saved);
        GameState.floodDamaged += dmg;
        GameState.Log("Flood: " + dmg + " buildings damaged, " + saved + " saved by pumps");
        if (dmg == 0 && saved > 0)
            Chronicle.AddFirst(Chronicle.FirstFloodDefence, Chronicle.Kind.Flood, "The flood pumps held: the river reached " + saved + (saved == 1 ? " building" : " buildings") + " and damaged none.");
        Chronicle.Add(Chronicle.Kind.Flood,
            dmg > 0 ? "The river burst its banks. " + dmg + (dmg == 1 ? " building was" : " buildings were") + " damaged" + (saved > 0 ? ", and pumps saved " + saved + "." : ".")
          : saved > 0 ? "The river flooded, but the pumps kept " + saved + (saved == 1 ? " building" : " buildings") + " dry."
          : "The river flooded the low meadows, but reached no buildings.");
        if (dmg > 0) GameState.Toast("Flood! " + dmg + " buildings damaged" + (saved > 0 ? ", pumps saved " + saved : ""));
        else if (saved > 0) GameState.Toast("Your pumps saved " + saved + " buildings");
        else GameState.Toast("The flood reached no buildings");
    }
}
