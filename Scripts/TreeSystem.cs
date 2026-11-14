using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tens of thousands of GPU-instanced trees. Uses real tree models from the imported
/// asset packs when they exist, otherwise falls back to simple code-made trees.
/// Trees are cleared wherever roads or zones are built.
/// </summary>
public class TreeSystem : MonoBehaviour
{
    public static TreeSystem Instance;

    class Variant
    {
        public Mesh mesh;
        public Material[] mats;
        public Matrix4x4 baseM = Matrix4x4.identity;  // prefab -> unit tree sitting on y = 0
        public float scaleFactor = 1f;                // brings the model to the target height
        public readonly List<Matrix4x4> inst = new List<Matrix4x4>();
        public bool dirty = true;                                     // the draw arrays need rebuilding
        public readonly List<Matrix4x4[]> chunks = new List<Matrix4x4[]>();
    }

    // trees are found by area, so clearing a lot doesn't have to look at every tree on the map
    const float Bucket = 32f;
    readonly Dictionary<long, List<(Variant v, int i)>> buckets = new Dictionary<long, List<(Variant v, int i)>>();
    static long BucketKey(float x, float z) { return ((long)Mathf.FloorToInt(x / Bucket) << 32) ^ (uint)Mathf.FloorToInt(z / Bucket); }

    void Index(Variant v)
    {
        for (int i = 0; i < v.inst.Count; i++)
        {
            Vector4 c = v.inst[i].GetColumn(3);
            long k = BucketKey(c.x, c.z);
            if (!buckets.TryGetValue(k, out var l)) { l = new List<(Variant v, int i)>(); buckets[k] = l; }
            l.Add((v, i));
        }
    }

    readonly List<Variant> lowland = new List<Variant>();
    readonly List<Variant> upland = new List<Variant>();
    readonly List<Variant> shrubs = new List<Variant>();
    Bounds drawBounds;

    static readonly string[] LowNames =
    {
        "Prop_Tree_01", "Prop_Tree_02", "Prop_Tree_03", "Prop_Tree_04",
        "Prop_Tree_05", "Prop_Tree_06", "SM_LPC_Park_TreeBroadleafMature_01", "SM_LPC_Park_TreeBroadleafSpreading_01"
    };
    const bool UseNature = false;
    static readonly string[] KenneyLow =
    {
        "Nature/tree_default", "Nature/tree_oak", "Nature/tree_detailed", "Nature/tree_fat", "Nature/tree_tall",
        "Nature/tree_simple", "Nature/tree_default_fall", "Nature/tree_oak_fall", "Nature/tree_thin"
    };
    static readonly string[] KenneyUp =
    {
        "Nature/tree_pineTallA", "Nature/tree_pineTallB", "Nature/tree_pineTallC", "Nature/tree_pineDefaultA",
        "Nature/tree_pineRoundA", "Nature/tree_pineRoundC", "Nature/tree_cone"
    };
    static readonly string[] UpNames = { "SM_LPC_Park_TreeConiferSpruce_01", "Prop_Tree_07", "Prop_Tree_08" };

    void Awake()
    {
        Instance = this;
        drawBounds = new Bounds(Vector3.zero, Vector3.one * (Terra.Size + 400f));
        if (Realistic)
        {
            // photo-scanned trees (see Nature): a few shapes of each kind for variety
            for (int i = 0; i < 4; i++)
            {
                lowland.Add(NatureVariant(Nature.Kind.Broadleaf, i));
                upland.Add(NatureVariant(Nature.Kind.Conifer, i));
                if (i < 3) shrubs.Add(NatureVariant(Nature.Kind.Bush, i));
            }
            Generate();
            return;
        }
        // Kenney Nature Kit first; the older packs only if it is missing
        foreach (var n in KenneyLow) AddPrefab(lowland, n, 10f);
        foreach (var n in KenneyUp) AddPrefab(upland, n, 14f);
        if (lowland.Count == 0) foreach (var n in LowNames) AddPrefab(lowland, n, 11f);
        if (upland.Count == 0) foreach (var n in UpNames) AddPrefab(upland, n, 13f);
        AddPrefab(shrubs, "Nature/plant_bush", 1.5f);
        AddPrefab(shrubs, "Nature/plant_bushLarge", 1.9f);
        AddPrefab(shrubs, "Nature/plant_bushSmall", 1.0f);
        AddPrefab(shrubs, "Nature/plant_bushDetailed", 1.5f);
        AddPrefab(shrubs, "Nature/grass_large", 0.8f);
        AddPrefab(shrubs, "Nature/grass_leafsLarge", 0.8f);
        AddPrefab(shrubs, "Nature/flower_redA", 0.6f);
        AddPrefab(shrubs, "Nature/flower_yellowA", 0.6f);
        AddPrefab(shrubs, "Nature/flower_purpleA", 0.6f);
        AddPrefab(shrubs, "Nature/rock_smallA", 0.7f);
        AddPrefab(shrubs, "Nature/rock_smallC", 0.9f);
        AddPrefab(shrubs, "Nature/stone_smallB", 0.6f);
        AddPrefab(shrubs, "Prop_Bush_01", 1.6f);
        AddPrefab(shrubs, "Prop_Bush_02", 1.6f);
        AddPrefab(shrubs, "SM_LPC_Park_BushRoundMedium_01", 1.7f);
        AddPrefab(shrubs, "SM_LPC_Park_GrassTuftClump_01", 0.9f);
        AddPrefab(shrubs, "SM_LPC_Park_GrassTuftClump_01", 1.2f);
        AddPrefab(shrubs, "SM_LPC_Park_FlowerBedRound_01", 0.9f);
        if (lowland.Count == 0) lowland.Add(Procedural(false));
        if (upland.Count == 0) upland.Add(Procedural(true));
        Generate();
    }

    // ---------- variants ----------
    void AddPrefab(List<Variant> into, string name, float targetHeight)
    {
        if (!UseNature && name.StartsWith("Nature/")) return;   // Kenney Nature colours render teal; kept off for now
        var prefab = AssetLib.Prefab(name);
        if (prefab == null) return;
        var mf = prefab.GetComponentInChildren<MeshFilter>();
        var mr = prefab.GetComponentInChildren<MeshRenderer>();
        if (mf == null || mr == null || mf.sharedMesh == null) return;

        var mesh = mf.sharedMesh;
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        Bounds b = mesh.bounds;
        Vector3 bottom = toRoot.MultiplyPoint3x4(new Vector3(b.center.x, b.min.y, b.center.z));
        float height = toRoot.MultiplyVector(new Vector3(0f, b.size.y, 0f)).magnitude;
        if (height < 0.001f) return;

        var v = new Variant { mesh = mesh };
        v.baseM = Matrix4x4.Translate(new Vector3(-bottom.x, -bottom.y, -bottom.z)) * toRoot;
        v.scaleFactor = targetHeight / height;
        var src = mr.sharedMaterials;
        v.mats = new Material[mesh.subMeshCount];
        for (int i = 0; i < v.mats.Length; i++) v.mats[i] = AssetLib.ToUrp(src[Mathf.Min(i, src.Length - 1)]);
        into.Add(v);
    }

    /// <summary>Realistic trees instead of the low-poly asset-pack ones.</summary>
    public static bool Realistic = true;

    static Variant NatureVariant(Nature.Kind k, int i)
    {
        return new Variant { mesh = Nature.Mesh(k, i), mats = Nature.Materials(k), scaleFactor = 1f };
    }

    Variant Procedural(bool conifer)
    {
        var leaf = Mats.Make(conifer ? new Color(0.16f, 0.30f, 0.15f) : new Color(0.28f, 0.42f, 0.18f));
        var trunk = Mats.Make(new Color(0.33f, 0.24f, 0.16f));
        leaf.enableInstancing = true; trunk.enableInstancing = true;
        return new Variant { mesh = conifer ? BuildPine() : BuildBroadleaf(), mats = new[] { leaf, trunk }, scaleFactor = 1f };
    }

    // ---------- placement ----------
    void Generate()
    {
        GeneratePlacements();
        buckets.Clear();
        foreach (var v in lowland) Index(v);
        foreach (var v in upland) Index(v);
        foreach (var v in shrubs) Index(v);
    }

    void GeneratePlacements()
    {
        var rng = new System.Random(7 + Terra.Seed);
        for (int i = 0; i < 26000; i++)
        {
            float x = (float)(rng.NextDouble() * 2 - 1) * (Terra.Half - 10f);
            float z = (float)(rng.NextDouble() * 2 - 1) * (Terra.Half - 10f);
            float forest = Mathf.PerlinNoise(x * 0.007f + 40f, z * 0.007f + 11f);
            float dist = Mathf.Sqrt(x * x + z * z);
            float need = dist < 120f ? 0.68f : 0.52f;
            if (forest < need) continue;
            if (Terra.IsField(x, z)) continue;
            if (Terra.RiverDist(x, z) < 22f) continue;
            float h = Terra.Height(x, z);
            if (h < Terra.WaterLevel + 0.8f || h > 52f) continue;
            if (x < 60f && Mathf.Abs(z - 20f) < 14f) continue;   // highway corridor

            var pool = (h > 12f || rng.NextDouble() < 0.18) ? upland : lowland;
            var v = pool[rng.Next(pool.Count)];
            float s = (Realistic ? 0.75f + (float)rng.NextDouble() * 0.5f : 0.7f + (float)rng.NextDouble() * 0.7f) * v.scaleFactor;
            var m = Matrix4x4.TRS(new Vector3(x, h - 0.2f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(s, s * (0.9f + (float)rng.NextDouble() * 0.25f), s)) * v.baseM;
            v.inst.Add(m);
        }

        // undergrowth in meadows and woodland edges
        if (shrubs.Count == 0) return;
        for (int i = 0; i < 14000; i++)
        {
            float x = (float)(rng.NextDouble() * 2 - 1) * (Terra.Half - 10f);
            float z = (float)(rng.NextDouble() * 2 - 1) * (Terra.Half - 10f);
            if (Terra.IsField(x, z)) continue;
            if (Terra.RiverDist(x, z) < 12f) continue;
            float h = Terra.Height(x, z);
            if (h < Terra.WaterLevel + 0.6f || h > 45f) continue;
            if (x < 60f && Mathf.Abs(z - 20f) < 12f) continue;
            // clumps: only where a second noise field is high
            if (Mathf.PerlinNoise(x * 0.03f + 7f, z * 0.03f + 91f) < 0.45f) continue;
            var v = shrubs[rng.Next(shrubs.Count)];
            float s = (Realistic ? 0.6f + (float)rng.NextDouble() * 0.7f : 0.7f + (float)rng.NextDouble() * 0.8f) * v.scaleFactor;
            v.inst.Add(Matrix4x4.TRS(new Vector3(x, h - 0.05f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), new Vector3(s, s, s)) * v.baseM);
        }
    }

    // ---------- drawing ----------
    bool skipDraw;          // development measurement only (perf_notrees.txt)

    void Start() { skipDraw = DevSettings.Has("perf_notrees.txt"); }

    void Update()
    {
        if (skipDraw) return;
        foreach (var v in lowland) Draw(v);
        foreach (var v in upland) Draw(v);
        foreach (var v in shrubs) Draw(v, false);       // bushes are too small for their shadows to matter
    }

    void Draw(Variant v, bool shadows = true)
    {
        if (v.dirty) Rebuild(v);
        if (v.chunks.Count == 0) return;
        for (int sub = 0; sub < v.mesh.subMeshCount; sub++)
        {
            var rp = new RenderParams(v.mats[sub]) { shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, worldBounds = drawBounds };
            foreach (var arr in v.chunks) Graphics.RenderMeshInstanced(rp, v.mesh, sub, arr, arr.Length);
        }
    }

    /// <summary>Packs the living trees into fixed arrays once, instead of copying them every frame.</summary>
    static void Rebuild(Variant v)
    {
        v.dirty = false;
        v.chunks.Clear();
        var live = new List<Matrix4x4>(v.inst.Count);
        foreach (var m in v.inst) if (m.m33 != 0f) live.Add(m);      // cleared trees are zeroed out
        for (int i = 0; i < live.Count; i += 1023)
        {
            int n = Mathf.Min(1023, live.Count - i);
            var arr = new Matrix4x4[n];
            live.CopyTo(i, arr, 0, n);
            v.chunks.Add(arr);
        }
    }

    // ---------- clearing ----------
    /// <summary>How many trees stand within a radius (woodcutters need woodland).</summary>
    public int CountNear(Vector3 p, float radius)
    {
        int n = 0; float r2 = radius * radius;
        int reach = Mathf.CeilToInt(radius / Bucket);
        int bx = Mathf.FloorToInt(p.x / Bucket), bz = Mathf.FloorToInt(p.z / Bucket);
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
            {
                if (!buckets.TryGetValue(((long)(bx + dx) << 32) ^ (uint)(bz + dz), out var l)) continue;
                foreach (var (v, i) in l)
                {
                    if (v == null || !lowland.Contains(v) && !upland.Contains(v)) continue;
                    Vector4 c = v.inst[i].GetColumn(3);
                    float ddx = c.x - p.x, ddz = c.z - p.z;
                    if (ddx * ddx + ddz * ddz < r2) n++;
                }
            }
        return n;
    }

    /// <summary>A woodcutter fells one tree near it.</summary>
    public void FellOne(Vector3 p, float radius)
    {
        int reach = Mathf.CeilToInt(radius / Bucket);
        int bx = Mathf.FloorToInt(p.x / Bucket), bz = Mathf.FloorToInt(p.z / Bucket);
        for (int tries = 0; tries < 12; tries++)
        {
            long k = ((long)(bx + Random.Range(-reach, reach + 1)) << 32) ^ (uint)(bz + Random.Range(-reach, reach + 1));
            if (!buckets.TryGetValue(k, out var l) || l.Count == 0) continue;
            for (int j = l.Count - 1; j >= 0; j--)
            {
                var (v, i) = l[j];
                if (!lowland.Contains(v) && !upland.Contains(v)) continue;
                Vector4 c = v.inst[i].GetColumn(3);
                if ((new Vector3(c.x, 0f, c.z) - new Vector3(p.x, 0f, p.z)).sqrMagnitude > radius * radius) continue;
                v.inst[i] = Matrix4x4.zero; v.dirty = true; l.RemoveAt(j);
                return;
            }
        }
    }

    public void Clear(Vector3 p, float radius)
    {
        float r2 = radius * radius;
        int reach = Mathf.CeilToInt(radius / Bucket);
        int bx = Mathf.FloorToInt(p.x / Bucket), bz = Mathf.FloorToInt(p.z / Bucket);
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
            {
                long k = ((long)(bx + dx) << 32) ^ (uint)(bz + dz);
                if (!buckets.TryGetValue(k, out var l)) continue;
                for (int j = l.Count - 1; j >= 0; j--)
                {
                    var (v, i) = l[j];
                    Vector4 c = v.inst[i].GetColumn(3);
                    float ddx = c.x - p.x, ddz = c.z - p.z;
                    if (ddx * ddx + ddz * ddz >= r2) continue;
                    v.inst[i] = Matrix4x4.zero;        // gone (indices stay valid for the buckets)
                    v.dirty = true;
                    l.RemoveAt(j);
                }
            }
    }

    public void ClearAlong(List<Vector3> pts, float radius)
    {
        for (int i = 0; i < pts.Count; i++) Clear(pts[i], radius);
    }

    // ---------- fallback tree meshes (sub-mesh 0 = leaves, 1 = trunk) ----------
    static Mesh BuildPine()
    {
        var v = new List<Vector3>(); var leaves = new List<int>(); var wood = new List<int>();
        AddCone(v, wood, 0f, 0.35f, 3f, 6);
        AddCone(v, leaves, 1.6f, 2.8f, 4.5f, 8);
        AddCone(v, leaves, 3.8f, 2.2f, 4.0f, 8);
        AddCone(v, leaves, 6.0f, 1.5f, 3.6f, 8);
        return Finish(v, leaves, wood);
    }

    static Mesh BuildBroadleaf()
    {
        var v = new List<Vector3>(); var leaves = new List<int>(); var wood = new List<int>();
        AddCone(v, wood, 0f, 0.4f, 4f, 6);
        AddBlob(v, leaves, new Vector3(0f, 5.2f, 0f), 2.9f);
        AddBlob(v, leaves, new Vector3(1.2f, 4.4f, 0.6f), 2.0f);
        AddBlob(v, leaves, new Vector3(-1.0f, 4.6f, -0.8f), 2.1f);
        return Finish(v, leaves, wood);
    }

    static Mesh Finish(List<Vector3> v, List<int> leaves, List<int> wood)
    {
        var m = new Mesh();
        m.SetVertices(v);
        m.subMeshCount = 2;
        m.SetTriangles(leaves, 0);
        m.SetTriangles(wood, 1);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static void AddCone(List<Vector3> v, List<int> t, float baseY, float r, float h, int sides)
    {
        Vector3 apex = new Vector3(0f, baseY + h, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * r, baseY, Mathf.Sin(a0) * r);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * r, baseY, Mathf.Sin(a1) * r);
            int s = v.Count;
            v.Add(apex); v.Add(p1); v.Add(p0);
            t.Add(s); t.Add(s + 1); t.Add(s + 2);
        }
    }

    static void AddBlob(List<Vector3> v, List<int> t, Vector3 c, float r)
    {
        Vector3[] o = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
        int[,] f = { { 0, 2, 1 }, { 0, 3, 2 }, { 0, 4, 3 }, { 0, 1, 4 }, { 5, 1, 2 }, { 5, 2, 3 }, { 5, 3, 4 }, { 5, 4, 1 } };
        for (int i = 0; i < 8; i++)
        {
            Vector3 a = o[f[i, 0]], b = o[f[i, 1]], d = o[f[i, 2]];
            if (i >= 4) { var tmp = b; b = d; d = tmp; }
            Vector3 ab = (a + b).normalized, bd = (b + d).normalized, da = (d + a).normalized;
            Tri(v, t, c, r, a, ab, da);
            Tri(v, t, c, r, ab, b, bd);
            Tri(v, t, c, r, da, bd, d);
            Tri(v, t, c, r, ab, bd, da);
        }
    }

    static void Tri(List<Vector3> v, List<int> t, Vector3 c, float r, Vector3 a, Vector3 b, Vector3 d)
    {
        int s = v.Count;
        v.Add(c + a * r); v.Add(c + b * r); v.Add(c + d * r);
        Vector3 n = Vector3.Cross(b - a, d - a);
        if (Vector3.Dot(n, a + b + d) < 0f) { t.Add(s); t.Add(s + 2); t.Add(s + 1); }
        else { t.Add(s); t.Add(s + 1); t.Add(s + 2); }
    }
}
