using System.Reflection;
using UnityEngine;

/// <summary>
/// Development only (test.txt "streets"): lays streets that are not square to the grid on the open ground north of
/// the town (a diagonal street with a cross street meeting it, and a curved street) and puts up houses and shops
/// along them, to check that they form continuous frontages with proper corners (Frontage).
/// </summary>
public class DevStreets : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!DevSettings.TestHas("streets")) return;
        new GameObject("DevStreets").AddComponent<DevStreets>();
    }

    static readonly Vector3[][] Streets =
    {
        new[] { new Vector3(-80f, 0f, 210f), new Vector3(-45f, 0f, 232.5f), new Vector3(-10f, 0f, 255f) },   // diagonal, south-west half
        new[] { new Vector3(-10f, 0f, 255f), new Vector3(25f, 0f, 277.5f), new Vector3(60f, 0f, 300f) },     // diagonal, north-east half
        new[] { new Vector3(-10f, 0f, 255f), new Vector3(-25f, 0f, 277.5f), new Vector3(-40f, 0f, 300f) },   // cross street, north
        new[] { new Vector3(-10f, 0f, 255f), new Vector3(7.5f, 0f, 230f), new Vector3(25f, 0f, 205f) },      // cross street, south
        new[] { new Vector3(40f, 0f, 350f), new Vector3(95f, 0f, 300f), new Vector3(150f, 0f, 350f) },       // a curved street
    };

    System.Collections.IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(6f);
        var roads = FindFirstObjectByType<RoadTool>();
        var zones = ZoneSystem.Instance;
        if (roads == null || zones == null) { Debug.LogWarning("[streets] no road tool or zone system"); yield break; }
        var commit = typeof(RoadTool).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic);
        if (commit == null) { Debug.LogWarning("[streets] RoadTool.Commit not found"); yield break; }
        float money = GameState.money;
        GameState.money = 1e9f;
        if (TreeSystem.Instance != null)
            for (float x = -120f; x <= 190f; x += 8f) for (float z = 180f; z <= 380f; z += 8f) TreeSystem.Instance.Clear(new Vector3(x, 0f, z), 6f);
        foreach (var s in Streets) commit.Invoke(roads, new object[] { s[0], s[1], s[2], false });
        yield return null;

        // houses on every cell the streets can serve; a shop now and then, and on the corners
        int placed = 0, n = 0;
        for (float x = -116f; x <= 186f; x += 8f)
            for (float z = 180f; z <= 380f; z += 8f)
            {
                Vector3 p = new Vector3(Mathf.Floor(x / 8f) * 8f + 4f, 0f, Mathf.Floor(z / 8f) * 8f + 4f);
                float d = GameState.DistToRoad(p);
                if (d < 10f || d > 27f) continue;
                n++;
                Tool zone = (n % 7 == 0) ? Tool.Commercial : Tool.Residential;
                if (zones.Place(p, zone, 1 + (n % 3 == 0 ? 2 : 1), out _)) placed++;
                if (placed % 20 == 0) yield return null;
            }
        GameState.money = money;
        Debug.Log("[streets] laid " + Streets.Length + " streets and put up " + placed + " buildings");
        // look at the crossing ("streets curve" looks at the curved street instead)
        var rc = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null;
        if (rc != null)
        {
            bool curve = DevSettings.TestHas("curve");
            rc.focus = curve ? new Vector3(95f, 0f, 318f) : new Vector3(-10f, 0f, 255f);
            rc.distance = DevSettings.TestHas("far") ? 160f : 80f; rc.pitch = 52f; rc.yaw = curve ? 0f : 33f;
        }
    }
}
