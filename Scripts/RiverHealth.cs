using UnityEngine;

/// <summary>
/// How clean the river is. Works on the river bank and the town's sewage (before there are sewage works) foul it; reed
/// beds and sewage works clean it. A foul river turns brown and stinks: people are unhappier, and the Town Chronicle
/// records the worst summer and, later, the return of the fish.
///
/// F: English rivers through industrial towns were open sewers by the mid-19th century (the "Great Stink" of 1858 in
/// London); the Rivers Pollution Prevention Act came in 1876, and most towns built sewage works from the 1870s on.
/// Rivers recovered slowly in the late 20th century as heavy industry closed and treatment improved.
/// G: a health score from 0 (foul) to 100 (clean), worked out every few seconds. See docs/research/12_STREETS_RIVER.md.
/// </summary>
public class RiverHealth : MonoBehaviour
{
    public static float Health = 100f;
    public static float ApprovalPenalty { get { return Health < 60f ? (60f - Health) / 10f : 0f; } }
    public static string Word { get { return Health > 80f ? "clean" : Health > 60f ? "fair" : Health > 35f ? "dirty" : "foul"; } }

    Material water; Color clean; float smooth = 0.94f;
    float timer; bool foulTold, cleanTold, wasFoul;
    public static float lastLoad;

    void Start()
    {
        var go = GameObject.Find("Water");
        if (go != null)
        {
            water = go.GetComponent<Renderer>().sharedMaterial;
            if (water != null && water.HasProperty("_BaseColor")) clean = water.GetColor("_BaseColor");
            else if (water != null) clean = water.color;
        }
        Health = 100f;
    }

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 3f;
        float load = 0f;
        int year = Eras.On ? Eras.Year : 2026;
        if (ZoneSystem.Instance != null)
            ZoneSystem.Instance.EachBuilding((pos, zone, level, rec) =>
            {
                if (zone == Tool.Industrial && Terra.RiverDist(pos.x, pos.z) < 90f) load += 1.5f * level * (year >= 1970 ? 0.4f : 1f);   // pollution laws and cleaner industry after 1970
            });
        foreach (var s in GameState.services)
        {
            if (Terra.RiverDist(s.pos.x, s.pos.z) > 90f) continue;
            if (s.kind == Tool.Foundry || s.kind == Tool.Brickworks || s.kind == Tool.Glassworks || s.kind == Tool.CementWorks) load += 3f;
            if (s.kind == Tool.ReedBed) load -= 2f;
        }
        // the town's sewage: little in a small medieval town, a great deal once towns grew and piped it to the river
        bool works = GameState.HasService(Tool.Sewage);
        float people = GameState.population;
        load += works ? people / 2500f : year < 1700 ? people / 1200f : people / 300f;
        lastLoad = load;
        float target = Mathf.Clamp(100f - load * 2.2f, 5f, 100f);
        Health = Mathf.MoveTowards(Health, target, 4f);
        if (TimeLapse.Active) return;
        if (water != null)
        {
            float f = Mathf.Pow(1f - Health / 100f, 1.2f);
            Color c = Color.Lerp(clean, new Color(0.17f, 0.15f, 0.07f), f);
            if (water.HasProperty("_BaseColor")) water.SetColor("_BaseColor", c); else water.color = c;
            if (water.HasProperty("_Smoothness")) water.SetFloat("_Smoothness", Mathf.Lerp(smooth, 0.62f, f));
        }
        if (!Eras.On || GameState.demo) return;
        if (Health < 35f && !foulTold)
        {
            foulTold = true; wasFoul = true;
            Chronicle.Add(Chronicle.Kind.Civic, year >= 1840 && year < 1900
                ? "A hot, dry summer, and the river through " + Town.Name + " stank: works and privies emptied into it, and people held handkerchiefs to their faces on the bridge. The council talked of building sewage works."
                : "The river through " + Town.Name + " ran brown and foul, and nobody would drink from it or fish in it.");
        }
        if (wasFoul && Health > 75f && !cleanTold)
        {
            cleanTold = true;
            Chronicle.Add(Chronicle.Kind.Civic, "Fish were seen again in the river at " + Town.Name + ", for the first time in living memory.");
        }
    }
}
