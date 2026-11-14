using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Power, water, sewage and rubbish collection run through the roads. Roads that touch form one network;
/// a plant serves the network of the road it stands by, up to its capacity. A lot is served when the road it
/// faces belongs to a network with enough of that utility. When demand is higher than capacity, part of the
/// network goes without (the same lots each time, so it doesn't flicker).
/// Flood pumps still work by radius (ServiceSystem), as they protect an area, not a pipe.
/// </summary>
public class Utilities : MonoBehaviour
{
    public enum U { Power, Water, Sewage, Rubbish }
    public const int Count = 4;
    public static readonly string[] Names = { "power", "water", "sewage", "rubbish" };

    public static Utilities Instance;
    void Awake() { Instance = this; }

    /// <summary>Which utility a building makes, and how much (in "loads": a level-1 lot uses 1, level 3 uses 3).</summary>
    public static bool Supplies(Tool t, out U u, out float cap)
    {
        u = U.Power; cap = 0f;
        switch (t)
        {
            case Tool.Power: u = U.Power; cap = 1500f; return true;
            case Tool.WindPower: u = U.Power; cap = 250f * Future.RenewableMult; return true;
            case Tool.SolarPower: u = U.Power; cap = 150f * Future.RenewableMult; return true;
            case Tool.Water: u = U.Water; cap = 500f; return true;
            case Tool.WaterPump: u = U.Water; cap = 2000f; return true;
            case Tool.Sewage: u = U.Sewage; cap = 2000f; return true;
            case Tool.Recycling: u = U.Rubbish; cap = 2000f; return true;
            default: return false;
        }
    }

    public static bool IsNetworkTool(Tool t) { return Supplies(t, out _, out _); }

    /// <summary>The utility a tool's overlay should show (or -1).</summary>
    public static int OverlayFor(Tool t) { return Supplies(t, out U u, out _) ? (int)u : -1; }

    // ---------- the road network ----------
    const float GridCell = 20f;
    static readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();   // cell -> packed (path << 16 | point)
    static int[] parent = new int[0];
    static int builtFor = -1, builtPts = -1;

    static long Key(int cx, int cz) { return ((long)cx << 32) ^ (uint)cz; }

    static int Find(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
    static void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

    /// <summary>Rebuilds which roads are joined. Cheap enough to run whenever the roads change.</summary>
    static void BuildNetwork()
    {
        var paths = GameState.roadPaths;
        if (builtFor == paths.Count && builtPts == GameState.roadPts.Count) return;
        builtFor = paths.Count; builtPts = GameState.roadPts.Count;
        grid.Clear();
        parent = new int[paths.Count];
        for (int i = 0; i < paths.Count; i++) parent[i] = i;
        for (int p = 0; p < paths.Count; p++)
        {
            var pts = paths[p];
            for (int k = 0; k < pts.Length && k < 65535; k++)
            {
                long key = Key(Mathf.FloorToInt(pts[k].x / GridCell), Mathf.FloorToInt(pts[k].z / GridCell));
                if (!grid.TryGetValue(key, out var l)) { l = new List<int>(); grid[key] = l; }
                l.Add((p << 16) | k);
            }
        }
        // roads that come within a few metres of each other (ends meeting, or crossing) are one network
        for (int p = 0; p < paths.Count; p++)
        {
            var pts = paths[p];
            for (int k = 0; k < pts.Length; k++)
            {
                Vector3 a = pts[k];
                int cx = Mathf.FloorToInt(a.x / GridCell), cz = Mathf.FloorToInt(a.z / GridCell);
                for (int dx = -2; dx <= 2; dx++)
                    for (int dz = -2; dz <= 2; dz++)
                    {
                        if (!grid.TryGetValue(Key(cx + dx, cz + dz), out var l)) continue;
                        foreach (int packed in l)
                        {
                            int q = packed >> 16;
                            if (q == p || Find(q) == Find(p)) continue;
                            // distance to the road's centre line on either side of this sample (samples can be far apart)
                            var qp = paths[q]; int k2 = packed & 0xffff;
                            float d = SegDist(a, qp[k2], qp[Mathf.Min(k2 + 1, qp.Length - 1)]);
                            if (k2 > 0) d = Mathf.Min(d, SegDist(a, qp[k2 - 1], qp[k2]));
                            if (d < 4.0f) Union(p, q);
                        }
                    }
            }
        }
    }

    static float SegDist(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 P = new Vector2(p.x, p.z), A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z);
        Vector2 ab = B - A; float len = ab.sqrMagnitude;
        float t = len < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(P - A, ab) / len);
        return Vector2.Distance(P, A + ab * t);
    }

    /// <summary>Network id of the road nearest to a point (within maxDist), or -1.</summary>
    public static int NetworkAt(Vector3 pos, float maxDist)
    {
        BuildNetwork();
        var paths = GameState.roadPaths;
        int cx = Mathf.FloorToInt(pos.x / GridCell), cz = Mathf.FloorToInt(pos.z / GridCell);
        int reach = Mathf.CeilToInt(maxDist / GridCell);
        float best = maxDist * maxDist; int bestPath = -1;
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
            {
                if (!grid.TryGetValue(Key(cx + dx, cz + dz), out var l)) continue;
                foreach (int packed in l)
                {
                    int p = packed >> 16;
                    if (p >= paths.Count || (packed & 0xffff) >= paths[p].Length) continue;   // the grid can lag a road edit by a frame
                    Vector3 b = paths[p][packed & 0xffff];
                    float ddx = pos.x - b.x, ddz = pos.z - b.z, d = ddx * ddx + ddz * ddz;
                    if (d < best) { best = d; bestPath = p; }
                }
            }
        return bestPath < 0 ? -1 : Find(bestPath);
    }

    // ---------- supply and demand, worked out once a day by the zone system ----------
    static readonly Dictionary<int, float[]> capacity = new Dictionary<int, float[]>();
    static readonly Dictionary<int, float[]> load = new Dictionary<int, float[]>();
    static readonly Dictionary<int, float[]> share = new Dictionary<int, float[]>();

    public static void BeginDay()
    {
        BuildNetwork();
        capacity.Clear(); load.Clear(); share.Clear();
        foreach (var s in GameState.services)
        {
            if (!Supplies(s.kind, out U u, out float cap)) continue;
            int net = NetworkAt(s.pos, 60f);
            if (net < 0) continue;
            if (!capacity.TryGetValue(net, out var c)) { c = new float[Count]; capacity[net] = c; }
            c[(int)u] += cap;
        }
    }

    public static void AddLoad(int net, float amount)
    {
        if (net < 0) return;
        if (!load.TryGetValue(net, out var l)) { l = new float[Count]; load[net] = l; }
        for (int i = 0; i < Count; i++) l[i] += amount;
    }

    public static void EndDay()
    {
        foreach (var kv in load)
        {
            capacity.TryGetValue(kv.Key, out var cap);
            var f = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                float c = cap != null ? cap[i] : 0f;
                f[i] = kv.Value[i] <= 0f ? 1f : Mathf.Clamp01(c / kv.Value[i]);
            }
            share[kv.Key] = f;
        }
    }

    /// <summary>Does the lot at this network get this utility? 'stable' is a per-lot number so shortages hit the same lots.</summary>
    public static bool Served(U u, int net, int stable)
    {
        if (!Eras.Needs(Names[(int)u])) return true;        // earlier eras: wells, cesspits, candles
        if (u == U.Power && GameState.blackout) return false;
        if (net < 0) return false;
        if (!share.TryGetValue(net, out var f))
        {
            // a lot that wasn't counted yet: served if its network has any of that utility
            return capacity.TryGetValue(net, out var c) && c[(int)u] > 0f;
        }
        float pick = (Mathf.Abs(stable * 7919 + 13) % 1000) / 1000f;
        return pick < f[(int)u];
    }

    /// <summary>Does this network have any plant of that utility (for the overlay)?</summary>
    public static bool HasSupply(U u, int net)
    {
        return net >= 0 && capacity.TryGetValue(net, out var c) && c[(int)u] > 0f;
    }

    /// <summary>Is there any source of this utility in town (for goals and hints)?</summary>
    public static bool AnySource(U u)
    {
        foreach (var s in GameState.services) if (Supplies(s.kind, out U k, out _) && k == u) return true;
        return false;
    }

    // ---------- overlay: connected roads green, unconnected red, while a utility tool is in hand ----------
    GameObject goodGo, badGo;
    Mesh goodMesh, badMesh;
    int shownFor = -2, shownRoads = -1, shownServices = -1;
    float refresh;

    void Start()
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material Make(Color c) { var m = sh != null ? new Material(sh) : Mats.Make(c); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); return m; }
        goodGo = MakeOverlay("UtilityOverlayGood", Make(new Color(0.30f, 0.85f, 0.45f)), out goodMesh);
        badGo = MakeOverlay("UtilityOverlayBad", Make(new Color(0.92f, 0.30f, 0.25f)), out badMesh);
    }

    GameObject MakeOverlay(string name, Material m, out Mesh mesh)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(false);
        return go;
    }

    void Update()
    {
        int u = OverlayFor(GameState.tool);
        if (u < 0 || GameState.photoMode) { if (goodGo != null) { goodGo.SetActive(false); badGo.SetActive(false); } shownFor = -2; return; }
        refresh -= Time.unscaledDeltaTime;
        if (shownFor == u && shownRoads == GameState.roadPts.Count && shownServices == GameState.services.Count && refresh > 0f) return;
        shownFor = u; shownRoads = GameState.roadPts.Count; shownServices = GameState.services.Count; refresh = 1.5f;
        BeginDayIfNeeded();
        BuildOverlay((U)u);
        goodGo.SetActive(true); badGo.SetActive(true);
    }

    static void BeginDayIfNeeded() { BuildNetwork(); RecountCapacity(); }

    static void RecountCapacity()
    {
        capacity.Clear();
        foreach (var s in GameState.services)
        {
            if (!Supplies(s.kind, out U u, out float cap)) continue;
            int net = NetworkAt(s.pos, 60f);
            if (net < 0) continue;
            if (!capacity.TryGetValue(net, out var c)) { c = new float[Count]; capacity[net] = c; }
            c[(int)u] += cap;
        }
    }

    void BuildOverlay(U u)
    {
        var gv = new List<Vector3>(); var gt = new List<int>();
        var bv = new List<Vector3>(); var bt = new List<int>();
        var paths = GameState.roadPaths;
        for (int p = 0; p < paths.Count; p++)
        {
            bool ok = HasSupply(u, Find(p));
            var v = ok ? gv : bv; var t = ok ? gt : bt;
            var pts = paths[p];
            for (int k = 0; k + 1 < pts.Length; k++)
            {
                Vector3 a = pts[k], b = pts[k + 1];
                Vector3 d = b - a; d.y = 0f;
                if (d.sqrMagnitude < 0.0001f) continue;
                Vector3 side = new Vector3(d.z, 0f, -d.x).normalized * 0.9f;
                float ya = Terra.RoadHeight(a.x, a.z) + 0.45f, yb = Terra.RoadHeight(b.x, b.z) + 0.45f;
                int s = v.Count;
                v.Add(new Vector3(a.x, ya, a.z) - side); v.Add(new Vector3(a.x, ya, a.z) + side);
                v.Add(new Vector3(b.x, yb, b.z) + side); v.Add(new Vector3(b.x, yb, b.z) - side);
                t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3);
                t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2);   // both faces
            }
        }
        goodMesh.Clear(); goodMesh.SetVertices(gv); goodMesh.SetTriangles(gt, 0); goodMesh.RecalculateBounds();
        badMesh.Clear(); badMesh.SetVertices(bv); badMesh.SetTriangles(bt, 0); badMesh.RecalculateBounds();
    }
}
