using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds detailed procedural buildings: houses with pitched tiled roofs, apartment
/// blocks, shops, glass office towers with setbacks, warehouses and factories with chimneys.
/// Each building is one mesh with three parts: walls, roof, trim.
/// </summary>
public static partial class BuildingFactory
{
    static Material houseWall, aptWall, officeWall, shopWall, metalWall;
    static Material tileRoof, gravelRoof, metalRoof, concrete;
    static bool ready;
    static MaterialPropertyBlock mpb;

    static void Init()
    {
        if (ready) return;
        ready = true;
        houseWall = Mats.MakeTex(TexGen.Facade(0), 0.1f);
        aptWall = Mats.MakeTex(TexGen.Facade(1), 0.15f);
        officeWall = Mats.MakeTex(TexGen.Facade(2), 0.7f);
        shopWall = Mats.MakeTex(TexGen.Facade(3), 0.3f);
        metalWall = Mats.MakeTex(TexGen.Facade(4), 0.35f);
        tileRoof = Mats.MakeTex(TexGen.RoofTiles(), 0.15f);
        gravelRoof = Mats.MakeTex(TexGen.Gravel(), 0.05f);
        metalRoof = Mats.MakeTex(TexGen.MetalRoof(), 0.4f);
        concrete = Mats.MakeTex(TexGen.Concrete(), 0.1f);
        mpb = new MaterialPropertyBlock();
    }

    static readonly Color[] HouseColours =
    {
        new Color(1f, 0.98f, 0.94f), new Color(0.98f, 0.92f, 0.80f), new Color(0.92f, 0.78f, 0.66f),
        new Color(0.88f, 0.90f, 0.92f), new Color(0.95f, 0.88f, 0.72f), new Color(0.78f, 0.56f, 0.46f)
    };
    static readonly Color[] RoofColours =
    {
        new Color(0.72f, 0.34f, 0.25f), new Color(0.55f, 0.30f, 0.22f), new Color(0.36f, 0.37f, 0.40f),
        new Color(0.45f, 0.28f, 0.22f), new Color(0.30f, 0.32f, 0.30f)
    };

    // ------------------------------------------------------------
    class Builder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int>[] parts = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() }; // 0 walls, 1 roof, 2 trim, 3 glass, 4 frames, 5 second wall
        /// <summary>The same triangles without the fine detail (window bars, studs, railings): the distant version.</summary>
        public readonly List<int>[] baseParts = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        /// <summary>While true, new geometry is fine detail: drawn close up only.</summary>
        public bool detail;
        /// <summary>How far an old roof's ridge dips in the middle (metres): timber roofs settle over the years.</summary>
        public float sag;

        void AddTri(int part, int a, int b, int c)
        {
            parts[part].Add(a); parts[part].Add(b); parts[part].Add(c);
            if (!detail) { baseParts[part].Add(a); baseParts[part].Add(b); baseParts[part].Add(c); }
        }

        Vector2 UV(Vector3 p, Vector3 n)
        {
            Vector3 t = Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized;
            Vector3 b = Vector3.Cross(n, t).normalized;
            return new Vector2(Vector3.Dot(p, t) / 3f, Vector3.Dot(p, b) / 3f);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int part)
        {
            n.Normalize();
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(UV(a, n)); uv.Add(UV(b, n)); uv.Add(UV(c, n)); uv.Add(UV(d, n));
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f) { AddTri(part, s, s + 1, s + 2); AddTri(part, s, s + 2, s + 3); }
            else { AddTri(part, s, s + 2, s + 1); AddTri(part, s, s + 3, s + 2); }
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, int part)
        {
            n.Normalize();
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            uv.Add(UV(a, n)); uv.Add(UV(b, n)); uv.Add(UV(c, n));
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f) AddTri(part, s, s + 1, s + 2);
            else AddTri(part, s, s + 2, s + 1);
        }

        /// <summary>Axis-aligned box. topPart: -1 none, otherwise the part used for the top face.</summary>
        public void Box(Vector3 min, Vector3 max, int wallPart, int topPart)
        {
            Quad(new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(min.x, max.y, min.z), Vector3.back, wallPart);
            Quad(new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z), new Vector3(min.x, max.y, max.z), new Vector3(max.x, max.y, max.z), Vector3.forward, wallPart);
            Quad(new Vector3(min.x, min.y, max.z), new Vector3(min.x, min.y, min.z), new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z), Vector3.left, wallPart);
            Quad(new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), Vector3.right, wallPart);
            if (topPart >= 0)
                Quad(new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z), Vector3.up, topPart);
        }

        /// <summary>Upright cylinder (silo / stack) with a flat top.</summary>
        public void Cyl(Vector3 c, float radius, float y0, float y1, int sides, int wallPart, int topPart)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = c + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 n = (p0 + p1) * 0.5f - c; n.y = 0f;
                Quad(new Vector3(p0.x, y0, p0.z), new Vector3(p1.x, y0, p1.z), new Vector3(p1.x, y1, p1.z), new Vector3(p0.x, y1, p0.z), n, wallPart);
                if (topPart >= 0) Tri(new Vector3(c.x, y1, c.z), new Vector3(p0.x, y1, p0.z), new Vector3(p1.x, y1, p1.z), Vector3.up, topPart);
            }
        }

        /// <summary>Pitched roof on top of a box (ridge along X), with overhang.</summary>
        public void Gable(Vector3 min, Vector3 max, float rise, float overhang)
        {
            float midZ = (min.z + max.z) * 0.5f, half = (max.z - min.z) * 0.5f;
            float top = max.y + rise, drop = overhang * rise / half;
            float x0 = min.x - overhang, x1 = max.x + overhang, eave = max.y - drop;
            if (sag > 0.01f && max.x - min.x > 2f)
            {
                // the ridge dips in the middle; the eaves stay straight, so each slope bends a little
                float xm = (x0 + x1) * 0.5f, ym = top - sag;
                Quad(new Vector3(x0, eave, min.z - overhang), new Vector3(xm, eave, min.z - overhang), new Vector3(xm, ym, midZ), new Vector3(x0, top, midZ), new Vector3(0f, half, -rise), 1);
                Quad(new Vector3(xm, eave, min.z - overhang), new Vector3(x1, eave, min.z - overhang), new Vector3(x1, top, midZ), new Vector3(xm, ym, midZ), new Vector3(0f, half, -rise), 1);
                Quad(new Vector3(x1, eave, max.z + overhang), new Vector3(xm, eave, max.z + overhang), new Vector3(xm, ym, midZ), new Vector3(x1, top, midZ), new Vector3(0f, half, rise), 1);
                Quad(new Vector3(xm, eave, max.z + overhang), new Vector3(x0, eave, max.z + overhang), new Vector3(x0, top, midZ), new Vector3(xm, ym, midZ), new Vector3(0f, half, rise), 1);
            }
            else
            {
                Quad(new Vector3(x0, eave, min.z - overhang), new Vector3(x1, eave, min.z - overhang), new Vector3(x1, top, midZ), new Vector3(x0, top, midZ), new Vector3(0f, half, -rise), 1);
                Quad(new Vector3(x1, eave, max.z + overhang), new Vector3(x0, eave, max.z + overhang), new Vector3(x0, top, midZ), new Vector3(x1, top, midZ), new Vector3(0f, half, rise), 1);
            }
            Tri(new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z), new Vector3(min.x, top, midZ), Vector3.left, 0);
            Tri(new Vector3(max.x, max.y, max.z), new Vector3(max.x, max.y, min.z), new Vector3(max.x, top, midZ), Vector3.right, 0);
        }

        Vector3[] fullNormals; Vector4[] fullTangents;

        public Mesh ToMesh(bool baseOnly = false)
        {
            var src = baseOnly ? baseParts : parts;
            var m = new Mesh { name = GeneratedMesh };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            int used = 3;
            for (int i = 3; i < 9; i++) if (parts[i].Count > 0) used = i + 1;    // same sub-meshes as the full mesh, so materials line up
            m.subMeshCount = used;
            for (int i = 0; i < used; i++) m.SetTriangles(src[i], i);
            if (baseOnly && fullNormals != null && fullNormals.Length == v.Count)
            {
                // the distant mesh shares every vertex with the full one: reuse its normals and tangents (no recalculation)
                m.normals = fullNormals;
                m.tangents = fullTangents;
                m.RecalculateBounds();
                return m;
            }
            m.RecalculateNormals();
            m.RecalculateTangents();   // normal-mapped materials need tangents, or the walls come out black
            if (!baseOnly) { fullNormals = m.normals; fullTangents = m.tangents; }
            m.RecalculateBounds();
            return m;
        }
    }

    // ------------------------------------------------------------
    static float R(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

    /// <summary>A photo material from Resources/PBR (tile: repeats per UV unit), or a plain colour if it is missing.</summary>
    public static Material Photo(string set, Vector2 tile, Color tint)
    {
        OwnInit();
        var m = Tex("PBR/" + set + "_BaseColor") != null ? Pbr(set, tile, 1f) : Mats.Make(tint);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        return m;
    }

    /// <summary>Name of meshes made in code (they belong to one building and are freed with it).</summary>
    public const string GeneratedMesh = "gen";

    /// <summary>Frees the code-made meshes of a building that is about to be destroyed (shared asset meshes are kept).</summary>
    public static void FreeMeshes(GameObject go)
    {
        if (go == null) return;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.sharedMesh.name == GeneratedMesh) Object.Destroy(mf.sharedMesh);
    }

    /// <summary>A building with two levels of detail: everything close up, walls, roofs and chimneys from afar.
    /// The near renderer gets the colours; call CopyColours afterwards so the far one matches.</summary>
    static GameObject MakeLod(string name, Builder b, Material[] mats, out MeshRenderer near, out MeshRenderer far)
    {
        var go = new GameObject(name);
        var a = new GameObject("Near"); a.transform.SetParent(go.transform, false);
        a.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        near = a.AddComponent<MeshRenderer>(); near.sharedMaterials = mats;
        var c = new GameObject("Far"); c.transform.SetParent(go.transform, false);
        c.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(true);
        far = c.AddComponent<MeshRenderer>(); far.sharedMaterials = mats;
        var lg = go.AddComponent<LODGroup>();
        lg.SetLODs(new[] { new LOD(0.09f, new Renderer[] { near }), new LOD(0.004f, new Renderer[] { far }) });
        lg.RecalculateBounds();
        return go;
    }

    static void CopyColours(MeshRenderer from, MeshRenderer to)
    {
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < from.sharedMaterials.Length; i++)
        {
            from.GetPropertyBlock(block, i);
            if (!block.isEmpty) to.SetPropertyBlock(block, i);
        }
    }

    static readonly string[][] ResModels =
    {
        null,
        new[] { "BLD_LPC_HouseDetached", "BLD_LPC_HouseSemi", "BLD_LPC_HouseLarge" },
        new[] { "Env_ResidentBuilding_01", "Env_ResidentBuilding_02", "Env_ResidentBuilding_03" },
        new[] { "Env_ResidentBuilding_04", "Env_ResidentBuilding_05", "Env_ResidentBuilding_06" }
    };
    static readonly string[][] ComModels =
    {
        null,
        new[] { "Env_CommercialBuilding_01", "Env_CommercialBuilding_02", "Env_CommercialBuilding_03", "Env_CommercialBuilding_04" },
        new[] { "Env_Motel_01", "Env_Motel_02", "Env_Motel_03", "Env_Motel_04", "Env_Motel_05" },
        new[] { "Env_CompanyBuilding_01", "Env_CompanyBuilding_02", "Env_CompanyBuilding_03", "Env_CompanyBuilding_04" }
    };
    static readonly float[] ModelHeight = { 0f, 9f, 18f, 40f };

    static string[] Range(string kit, string prefix, char from, char to)
    {
        var l = new List<string>();
        for (char c = from; c <= to; c++) l.Add(kit + "/" + prefix + c);
        return l.ToArray();
    }

    // Kenney City Kits (free, CC0): used first, the older packs are the fallback
    static string[] Join(string[] a, params string[] b)
    {
        var l = new List<string>(a);
        l.AddRange(b);
        return l.ToArray();
    }

    static string[] Quat(params string[] names)
    {
        var l = new List<string>();
        foreach (var n in names) l.Add("Buildings/" + n + "_Mat");
        return l.ToArray();
    }

    // Quaternius Ultimate Buildings (CC0) are mixed in with the Kenney kits for variety
    static readonly string[][] KenneyRes =
    {
        null,
        Join(Range("Suburban", "building-type-", 'a', 'u'), Quat("1Story_GableRoof", "2Story_GableRoof", "2Story_Sidehouse", "2Story_Slim")),
        Quat("2Story", "2Story_2", "2Story_Balcony", "2Story_Double", "2Story_Columns", "2Story_RoundRoof", "3Story_Balcony", "3Story_Slim", "3Story_Small", "2Story_Stairs"),
        Quat("4Story", "4Story_Center", "4Story_Wide_2Doors", "6Story_Stack")
    };
    static readonly string[][] KenneyCom =
    {
        null,
        Join(Range("Commercial", "low-detail-building-", 'a', 'n'), Quat("1Story", "1Story_Sign", "1Story_RoundRoof", "2Story_Sign")),
        Join(Range("Commercial", "building-", 'a', 'n'), Quat("2Story_Wide", "2Story_Wide_2Doors", "3Story_Balcony")),
        Join(Range("Commercial", "building-skyscraper-", 'a', 'e'), Quat("4Story_Wide_2Doors_Roof", "6Story_Stack"))
    };
    static readonly string[][] KenneyInd =
    {
        null,
        Range("Industrial", "building-", 'a', 'h'),
        Range("Industrial", "building-", 'i', 'p'),
        Range("Industrial", "building-", 'q', 't')
    };
    static readonly float[] IndHeight = { 0f, 8f, 12f, 18f };
    static readonly float[] ComHeight = { 0f, 8f, 13f, 24f };

    /// <summary>Creates a building centred on the local origin, front facing +Z.</summary>
    public static GameObject Create(Tool zone, int level, int seed)
    {
        if (zone == Tool.Farm) return GameState.ownStyle && Eras.On && CurrentEra < Eras.Twentieth ? EraFarm(seed, CurrentEra) : CreateFarm(seed);
        if (GameState.ownStyle && zone != Tool.Farm && CurrentEra < Eras.Georgian) return CreateEarly(zone, Mathf.Clamp(level, 1, 3), seed);
        if (GameState.ownStyle && zone != Tool.Farm && CurrentEra == Eras.Georgian) return CreateGeorgian(zone, Mathf.Clamp(level, 1, 3), seed);
        // a Victorian refront of an older house: a new brick or stucco front with a parapet and sashes, the old roof
        // behind it (the Georgian refront form, which builders went on using into the 1860s)
        if (GameState.ownStyle && zone != Tool.Farm && zone != Tool.Industrial && CurrentEra == Eras.Victorian && CurrentCore >= 0 && CurrentCore < Eras.Georgian)
            return CreateGeorgian(zone, Mathf.Clamp(level, 1, 3), seed);
        if (GameState.ownStyle && zone != Tool.Farm && CurrentEra == Eras.Victorian) return CreateVictorian(zone, Mathf.Clamp(level, 1, 3), seed);
        if (GameState.ownStyle && zone != Tool.Farm && Eras.On && CurrentEra >= Eras.Twentieth)
        {
            var g = CreateTwentiethOrModern(zone, Mathf.Clamp(level, 1, 3), seed);
            if (g != null) return g;
        }
        if (GameState.ownStyle && zone == Tool.Commercial) return CreateShop(Mathf.Clamp(level, 1, 3), seed);
        if (GameState.ownStyle && zone == Tool.Industrial) return CreateOwnIndustrial(Mathf.Clamp(level, 1, 3), seed);
        if (GameState.ownStyle && zone != Tool.Industrial) return CreateOwn(zone, Mathf.Clamp(level, 1, 3), seed);
        level = Mathf.Clamp(level, 1, 3);
        string[][] kenney = zone == Tool.Residential ? KenneyRes : zone == Tool.Commercial ? KenneyCom : KenneyInd;
        float h = zone == Tool.Industrial ? IndHeight[level] : zone == Tool.Commercial ? ComHeight[level] : ModelHeight[level];
        float foot = zone == Tool.Industrial ? 7.4f : 6.6f;

        // 1) Kenney kit models
        var kl = kenney[level];
        if (kl != null)
            for (int i = 0; i < kl.Length; i++)
            {
                var pick = AssetLib.Spawn(kl[(Mathf.Abs(seed) + i) % kl.Length], foot, h);
                if (pick != null) return pick;
            }

        // 2) older packs
        string[][] table = zone == Tool.Residential ? ResModels : zone == Tool.Commercial ? ComModels : null;
        if (table != null)
        {
            var list = table[level];
            var pick = AssetLib.Spawn(list[Mathf.Abs(seed) % list.Length], 6.6f, ModelHeight[level]);
            if (pick != null) return pick;
        }
        // 3) code-made buildings
        return CreateProcedural(zone, level, seed);
    }

    static GameObject CreateProcedural(Tool zone, int level, int seed)
    {
        Init();
        var r = new System.Random(seed * 31 + level * 7 + (int)zone * 1009);
        var b = new Builder();
        Material wall, roof;
        Color wallTint = Color.white, roofTint = Color.white;
        const float below = -1.5f; // walls reach into the ground so slopes never show gaps

        if (zone == Tool.Residential)
        {
            if (level <= 2)
            {
                float w = level == 1 ? R(r, 5.2f, 6.4f) : 6.6f, d = level == 1 ? R(r, 5.4f, 6.4f) : 6.6f;
                int floors = level == 1 ? (r.NextDouble() < 0.5 ? 1 : 2) : r.Next(3, 5);
                float h = floors * 3f;
                var min = new Vector3(-w / 2, below, -d / 2); var max = new Vector3(w / 2, h, d / 2);
                b.Box(min, max, 0, -1);
                b.Gable(min, max, R(r, 1.8f, 2.6f), 0.35f);
                float cx = R(r, -w / 3, w / 3);
                b.Box(new Vector3(cx - 0.35f, h, d * 0.1f), new Vector3(cx + 0.35f, h + 2.6f, d * 0.1f + 0.7f), 2, 2); // chimney
                wall = level == 1 ? houseWall : aptWall;
                roof = tileRoof;
                wallTint = HouseColours[r.Next(HouseColours.Length)];
                roofTint = RoofColours[r.Next(RoofColours.Length)];
            }
            else
            {
                int floors = r.Next(6, 11);
                float h = floors * 3f;
                b.Box(new Vector3(-3.4f, below, -3.4f), new Vector3(3.4f, h, 3.4f), 0, 1);
                b.Box(new Vector3(-3.5f, h, -3.5f), new Vector3(3.5f, h + 0.6f, -3.3f), 2, 2);   // parapet
                b.Box(new Vector3(-3.5f, h, 3.3f), new Vector3(3.5f, h + 0.6f, 3.5f), 2, 2);
                b.Box(new Vector3(-1.2f, h, -1f), new Vector3(1.2f, h + 2.8f, 1.4f), 2, 2);     // stair housing
                wall = aptWall; roof = gravelRoof;
                wallTint = HouseColours[r.Next(HouseColours.Length)];
            }
        }
        else if (zone == Tool.Commercial)
        {
            if (level == 1)
            {
                float h = r.NextDouble() < 0.5 ? 3.6f : 6.6f;
                b.Box(new Vector3(-3.2f, below, -3.2f), new Vector3(3.2f, h, 3.2f), 0, 1);
                b.Box(new Vector3(-1.5f, h, -0.5f), new Vector3(0.3f, h + 1.2f, 1.3f), 2, 2);    // AC unit
                wall = shopWall; roof = gravelRoof;
                wallTint = HouseColours[r.Next(HouseColours.Length)];
            }
            else
            {
                int floors = level == 2 ? r.Next(4, 8) : r.Next(12, 23);
                float h = floors * 3f;
                float podium = level == 3 ? h * R(r, 0.55f, 0.75f) : h;
                b.Box(new Vector3(-3.4f, below, -3.4f), new Vector3(3.4f, podium, 3.4f), 0, 1);
                if (level == 3)
                    b.Box(new Vector3(-2.7f, podium, -2.7f), new Vector3(2.7f, h, 2.7f), 0, 1);    // setback tower
                b.Box(new Vector3(-1f, h, -1f), new Vector3(1.2f, h + 3f, 1.2f), 2, 2);           // rooftop plant
                wall = officeWall; roof = gravelRoof;
                float tint = R(r, 0.85f, 1.05f);
                wallTint = new Color(tint, tint, tint * R(r, 0.95f, 1.08f));
            }
        }
        else
        {
            // low wide sheds, silos and one smokestack: reads as a factory, not an office tower
            float h = level == 1 ? 4.5f : level == 2 ? 5.5f : 6.5f;
            var min = new Vector3(-3.5f, below, -3.4f); var max = new Vector3(1.2f, h, 3.4f);
            b.Box(min, max, 0, 1);
            // sawtooth skylights
            for (int i = 0; i < 3; i++)
            {
                float x = -3.2f + i * 1.45f;
                b.Box(new Vector3(x, h, -3.0f), new Vector3(x + 0.9f, h + 0.9f, 3.0f), 2, 2);
            }
            // side shed with loading dock
            b.Box(new Vector3(1.2f, below, -3.4f), new Vector3(3.5f, h - 1.4f, 0.8f), 0, 1);
            b.Box(new Vector3(1.4f, 0f, 0.8f), new Vector3(3.5f, 0.9f, 3.4f), 2, 2);   // dock platform
            if (level >= 2) b.Cyl(new Vector3(2.5f, 0f, 2.2f), 0.9f, below, h + 2.2f, 10, 2, 2);  // silo
            if (level >= 3) b.Cyl(new Vector3(-2.2f, 0f, -2.2f), 0.45f, below, h + 8.5f, 8, 2, 2); // smokestack
            if (level >= 2) b.Cyl(new Vector3(3.0f, 0f, 3.0f), 0.6f, below, h + 1.2f, 8, 2, 2);
            wall = concrete; roof = metalRoof;
            Color[] walls =
            {
                new Color(0.80f, 0.50f, 0.42f), new Color(0.93f, 0.86f, 0.70f), new Color(0.62f, 0.72f, 0.82f),
                new Color(0.68f, 0.78f, 0.64f), new Color(0.90f, 0.72f, 0.45f)
            };
            Color[] roofs =
            {
                new Color(0.55f, 0.28f, 0.24f), new Color(0.30f, 0.45f, 0.40f), new Color(0.35f, 0.42f, 0.55f), new Color(0.55f, 0.56f, 0.58f)
            };
            wallTint = walls[r.Next(walls.Length)];
            roofTint = roofs[r.Next(roofs.Length)];
        }

        var go = new GameObject(zone + " L" + level);
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { wall, roof, concrete };

        mpb.Clear(); mpb.SetColor("_BaseColor", wallTint); mr.SetPropertyBlock(mpb, 0);
        mpb.Clear(); mpb.SetColor("_BaseColor", roofTint); mr.SetPropertyBlock(mpb, 1);
        return go;
    }

    /// <summary>Utility and service buildings (front faces +Z, bottom reaches into the ground).</summary>
    public static GameObject CreateService(Tool kind)
    {
        if (kind == Tool.Castle && (ServiceEra == 0 || (ServiceEra < 0 && Eras.On && Eras.Current == 0))) return MotteAndBailey();
        if (kind == Tool.Museum) return Museum(ServiceEra >= 0 ? ServiceEra : Eras.On ? Eras.Current : Eras.Modern);
        if (kind == Tool.Wharf) return Wharf(ServiceEra >= 0 ? ServiceEra : Eras.On ? Eras.Current : Eras.Victorian);
        if (kind == Tool.Embankment) return EmbankmentLodge(ServiceEra >= 0 ? ServiceEra : Eras.On ? Eras.Current : Eras.Victorian);
        if (kind == Tool.Manor) return ManorHouse(ServiceEra >= 0 ? ServiceEra : Eras.On ? Eras.Current : Eras.Georgian);
        // public buildings of the early eras are built in the style of their time
        if (GameState.ownStyle && Eras.On)
        {
            var early = CreateCivicEra(kind, ServiceEra >= 0 ? ServiceEra : Eras.Current);
            if (early != null) return early;
        }
        if (kind >= Tool.TownHall) return CreateCivic(kind);
        Init();
        var b = new Builder();
        const float below = -1.5f;
        Color wallC = Color.white, roofC = new Color(0.45f, 0.46f, 0.48f), trimC = Color.white;
        Material roofMat = gravelRoof;

        switch (kind)
        {
            case Tool.Power:
                b.Box(new Vector3(-8f, below, -6f), new Vector3(2f, 8f, 6f), 0, 1);
                b.Box(new Vector3(2f, below, -4f), new Vector3(7f, 5f, 4f), 0, 1);
                b.Cyl(new Vector3(-4f, 0f, -9f), 3.2f, below, 17f, 14, 0, 1);      // cooling towers
                b.Cyl(new Vector3(3f, 0f, -9f), 3.2f, below, 17f, 14, 0, 1);
                b.Cyl(new Vector3(-6f, 0f, 8f), 0.9f, below, 26f, 10, 2, 2);       // smokestack
                b.Box(new Vector3(-8.3f, 7.5f, -6.3f), new Vector3(2.3f, 8.3f, 6.3f), 2, 2);
                wallC = new Color(0.78f, 0.80f, 0.82f); trimC = new Color(0.25f, 0.27f, 0.3f);
                break;
            case Tool.Water:
                for (int i = 0; i < 4; i++)
                {
                    float x = (i % 2 == 0 ? -2.2f : 2.2f), z = (i < 2 ? -2.2f : 2.2f);
                    b.Box(new Vector3(x - 0.3f, below, z - 0.3f), new Vector3(x + 0.3f, 11f, z + 0.3f), 2, 2);
                }
                b.Cyl(new Vector3(0f, 0f, 0f), 4.4f, 11f, 17f, 16, 0, 1);          // tank
                b.Cyl(new Vector3(0f, 0f, 0f), 2.0f, 17f, 19f, 12, 0, 1);
                b.Box(new Vector3(5f, below, -3f), new Vector3(10f, 3.5f, 3f), 0, 1);  // pump house
                wallC = new Color(0.55f, 0.75f, 0.95f); trimC = new Color(0.35f, 0.37f, 0.4f);
                break;
            case Tool.Police:
                b.Box(new Vector3(-7f, below, -5f), new Vector3(7f, 7f, 5f), 0, 1);
                b.Box(new Vector3(-2.5f, 0f, 5f), new Vector3(2.5f, 3.2f, 6.4f), 2, 2);    // entrance
                b.Box(new Vector3(-7.2f, 6.2f, -5.2f), new Vector3(7.2f, 7.4f, 5.2f), 2, 2); // blue band
                wallC = new Color(0.82f, 0.86f, 0.92f); trimC = new Color(0.12f, 0.25f, 0.65f);
                break;
            case Tool.Fire:
                b.Box(new Vector3(-8f, below, -5.5f), new Vector3(8f, 6.5f, 5.5f), 0, 1);
                for (int i = 0; i < 3; i++)
                    b.Box(new Vector3(-6.5f + i * 4.6f, 0f, 5.5f), new Vector3(-3.4f + i * 4.6f, 4.2f, 5.9f), 2, 2);   // garage doors
                b.Box(new Vector3(5f, 6.5f, -3f), new Vector3(7.5f, 14f, -0.5f), 0, 1);      // hose tower
                wallC = new Color(0.85f, 0.18f, 0.15f); trimC = new Color(0.9f, 0.9f, 0.92f);
                break;
            case Tool.Health:
                b.Box(new Vector3(-8f, below, -6f), new Vector3(8f, 9f, 6f), 0, 1);
                b.Box(new Vector3(-0.9f, 4f, 6f), new Vector3(0.9f, 8.2f, 6.3f), 2, 2);      // red cross
                b.Box(new Vector3(-2.5f, 5.6f, 6f), new Vector3(2.5f, 7.0f, 6.3f), 2, 2);
                b.Box(new Vector3(-3f, 0f, 6f), new Vector3(3f, 3.2f, 7.5f), 0, 1);          // entrance canopy
                wallC = new Color(0.96f, 0.97f, 0.98f); trimC = new Color(0.9f, 0.15f, 0.2f);
                break;
            case Tool.Pump:
                b.Box(new Vector3(-3.5f, below, -3f), new Vector3(3.5f, 3.4f, 3f), 0, 1);
                b.Cyl(new Vector3(-5.8f, 0f, 0f), 1.6f, below, 3.8f, 12, 2, 2);
                b.Box(new Vector3(3.5f, 0.3f, -0.5f), new Vector3(8.5f, 1.3f, 0.5f), 2, 2);
                wallC = new Color(0.50f, 0.66f, 0.80f); roofC = new Color(0.30f, 0.36f, 0.44f); trimC = new Color(0.82f, 0.85f, 0.88f);
                break;
            case Tool.Park:
                b.Box(new Vector3(-7f, -0.6f, -7f), new Vector3(7f, 0.12f, 7f), 0, 1);          // lawn
                b.Box(new Vector3(-0.8f, 0.12f, -7f), new Vector3(0.8f, 0.16f, 7f), 2, 2);      // paths
                b.Box(new Vector3(-7f, 0.12f, -0.8f), new Vector3(7f, 0.16f, 0.8f), 2, 2);
                wallC = new Color(0.30f, 0.46f, 0.26f); roofC = new Color(0.30f, 0.42f, 0.20f); trimC = new Color(0.70f, 0.67f, 0.60f);
                break;
            default: // School
                var min = new Vector3(-10f, below, -4.5f); var max = new Vector3(10f, 5f, 4.5f);
                b.Box(min, max, 0, -1);
                b.Gable(min, max, 2f, 0.5f);
                b.Box(new Vector3(-1.4f, 5f, -1.4f), new Vector3(1.4f, 10f, 1.4f), 0, 1);    // clock tower
                b.Box(new Vector3(-3f, 0f, 4.5f), new Vector3(3f, 3.4f, 5.8f), 2, 2);
                wallC = new Color(0.96f, 0.82f, 0.42f); roofC = new Color(0.62f, 0.28f, 0.22f); trimC = new Color(0.97f, 0.97f, 0.95f);
                roofMat = tileRoof;
                break;
        }

        var go = new GameObject(kind.ToString());
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { concrete, roofMat, concrete };
        mpb.Clear(); mpb.SetColor("_BaseColor", wallC); mr.SetPropertyBlock(mpb, 0);
        mpb.Clear(); mpb.SetColor("_BaseColor", roofC); mr.SetPropertyBlock(mpb, 1);
        mpb.Clear(); mpb.SetColor("_BaseColor", trimC); mr.SetPropertyBlock(mpb, 2);
        if (kind == Tool.Park)
        {
            void Prop(string n, float foot, float h, float x, float z, float yaw)
            {
                var g = AssetLib.Spawn(n, foot, h, 0.05f);
                if (g == null) return;
                g.transform.SetParent(go.transform, false);
                g.transform.localPosition = new Vector3(x, 0.14f, z);
                g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            void Tree(Nature.Kind k, float h, float x, float z, float yaw, int variant)
            {
                var g = Nature.Spawn(k, h, variant);
                g.transform.SetParent(go.transform, false);
                g.transform.localPosition = new Vector3(x, 0.1f, z);
                g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            if (TreeSystem.Realistic)
            {
                Tree(Nature.Kind.Broadleaf, 9f, -4.2f, -4.2f, 0f, 0);
                Tree(Nature.Kind.Broadleaf, 10f, 4.2f, 4.2f, 90f, 1);
                Tree(Nature.Kind.Broadleaf, 7f, 4.4f, -4.4f, 40f, 2);
                Tree(Nature.Kind.Conifer, 9f, -4.4f, 4.4f, 200f, 3);
                Tree(Nature.Kind.Bush, 1.3f, -6f, 0f, 0f, 0);
                Tree(Nature.Kind.Bush, 1.3f, 6f, 0f, 0f, 1);
            }
            else
            {
                Prop("SM_LPC_Park_TreeBroadleafMature_01", 5.5f, 8f, -4.2f, -4.2f, 0f);
                Prop("SM_LPC_Park_TreeBroadleafSpreading_01", 5.5f, 8f, 4.2f, 4.2f, 90f);
                Prop("SM_LPC_Park_TreeBroadleafYoung_01", 4f, 6f, 4.4f, -4.4f, 40f);
                Prop("SM_LPC_Park_TreeBroadleafYoung_01", 4f, 6f, -4.4f, 4.4f, 200f);
                Prop("Prop_Bush_01", 1.4f, 1.2f, -6f, 0f, 0f);
                Prop("Prop_Bush_02", 1.4f, 1.2f, 6f, 0f, 0f);
            }
            Prop("SM_LPC_Park_FlowerBedRound_01", 3.2f, 0.8f, 0f, 0f, 0f);
            Prop("SM_LPC_Street_BenchStreetSlat_01", 1.9f, 1.0f, 2.4f, 0.9f, 0f);
            Prop("SM_LPC_Street_BenchStreetSlat_01", 1.9f, 1.0f, -2.4f, -0.9f, 180f);
        }
        return go;
    }

    /// <summary>A planted field: tilled soil with rows of a crop.</summary>
    public static GameObject CreateFarm(int seed)
    {
        Init();
        var r = new System.Random(seed * 13 + 5);
        var b = new Builder();
        Color[] crops =
        {
            new Color(0.86f, 0.72f, 0.30f),   // wheat
            new Color(0.38f, 0.60f, 0.24f),   // green crop
            new Color(0.55f, 0.74f, 0.34f),   // lettuce
            new Color(0.50f, 0.36f, 0.22f)    // freshly tilled
        };
        int k = r.Next(crops.Length);
        float rowH = k == 0 ? 0.55f : k == 3 ? 0.10f : 0.30f;
        b.Box(new Vector3(-3.95f, -1.2f, -3.95f), new Vector3(3.95f, 0.08f, 3.95f), 0, 0);
        for (int i = 0; i < 7; i++)
        {
            float z = -3.4f + i * 1.13f;
            b.Box(new Vector3(-3.75f, 0.08f, z - 0.34f), new Vector3(3.75f, 0.08f + rowH, z + 0.34f), 1, 1);
        }
        var go = new GameObject("Field");
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { concrete, concrete, concrete };
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.40f, 0.29f, 0.18f)); mr.SetPropertyBlock(mpb, 0);
        mpb.Clear(); mpb.SetColor("_BaseColor", crops[k]); mr.SetPropertyBlock(mpb, 1);
        return go;
    }
}
