using System.Collections.Generic;
using UnityEngine;

/// <summary>A building that once stood on a site.</summary>
[System.Serializable]
public class PastBuilding
{
    public int built, gone, era;
    public int zone, level, seed;      // zone + 1 (0 = not recorded, in saves before the time-lapse; 99 = a public building)
    public string type = "", why = "";
}

/// <summary>
/// What stood on each 8 m site over the centuries. When a building is pulled down, burns, is washed away or is
/// abandoned, its record is summarised here instead of being forgotten, so the town can later answer "what was
/// here before?" (inspector, heritage, the time-lapse). Keyed by the same 8 m cells as the zone grid; public
/// buildings use the cell they stand in. Saved with the town.
/// </summary>
public static class SiteLedger
{
    public const float Cell = 8f;
    public const int MaxPerSite = 16;

    [System.Serializable] public class SiteSave { public int x, y; public List<PastBuilding> past; }

    static readonly Dictionary<Vector2Int, List<PastBuilding>> sites = new Dictionary<Vector2Int, List<PastBuilding>>();
    static readonly List<PastBuilding> none = new List<PastBuilding>();

    public static Vector2Int CellOf(Vector3 world) { return new Vector2Int(Mathf.FloorToInt(world.x / Cell), Mathf.FloorToInt(world.z / Cell)); }

    public static void Reset() { sites.Clear(); }
    public static int Count { get { int n = 0; foreach (var l in sites.Values) n += l.Count; return n; } }

    public static IEnumerable<KeyValuePair<Vector2Int, List<PastBuilding>>> All { get { return sites; } }

    public static void Add(Vector2Int cell, BuildingRecord r, string why, int zone = 98, int level = 1, int seed = 0)
    {
        if (r == null || !r.Valid) return;
        if (!sites.TryGetValue(cell, out var l)) sites[cell] = l = new List<PastBuilding>();
        l.Add(new PastBuilding { built = r.built, gone = BuildingRecord.Now, era = r.era, type = r.type, why = why, zone = zone + 1, level = level, seed = seed });
        if (l.Count > MaxPerSite) l.RemoveAt(0);
    }

    public static List<PastBuilding> At(Vector2Int cell) { return sites.TryGetValue(cell, out var l) ? l : none; }

    public static SiteSave[] Export()
    {
        var o = new List<SiteSave>();
        foreach (var kv in sites) if (kv.Value.Count > 0) o.Add(new SiteSave { x = kv.Key.x, y = kv.Key.y, past = kv.Value });
        return o.ToArray();
    }

    public static void Import(SiteSave[] list)
    {
        sites.Clear();
        if (list == null) return;
        foreach (var s in list)
        {
            if (s == null || s.past == null) continue;
            var l = new List<PastBuilding>();
            foreach (var p in s.past) if (p != null) { if (p.type == null) p.type = ""; if (p.why == null) p.why = ""; l.Add(p); }
            if (l.Count > MaxPerSite) l.RemoveRange(0, l.Count - MaxPerSite);
            if (l.Count > 0) sites[new Vector2Int(s.x, s.y)] = l;
        }
    }
}
