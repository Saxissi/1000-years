using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hedgerows along country roads, with the odd hedgerow tree and gaps for field gates.
///
/// F: the open fields of the Norman and medieval manor had no hedges between the strips; Tudor enclosure for sheep
/// and then parliamentary enclosure (mostly 1750–1850) hedged the fields and the lanes between them with hawthorn,
/// often with oak or ash standards left to grow as trees. G: before 1485 there are no roadside hedges; Tudor lanes are
/// hedged in places; from 1714 nearly every country road is. Hedges keep clear of zoned lots, the river and junctions,
/// and come and go as the town grows (see docs/research/12_STREETS_RIVER.md).
/// </summary>
public class Roadside : MonoBehaviour
{
    public static readonly List<Vector3> Dirty = new List<Vector3>();   // lots zoned or cleared since the last look
    readonly Dictionary<Vector3[], GameObject> hedges = new Dictionary<Vector3[], GameObject>();
    readonly Queue<Vector3[]> todo = new Queue<Vector3[]>();
    static Material hedgeMat, hedgeDark;
    int style = -1, hiddenSeen = -1, roadsSeen = -1;
    float timer;

    /// <summary>0 no hedges, 1 some (Tudor enclosure), 2 nearly everywhere (Georgian enclosure and after).</summary>
    public static int StyleFor(int year, bool eras)
    {
        if (!eras) return 2;
        return year < 1485 ? 0 : year < 1714 ? 1 : 2;
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < 0.5f) return;
        timer = 0f;
        HedgeMats();
        int st = StyleFor(TimeLapse.ShownYear, Eras.On || TimeLapse.Active);
        var paths = GameState.roadPaths;
        if (st != style)
        {
            style = st;
            Clear();
        }
        // roads that were removed lose their hedges (looked at only when the roads have changed)
        if (roadsSeen != GameState.roadVersion)
        {
            roadsSeen = GameState.roadVersion;
            var live = new HashSet<Vector3[]>(paths);
            var gone = new List<Vector3[]>();
            foreach (var kv in hedges) if (!live.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var g in gone) { Kill(hedges[g]); hedges.Remove(g); }
        }
        if (hiddenSeen != RoadTool.HiddenVersion)
        {
            hiddenSeen = RoadTool.HiddenVersion;
            foreach (var kv in hedges) if (kv.Value != null) kv.Value.SetActive(!RoadTool.HiddenPaths.Contains(kv.Key));
        }
        if (style == 0) { Dirty.Clear(); return; }
        // lots zoned or cleared near a road: its hedges are worked out again
        if (Dirty.Count > 0)
        {
            foreach (var p in paths)
            {
                if (!hedges.ContainsKey(p)) continue;
                bool near = false;
                foreach (var d in Dirty) { if (Near(p, d, 22f)) { near = true; break; } }
                if (near && !todo.Contains(p)) todo.Enqueue(p);
            }
            Dirty.Clear();
        }
        foreach (var p in paths) if (!hedges.ContainsKey(p) && !todo.Contains(p)) todo.Enqueue(p);
        for (int n = 0; n < 6 && todo.Count > 0; n++)
        {
            var p = todo.Dequeue();
            if (!paths.Contains(p)) continue;
            if (hedges.TryGetValue(p, out var old)) Kill(old);
            hedges[p] = Build(p);
            if (RoadTool.HiddenPaths.Contains(p)) hedges[p].SetActive(false);
        }
    }

    void Clear()
    {
        foreach (var g in hedges.Values) Kill(g);
        hedges.Clear(); todo.Clear();
    }

    static void Kill(GameObject g) { if (g == null) return; BuildingFactory.FreeMeshes(g); Destroy(g); }

    static bool Near(Vector3[] p, Vector3 at, float r)
    {
        float rr = r * r;
        for (int i = 0; i < p.Length; i++) { float dx = p[i].x - at.x, dz = p[i].z - at.z; if (dx * dx + dz * dz < rr) return true; }
        return false;
    }

    static bool Clear(Vector3 pos)
    {
        if (Terra.RiverDist(pos.x, pos.z) < 22f || Terra.Height(pos.x, pos.z) < Terra.WaterLevel + 0.8f) return false;
        if (Bridges.Count > 0 && Bridges.TryHeight(pos.x, pos.z, out _)) return false;
        if (ZoneSystem.Instance != null && ZoneSystem.Instance.PlotNear(pos, 9f)) return false;
        foreach (var s in GameState.services) if ((s.pos - pos).sqrMagnitude < 18f * 18f) return false;
        Vector3 road = GameState.NearestRoadPoint(pos);
        road.y = pos.y;
        return (road - pos).sqrMagnitude > 5.2f * 5.2f;          // not across another road
    }

    GameObject Build(Vector3[] p)
    {
        var root = new GameObject("Hedgerow");
        root.transform.SetParent(transform, false);
        var v = new List<Vector3>(); var t = new List<int>();
        var vd = new List<Vector3>(); var td = new List<int>();
        float acc = 0f, along = 0f;
        Vector3 start = p[0], end = p[p.Length - 1];
        int trees = 0;
        for (int k = 1; k < p.Length; k++)
        {
            Vector3 a = p[k - 1], b = p[k];
            Vector3 d = b - a; d.y = 0f; float len = d.magnitude;
            if (len < 0.01f) continue;
            d /= len;
            Vector3 right = new Vector3(d.z, 0f, -d.x);
            for (float u = 0f; u < len; u += 3f)
            {
                acc += 3f; along += 3f;
                Vector3 c = a + d * u;
                if ((c - start).sqrMagnitude < 12f * 12f || (c - end).sqrMagnitude < 12f * 12f) continue;   // keep junctions open
                for (int side = -1; side <= 1; side += 2)
                {
                    int stretch = Mathf.FloorToInt(along / 24f) * 2 + (side > 0 ? 1 : 0);
                    int h = Hash(p.Length * 31 + stretch, (int)(start.x * 7f + start.z * 13f));
                    if (style == 1 && h % 10 >= 4) continue;                   // Tudor: some lanes hedged, most still open
                    if (style == 2 && h % 10 == 0) continue;
                    if (Hash(Mathf.FloorToInt(along / 3f), stretch) % 23 == 0) continue;   // a field gate
                    Vector3 pos = c + right * side * 7.6f;
                    if (!Clear(pos)) continue;
                    pos.y = Terra.Height(pos.x, pos.z);
                    int hh = Hash(Mathf.FloorToInt(along), side + 7);
                    float height = 1.25f + (hh % 7) * 0.07f, width = 1.0f + (hh % 3) * 0.12f;
                    bool dark = hh % 4 == 0;
                    Box(dark ? vd : v, dark ? td : t, pos, d, right, 3.3f, height, width);
                    // a hawthorn hedge often keeps an oak or ash every so often
                    if (hh % 17 == 0 && trees < 6 && TreeSystem.Realistic)
                    {
                        var tr = Nature.Spawn(Nature.Kind.Broadleaf, 7.5f + (hh % 5), hh % 4);
                        tr.transform.SetParent(root.transform, true);
                        tr.transform.position = pos;
                        trees++;
                    }
                }
            }
        }
        Add(root, v, t, hedgeMat);
        Add(root, vd, td, hedgeDark);
        return root;
    }

    static int Hash(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 0x5bd1e995; return (h ^ (h >> 15)) & 0x7fffffff; } }

    /// <summary>A hedge block: a box with a rounded-looking top (the top is narrower than the base).</summary>
    static void Box(List<Vector3> v, List<int> t, Vector3 c, Vector3 fwd, Vector3 right, float len, float h, float w)
    {
        Vector3 f = fwd * len * 0.5f, r = right * w * 0.5f, rt = right * w * 0.32f, up = Vector3.up * h;
        Vector3 down = Vector3.down * 0.3f;
        Vector3[] q =
        {
            c - f - r + down, c + f - r + down, c + f + r + down, c - f + r + down,
            c - f - rt + up, c + f - rt + up, c + f + rt + up, c - f + rt + up,
        };
        int[][] faces = { new[] { 0, 1, 5, 4 }, new[] { 2, 3, 7, 6 }, new[] { 4, 5, 6, 7 }, new[] { 3, 0, 4, 7 }, new[] { 1, 2, 6, 5 } };
        Vector3 mid = c + up * 0.4f;
        foreach (var fc in faces)
        {
            int i = v.Count;
            Vector3 a = q[fc[0]], b = q[fc[1]], cc = q[fc[2]], dd = q[fc[3]];
            v.Add(a); v.Add(b); v.Add(cc); v.Add(dd);
            Vector3 outward = (a + b + cc + dd) * 0.25f - mid;
            if (Vector3.Dot(Vector3.Cross(b - a, cc - a), outward) > 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }
    }

    /// <summary>Hedge materials: a leafy face (layered small leaves, dark gaps), in two shades for variety.</summary>
    static void HedgeMats()
    {
        if (hedgeMat != null) return;
        if (Resources.Load<Texture2D>("PBR/Hedge_BaseColor") != null)
        {
            hedgeMat = BuildingFactory.Photo("Hedge", Vector2.one, new Color(1.05f, 1.05f, 1.0f));
            hedgeDark = BuildingFactory.Photo("Hedge", Vector2.one, new Color(0.82f, 0.86f, 0.8f));
        }
        else { hedgeMat = Mats.Make(new Color(0.19f, 0.30f, 0.12f)); hedgeDark = Mats.Make(new Color(0.15f, 0.24f, 0.10f)); }
    }

    /// <summary>World-placed texture coordinates (1.5 m a tile): sides run along the hedge, tops lie flat. Every face
    /// has its own four corners, so the face's direction decides.</summary>
    static List<Vector2> HedgeUV(List<Vector3> v, Vector3 offset)
    {
        var uv = new List<Vector2>(v.Count);
        for (int i = 0; i + 3 < v.Count; i += 4)
        {
            Vector3 n = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).normalized;
            Vector3 tng = Mathf.Abs(n.y) > 0.7f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized;
            Vector3 bt = Mathf.Abs(n.y) > 0.7f ? Vector3.forward : Vector3.up;
            for (int k = 0; k < 4; k++) { Vector3 p = v[i + k] + offset; uv.Add(new Vector2(Vector3.Dot(p, tng), Vector3.Dot(p, bt)) / 1.5f); }
        }
        while (uv.Count < v.Count) uv.Add(Vector2.zero);
        return uv;
    }

    /// <summary>A short clipped hedge from a to b (world points on the ground), for plot boundaries.</summary>
    public static GameObject HedgeLine(Transform parent, Vector3 a, Vector3 b, float height, float width, bool dark)
    {
        HedgeMats();
        var v = new List<Vector3>(); var t = new List<int>();
        Vector3 d = b - a; d.y = 0f; float len = d.magnitude;
        if (len < 0.1f) return null;
        d /= len;
        Vector3 right = new Vector3(d.z, 0f, -d.x), c = (a + b) * 0.5f;
        c.y = Mathf.Min(a.y, b.y);
        Box(v, t, Vector3.zero, d, right, len, height, width);
        var go = new GameObject("Hedge");
        go.transform.SetParent(parent, true);
        go.transform.position = c;
        var mesh = new Mesh { name = "gen" };
        mesh.SetVertices(v); mesh.SetUVs(0, HedgeUV(v, c)); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = dark ? hedgeDark : hedgeMat;
        return go;
    }

    /// <summary>A straight wall from a to b (world points on the ground), textured in metres, for garden walls.</summary>
    public static GameObject WallLine(Transform parent, Vector3 a, Vector3 b, float height, float width, Material m)
    {
        Vector3 d = b - a; d.y = 0f; float len = d.magnitude;
        if (len < 0.1f || m == null) return null;
        d /= len;
        Vector3 r = new Vector3(d.z, 0f, -d.x) * width * 0.5f, f = d * len * 0.5f, up = Vector3.up * height, dn = Vector3.down * 0.4f;
        Vector3 c = (a + b) * 0.5f; c.y = Mathf.Min(a.y, b.y);
        var v = new List<Vector3>(); var t = new List<int>();
        void Q(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n)
        {
            int i = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), n) > 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }
        Q(-f - r + dn, f - r + dn, f - r + up, -f - r + up, -r);
        Q(f + r + dn, -f + r + dn, -f + r + up, f + r + up, r);
        Q(-f - r + up, f - r + up, f + r + up, -f + r + up, Vector3.up);
        Q(-f + r + dn, -f - r + dn, -f - r + up, -f + r + up, -d);
        Q(f - r + dn, f + r + dn, f + r + up, f - r + up, d);
        var go = new GameObject("Wall");
        go.transform.SetParent(parent, true);
        go.transform.position = c;
        var mesh = new Mesh { name = "gen" };
        var uv = HedgeUV(v, c);
        for (int i = 0; i < uv.Count; i++) uv[i] *= 1.5f / 3f;           // building textures are scaled per 3 m
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static void Add(GameObject root, List<Vector3> v, List<int> t, Material m)
    {
        if (v.Count == 0) return;
        var mesh = new Mesh { name = "gen" };
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v); mesh.SetUVs(0, HedgeUV(v, Vector3.zero)); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var go = new GameObject("Hedge");
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    void OnDestroy() { Clear(); }
}
