using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Our own buildings, made entirely in code, in a European style: pastel plaster and brick façades, tall windows,
/// shutters, balconies with iron railings, mansard roofs with dormers, clay-tile roofs, striped café awnings
/// and a low, dense skyline. Windows glow after dark.
/// Mesh parts: 0 brick, 1 roof, 2 stone trim, 3 lit glass, 4 frames and railings, 5 plaster, 6 shutters, 7 awning, 8 dark glass.
/// </summary>
public static partial class BuildingFactory
{
    static Material ownBrick, ownPlaster, ownGlass, ownGlassDark, ownFrame, ownSlate, ownFlatRoof, ownTrim, ownAccent;
    static bool ownReady;
    /// <summary>Set by the zone system before a building is made: which district it stands in.</summary>
    public static int CurrentDistrict;

    // anisotropic filtering keeps roof tiles and brick courses crisp at the low, raking angle the town is seen from
    // (without it they blur into flat colour, which reads as plastic)
    static Texture2D Tex(string path) { var t = Resources.Load<Texture2D>(path); if (t != null) t.anisoLevel = 8; return t; }

    /// <summary>A Lit material with colour, depth (normal), roughness and occlusion maps.</summary>
    static Material Pbr(string set, Vector2 tile, float smoothScale)
    {
        var m = Mats.Make(Color.white);
        var c = Tex("PBR/" + set + "_BaseColor");
        if (c == null) return m;
        m.SetTexture("_BaseMap", c);
        m.SetTextureScale("_BaseMap", tile);
        var n = Tex("PBR/" + set + "_Normal");
        if (n != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", n); m.SetTextureScale("_BumpMap", tile); m.SetFloat("_BumpScale", 1.0f); m.EnableKeyword("_NORMALMAP"); }
        var mask = Tex("PBR/" + set + "_Mask");
        if (mask != null && m.HasProperty("_MetallicGlossMap")) { m.SetTexture("_MetallicGlossMap", mask); m.SetTextureScale("_MetallicGlossMap", tile); m.SetFloat("_Smoothness", smoothScale); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        var occ = Tex("PBR/" + set + "_Occ");
        if (occ != null && m.HasProperty("_OcclusionMap")) { m.SetTexture("_OcclusionMap", occ); m.SetTextureScale("_OcclusionMap", tile); m.SetFloat("_OcclusionStrength", 0.9f); m.EnableKeyword("_OCCLUSIONMAP"); }
        return m;
    }

    static void OwnInit()
    {
        if (ownReady) return;
        ownReady = true;
        Init();
        // the stone-trim material is the one that renders correctly, so walls use it with different tints
        ownBrick = Pbr("Trim", new Vector2(1.6f, 1.6f), 1f);
        ownPlaster = Pbr("Trim", new Vector2(1.0f, 1.0f), 1f);
        ownSlate = Pbr("RoofSlate", new Vector2(1.2f, 1.2f), 1f);
        ownTrim = Pbr("Trim", new Vector2(1.0f, 1.0f), 1f);
        ownFlatRoof = gravelRoof;
        ownGlass = Mats.Make(new Color(0.46f, 0.60f, 0.70f));       // windows that glow at night
        ownGlassDark = Mats.Make(new Color(0.46f, 0.60f, 0.70f));   // windows that stay dark
        foreach (var g in new[] { ownGlass, ownGlassDark })
        {
            if (g.HasProperty("_Smoothness")) g.SetFloat("_Smoothness", 0.75f);
            if (g.HasProperty("_Metallic")) g.SetFloat("_Metallic", 0.05f);
        }
        ownGlass.EnableKeyword("_EMISSION");
        if (ownGlass.HasProperty("_EmissionColor")) ownGlass.SetColor("_EmissionColor", nightOn ? new Color(1.0f, 0.72f, 0.38f) * 2.2f : Color.black);
        ownFrame = Mats.Make(new Color(0.9f, 0.9f, 0.88f));
        if (ownFrame.HasProperty("_Smoothness")) ownFrame.SetFloat("_Smoothness", 0.35f);
        ownAccent = Mats.Make(Color.white);
        if (ownAccent.HasProperty("_Smoothness")) ownAccent.SetFloat("_Smoothness", 0.25f);
    }

    /// <summary>Called at dusk and dawn: lit windows glow warm after dark.</summary>
    public static void SetNightGlow(bool on)
    {
        nightOn = on;
        if (!ownReady || ownGlass == null || !ownGlass.HasProperty("_EmissionColor")) return;
        Color e = on ? new Color(1.0f, 0.72f, 0.38f) * 2.2f : Color.black;
        ownGlass.SetColor("_EmissionColor", e);
        foreach (var g in glassClones) if (g != null) g.SetColor("_EmissionColor", e);
    }

    // ---------- shared tinted materials ----------
    // Buildings are coloured per part. Doing that with property blocks stops the SRP Batcher from batching them, which
    // made large towns CPU-bound (about 18 fps). Bake turns each colour into a shared material instead: the number of
    // distinct colours is small, so a few hundred materials serve thousands of buildings, and they batch.
    static readonly Dictionary<(int, int, int, int, int), Material> tinted = new Dictionary<(int, int, int, int, int), Material>();
    static readonly List<Material> glassClones = new List<Material>();
    static MaterialPropertyBlock probe;

    /// <summary>
    /// Real materials, not paint: every tint is pulled a fifth of the way towards grey (brick, tile, render and
    /// paint are all duller than a pure colour), and each building weathers a little differently, so a street is not
    /// a row of identical colours. Three levels of weathering keep the number of shared materials small.
    /// </summary>
    static Color Weather(Color c, int level)
    {
        float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        Color grey = new Color(lum, lum, lum, c.a);
        Color d = Color.Lerp(c, grey, 0.18f);
        float k = level == 0 ? 0.93f : level == 1 ? 0.99f : 1.05f;
        // older, darker surfaces drift a touch towards brown-green (soot, lichen and moss)
        d = Color.Lerp(d * k, new Color(d.r * 0.92f, d.g * 0.95f, d.b * 0.86f, d.a) * k, level == 0 ? 0.6f : 0f);
        d.a = c.a;
        return d;
    }
    static int weatherCounter;

    public static void Bake(GameObject go)
    {
        if (go == null) return;
        if (probe == null) probe = new MaterialPropertyBlock();
        int level = (weatherCounter++ * 7 + go.name.Length) % 3;
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!mr.HasPropertyBlock()) continue;
            var mats = mr.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                mr.GetPropertyBlock(probe, i);
                if (probe.isEmpty) mr.GetPropertyBlock(probe);
                if (probe.isEmpty || !probe.HasColor("_BaseColor")) continue;
                var tint = probe.GetColor("_BaseColor");
                mats[i] = Tinted(mats[i], mats[i] == ownGlass || mats[i] == ownGlassDark ? tint : Weather(tint, level));
                changed = true;
            }
            if (!changed) continue;
            for (int i = 0; i < mats.Length; i++) mr.SetPropertyBlock(null, i);
            mr.SetPropertyBlock(null);
            mr.sharedMaterials = mats;
        }
        // a renderer with more materials than its mesh has parts draws the last part again for each extra one:
        // wasted draw calls, and the wrong colour flickering over it. Keep one material per part.
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            int parts = mf.sharedMesh.subMeshCount;
            var mats = mr.sharedMaterials;
            if (parts <= 0 || mats.Length <= parts || mr.HasPropertyBlock()) continue;
            System.Array.Resize(ref mats, parts);
            mr.sharedMaterials = mats;
        }
    }

    // ---------- weathering ----------
    static Texture2D grime;

    static float Hash(int i, int j) { return Mathf.Repeat(Mathf.Sin(i * 127.1f + j * 311.7f) * 43758.5453f, 1f); }

    /// <summary>Value noise that repeats every px by py cells, so the texture tiles without seams.</summary>
    static float Noise(float x, float y, int px, int py)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int x0 = ((xi % px) + px) % px, x1 = (x0 + 1) % px, y0 = ((yi % py) + py) % py, y1 = (y0 + 1) % py;
        float a = Mathf.Lerp(Hash(x0, y0), Hash(x1, y0), fx), b = Mathf.Lerp(Hash(x0, y1), Hash(x1, y1), fx);
        return Mathf.Lerp(a, b, fy);
    }

    /// <summary>
    /// Weather on a real wall or roof, as the photographs show it: broad patches of soot, damp and lichen several
    /// metres across, rain streaks running down (walls and roof slopes both run "down" the texture's V), and fine
    /// mottling. Grey around 0.5, multiplied over the surface (0.5 leaves it unchanged), one tile about 30 m.
    /// </summary>
    static Texture2D Grime()
    {
        if (grime != null) return grime;
        const int N = 512;
        grime = new Texture2D(N, N, TextureFormat.RGBA32, true, false) { name = "Grime", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float blotch = 0.5f * Noise(u * 4, v * 4, 4, 4) + 0.3f * Noise(u * 9, v * 9, 9, 9) + 0.2f * Noise(u * 23, v * 23, 23, 23);
                float streak = Noise(u * 48, v * 3, 48, 3) * Noise(u * 20, v * 6, 20, 6);
                float fine = Noise(u * 90, v * 90, 90, 90) - 0.5f;
                float g = 1f - 0.30f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.8f, blotch))
                             - 0.16f * streak
                             + 0.07f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.1f, blotch))   // a few clean, sun-bleached patches
                             + 0.06f * fine;
                byte k = (byte)Mathf.Clamp(Mathf.RoundToInt(g * 0.5f * 255f), 0, 255);
                px[y * N + x] = new Color32(k, k, k, 255);
            }
        grime.SetPixels32(px);
        grime.Apply(true, true);
        return grime;
    }

    /// <summary>Lays the weathering over a building material, at a different place on the texture for each one.</summary>
    static void Weathered(Material t, int salt)
    {
        if (!t.HasProperty("_DetailAlbedoMap")) return;
        t.SetTexture("_DetailAlbedoMap", Grime());
        t.SetTextureScale("_DetailAlbedoMap", new Vector2(0.1f, 0.1f));
        t.SetTextureOffset("_DetailAlbedoMap", new Vector2(Hash(salt, 7), Hash(salt, 13)));
        if (t.HasProperty("_DetailAlbedoMapScale")) t.SetFloat("_DetailAlbedoMapScale", 1f);
        t.EnableKeyword("_DETAIL_MULX2");
    }

    static Material Tinted(Material m, Color c)
    {
        var key = (m.GetInstanceID(), Mathf.RoundToInt(c.r * 64f), Mathf.RoundToInt(c.g * 64f), Mathf.RoundToInt(c.b * 64f), Mathf.RoundToInt(c.a * 16f));
        if (tinted.TryGetValue(key, out var t) && t != null) return t;
        t = new Material(m);
        t.SetColor("_BaseColor", c);
        if (m != ownGlass && m != ownGlassDark) Weathered(t, key.GetHashCode());
        if (m == ownGlass) glassClones.Add(t);
        tinted[key] = t;
        return t;
    }
    static bool nightOn;

    // ---- small box helpers (all faces are axis-aligned: normals point along +-X or +-Z) ----
    static void SlabBox(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, float d0, float d1, int part)
    {
        Vector3 a = c + t * hw + Vector3.up * hh + n * d1;
        Vector3 e = c - t * hw - Vector3.up * hh + n * d0;
        b.Box(Vector3.Min(a, e), Vector3.Max(a, e), part, part);
    }

    static void Window(Builder b, System.Random r, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, bool shutters)
    {
        int glass = r.NextDouble() < 0.5 ? 3 : 8;
        SlabBox(b, c, n, t, hw, hh, -0.04f, 0.03f, glass);                                          // glass
        SlabBox(b, c + Vector3.up * (hh - 0.035f), n, t, hw, 0.035f, 0f, 0.10f, 4);                  // top frame
        SlabBox(b, c - Vector3.up * (hh - 0.035f), n, t, hw, 0.035f, 0f, 0.10f, 4);                  // bottom frame
        SlabBox(b, c + t * (hw - 0.035f), n, t, 0.035f, hh, 0f, 0.10f, 4);                           // sides
        SlabBox(b, c - t * (hw - 0.035f), n, t, 0.035f, hh, 0f, 0.10f, 4);
        SlabBox(b, c, n, t, 0.02f, hh, 0f, 0.09f, 4);                                                // centre bar
        SlabBox(b, c + Vector3.up * (hh * 0.25f), n, t, hw, 0.02f, 0f, 0.09f, 4);                    // transom
        SlabBox(b, c - Vector3.up * (hh + 0.05f), n, t, hw + 0.12f, 0.05f, 0f, 0.24f, 2);            // sill
        SlabBox(b, c + Vector3.up * (hh + 0.07f), n, t, hw + 0.09f, 0.07f, 0f, 0.14f, 2);            // lintel
        if (shutters)
        {
            SlabBox(b, c + t * (hw + 0.22f), n, t, 0.2f, hh + 0.05f, 0f, 0.07f, 6);
            SlabBox(b, c - t * (hw + 0.22f), n, t, 0.2f, hh + 0.05f, 0f, 0.07f, 6);
        }
    }

    /// <summary>A balcony with an iron railing across a stretch of front wall.</summary>
    static void Balcony(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw)
    {
        SlabBox(b, c, n, t, hw, 0.05f, 0f, 0.85f, 2);                                              // slab
        SlabBox(b, c + Vector3.up * 1.0f, n, t, hw, 0.03f, 0.80f, 0.85f, 4);                       // top rail
        SlabBox(b, c + Vector3.up * 0.1f, n, t, hw, 0.03f, 0.80f, 0.85f, 4);                       // bottom rail
        SlabBox(b, c + t * hw + Vector3.up * 0.5f, n, t, 0.03f, 0.5f, 0f, 0.85f, 4);               // ends
        SlabBox(b, c - t * hw + Vector3.up * 0.5f, n, t, 0.03f, 0.5f, 0f, 0.85f, 4);
        int bars = Mathf.Max(3, Mathf.RoundToInt(hw * 5f));
        for (int i = 0; i < bars; i++)
        {
            float x = Mathf.Lerp(-hw + 0.1f, hw - 0.1f, i / (float)(bars - 1));
            SlabBox(b, c + t * x + Vector3.up * 0.55f, n, t, 0.015f, 0.45f, 0.82f, 0.84f, 4);      // balusters
        }
    }

    /// <summary>A sloping roof storey (mansard) with dormer windows on all four sides.</summary>
    static void Mansard(Builder b, System.Random r, float h, float S, float rise, float inset)
    {
        float yT = h + rise, sT = S - inset;
        var a = new Vector3(-S, h, S); var bb = new Vector3(S, h, S); var cc = new Vector3(S, h, -S); var dd = new Vector3(-S, h, -S);
        var a2 = new Vector3(-sT, yT, sT); var b2 = new Vector3(sT, yT, sT); var c2 = new Vector3(sT, yT, -sT); var d2 = new Vector3(-sT, yT, -sT);
        b.Quad(a, bb, b2, a2, new Vector3(0f, inset, rise), 1);          // front
        b.Quad(bb, cc, c2, b2, new Vector3(rise, inset, 0f), 1);         // right
        b.Quad(cc, dd, d2, c2, new Vector3(0f, inset, -rise), 1);        // back
        b.Quad(dd, a, a2, d2, new Vector3(-rise, inset, 0f), 1);         // left
        b.Quad(a2, b2, c2, d2, Vector3.up, 1);                           // flat top

        // dormers sit on the slope
        Vector3[] normals = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 n = normals[side];
            Vector3 t = new Vector3(n.z, 0f, -n.x);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 c = n * (S - inset * 0.45f) + t * (i * 1.6f) + Vector3.up * (h + rise * 0.45f);
                SlabBox(b, c, n, t, 0.5f, 0.45f, -0.3f, 0.35f, 1);                      // dormer body
                SlabBox(b, c, n, t, 0.34f, 0.3f, 0.34f, 0.40f, r.NextDouble() < 0.5 ? 3 : 8);   // its window
                SlabBox(b, c + Vector3.up * 0.5f, n, t, 0.58f, 0.05f, -0.3f, 0.45f, 2);  // little roof edge
            }
        }
    }

    /// <summary>One house, apartment block, shop or office. Front faces +Z, bottom reaches into the ground.</summary>
    static GameObject CreateOwn(Tool zone, int level, int seed)
    {
        OwnInit();
        var r = new System.Random(seed * 17 + (int)zone * 131 + level * 7);
        var b = new Builder();
        const float below = -1.5f, FH = 3.1f, S = 3.3f;

        bool res = zone == Tool.Residential;
        // a low, dense European skyline: mostly 3 to 6 storeys, the odd glass office tower
        int floors = res ? (level == 1 ? 2 : level == 2 ? r.Next(3, 5) : r.Next(5, 7))
                         : (level == 1 ? 2 : level == 2 ? r.Next(3, 5) : r.Next(5, 8));
        bool house = res && level == 1;
        bool shop = !res && level <= 2;
        int dist = CurrentDistrict;      // 0 old town, 1 garden quarter, 2 market quarter, 3 modern quarter
        bool glassTower = !res && level == 3 && r.NextDouble() < (forceOffice ? 0.65 : dist == 3 ? 0.4 : 0.18);
        if (glassTower) floors = r.Next(8, 11);
        bool block = !house && !shop && !glassTower;             // apartment block or stone office
        bool mansard = block && r.NextDouble() < (dist == 0 ? 0.92 : dist == 1 ? 0.35 : dist == 2 ? 0.5 : 0.0);
        bool shutters = dist != 3 && (house || (block && level == 2 && r.NextDouble() < (dist == 2 ? 0.4 : 0.7)));
        int wall = house ? (r.NextDouble() < 0.7 ? 5 : 0) : (level == 2 ? (r.NextDouble() < 0.5 ? 0 : 5) : 5);
        if (dist == 2 && !house) wall = r.NextDouble() < 0.8 ? 0 : 5;          // market quarter: brick fronts
        if (dist == 1 && !house && floors > 3) floors--;                       // garden quarter: lower
        if (dist == 3 && block) floors++;                                      // modern quarter: a storey taller
        float h = floors * FH;

        // main block and plinth
        b.Box(new Vector3(-S, below, -S), new Vector3(S, h, S), glassTower ? 5 : wall, -1);
        b.Box(new Vector3(-S - 0.06f, 0f, -S - 0.06f), new Vector3(S + 0.06f, 0.55f, S + 0.06f), 2, 2);          // base course
        // string courses between the floors of larger buildings
        if (!house && floors >= 3)
            for (int f = 1; f < floors; f += 2)
                b.Box(new Vector3(-S - 0.04f, f * FH - 0.07f, -S - 0.04f), new Vector3(S + 0.04f, f * FH + 0.07f, S + 0.04f), 2, 2);

        // facades on all four sides
        Vector3[] normals = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 n = normals[side];
            Vector3 t = new Vector3(n.z, 0f, -n.x);
            bool front = side == 0;
            for (int f = 0; f < floors; f++)
            {
                float y0 = f * FH;
                if (glassTower)
                {
                    // glass curtain wall: a glass band per floor, slim mullions, a solid band between floors
                    Vector3 c = n * S + Vector3.up * (y0 + 1.55f);
                    SlabBox(b, c, n, t, S - 0.15f, 1.15f, -0.03f, 0.05f, f % 2 == 0 ? 3 : 8);
                    for (int m = -4; m <= 4; m++) SlabBox(b, c + t * (m * 0.73f), n, t, 0.03f, 1.15f, 0f, 0.1f, 4);
                    SlabBox(b, n * S + Vector3.up * (y0 + 0.2f), n, t, S, 0.2f, 0f, 0.14f, 2);
                    continue;
                }
                bool balconyFloor = front && block && floors >= 3 && (f == 1 || (f == 3 && floors >= 5));
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * 2.2f;
                    if (f == 0 && front && house && i == 0)
                    {
                        // front door
                        Vector3 dc = n * S + t * x + Vector3.up * 1.05f;
                        SlabBox(b, dc, n, t, 0.5f, 1.05f, -0.03f, 0.05f, 6);
                        SlabBox(b, dc + Vector3.up * 1.15f, n, t, 0.62f, 0.07f, 0f, 0.14f, 2);
                        SlabBox(b, n * S + t * x + Vector3.up * 0.04f, n, t, 0.7f, 0.04f, 0f, 0.4f, 2);        // step
                        continue;
                    }
                    if (f == 0 && shop && front) continue;   // the shopfront replaces the ground-floor windows
                    if (f == 0 && block && front && i == 0)
                    {
                        // street door of an apartment block
                        Vector3 dc = n * S + t * x + Vector3.up * 1.15f;
                        SlabBox(b, dc, n, t, 0.6f, 1.15f, -0.03f, 0.05f, 6);
                        SlabBox(b, dc + Vector3.up * 1.28f, n, t, 0.74f, 0.08f, 0f, 0.16f, 2);
                        continue;
                    }
                    bool tall = block && f > 0;                                  // tall French windows on the upper floors
                    float hh = tall ? 0.82f : 0.6f;
                    float wy = y0 + (f == 0 ? 1.6f : tall ? 1.65f : 1.5f);
                    Window(b, r, n * S + t * x + Vector3.up * wy, n, t, 0.42f, hh, shutters && (front || side == 2));
                }
                if (balconyFloor) Balcony(b, n * S + Vector3.up * (y0 + 0.5f), n, t, S - 0.35f);
            }

            if (shop && front)
            {
                // shopfront: big glass window, door, sign band and a striped awning
                Vector3 c = n * S + Vector3.up * 1.45f;
                SlabBox(b, c - t * 0.9f, n, t, 1.35f, 1.0f, -0.04f, 0.04f, 3);
                SlabBox(b, c + t * 2.15f, n, t, 0.65f, 1.0f, -0.04f, 0.04f, 8);
                for (int m = -1; m <= 1; m++) SlabBox(b, c + t * (m * 1.3f - 0.9f), n, t, 0.04f, 1.0f, 0f, 0.1f, 4);
                SlabBox(b, n * S + t * 2.15f + Vector3.up * 1.0f, n, t, 0.5f, 1.0f, -0.03f, 0.07f, 4);                  // door
                SlabBox(b, n * S + Vector3.up * 2.85f, n, t, S - 0.1f, 0.2f, 0f, 0.14f, 2);                              // sign band
                for (int k = 0; k < 6; k++)                                                                              // striped awning
                    SlabBox(b, n * S + t * (-2.75f + k * 1.1f) + Vector3.up * 2.6f, n, t, 0.55f, 0.07f, 0f, 1.3f, k % 2 == 0 ? 7 : 2);
            }
        }

        // roof
        if (house)
        {
            var min = new Vector3(-S, below, -S); var max = new Vector3(S, h, S);
            b.Gable(min, max, R(r, 2.4f, 3.2f), 0.5f);
            float cx = R(r, -1.8f, 1.8f);
            b.Box(new Vector3(cx - 0.4f, h, S * 0.2f), new Vector3(cx + 0.4f, h + 3.2f, S * 0.2f + 0.8f), 5, 2);   // chimney
            b.Box(new Vector3(cx - 0.5f, h + 3.2f, S * 0.2f - 0.1f), new Vector3(cx + 0.5f, h + 3.45f, S * 0.2f + 0.9f), 2, 2);
        }
        else if (mansard)
        {
            b.Box(new Vector3(-S - 0.22f, h - 0.05f, -S - 0.22f), new Vector3(S + 0.22f, h + 0.2f, S + 0.22f), 2, 2);   // cornice
            Mansard(b, r, h + 0.2f, S + 0.1f, 1.7f, 0.7f);
            b.Box(new Vector3(-0.9f, h + 1.9f, -0.5f), new Vector3(-0.2f, h + 3.2f, 0.2f), 5, 2);                      // chimney stacks
            b.Box(new Vector3(0.7f, h + 1.9f, -0.5f), new Vector3(1.4f, h + 3.0f, 0.2f), 5, 2);
        }
        else
        {
            b.Box(new Vector3(-S - 0.22f, h - 0.05f, -S - 0.22f), new Vector3(S + 0.22f, h + 0.22f, S + 0.22f), 2, 2);   // cornice
            b.Box(new Vector3(-S + 0.3f, h + 0.22f, -S + 0.3f), new Vector3(S - 0.3f, h + 0.32f, S - 0.3f), 1, 1);       // roof
            b.Box(new Vector3(-1.2f, h + 0.32f, -1.0f), new Vector3(1.0f, h + 1.4f, 1.2f), 5, 2);                      // stair head
            if (glassTower) b.Box(new Vector3(-0.15f, h + 1.4f, -0.15f), new Vector3(0.15f, h + 4.4f, 0.15f), 4, 4);   // antenna
        }

        var go = new GameObject((res ? "Home" : "Office") + " L" + level);
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        Material roof = house || mansard ? ownSlate : ownFlatRoof;
        mr.sharedMaterials = new[] { ownBrick, roof, ownTrim, ownGlass, ownFrame, ownPlaster, ownAccent, ownAccent, ownGlassDark };

        // European palette: pastel plasters, warm brick, terracotta and zinc roofs, painted shutters
        Color[] plasters =
        {
            new Color(1.15f, 1.10f, 0.95f),   // cream
            new Color(1.15f, 0.98f, 0.72f),   // ochre
            new Color(1.15f, 0.92f, 0.86f),   // soft pink
            new Color(0.90f, 1.02f, 1.14f),   // pale blue
            new Color(0.92f, 1.08f, 0.92f),   // sage
            new Color(1.05f, 1.02f, 0.98f),   // limestone
            new Color(1.18f, 1.00f, 0.80f)    // apricot
        };
        Color[] bricks = { new Color(1.25f, 0.70f, 0.55f), new Color(1.15f, 0.62f, 0.50f), new Color(1.05f, 0.58f, 0.46f), new Color(1.20f, 0.78f, 0.60f) };
        Color[] shutterCols = { new Color(0.16f, 0.34f, 0.24f), new Color(0.18f, 0.26f, 0.44f), new Color(0.50f, 0.14f, 0.16f), new Color(0.92f, 0.90f, 0.82f), new Color(0.24f, 0.26f, 0.28f) };
        Color[] awningCols = { new Color(0.75f, 0.12f, 0.14f), new Color(0.14f, 0.40f, 0.26f), new Color(0.16f, 0.28f, 0.55f), new Color(0.90f, 0.62f, 0.12f) };
        Color[] modern = { new Color(1.1f, 1.08f, 1.04f), new Color(1.0f, 1.0f, 1.02f), new Color(0.9f, 0.93f, 0.97f), new Color(1.05f, 1.02f, 0.95f) };
        Color[] market = { new Color(1.18f, 1.00f, 0.80f), new Color(1.15f, 0.98f, 0.72f), new Color(1.15f, 0.92f, 0.86f), new Color(1.15f, 1.10f, 0.95f) };
        Color[] pal = dist == 3 ? modern : dist == 2 ? market : plasters;
        bool darkFrames = dist == 3 || r.NextDouble() < 0.4;
        Color shutterCol = shutterCols[r.Next(shutterCols.Length)];

        mpb.Clear(); mpb.SetColor("_BaseColor", bricks[r.Next(bricks.Length)]); mr.SetPropertyBlock(mpb, 0);
        Color roofCol = house ? (r.NextDouble() < (dist == 1 ? 1.0 : dist == 3 ? 0.3 : 0.75) ? new Color(2.1f, 1.05f, 0.80f) : new Color(1.75f, 1.7f, 1.8f))      // terracotta tiles or slate
                      : mansard ? new Color(1.45f, 1.55f, 1.7f)                                                          // zinc grey-blue
                      : new Color(0.70f, 0.70f, 0.70f);
        mpb.Clear(); mpb.SetColor("_BaseColor", roofCol); mr.SetPropertyBlock(mpb, 1);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.80f)); mr.SetPropertyBlock(mpb, 2);
        mpb.Clear(); mpb.SetColor("_BaseColor", glassTower ? new Color(0.80f, 0.92f, 1.0f) : new Color(0.30f, 0.38f, 0.46f)); mr.SetPropertyBlock(mpb, 3);
        mpb.Clear(); mpb.SetColor("_BaseColor", darkFrames || shop ? new Color(0.16f, 0.17f, 0.18f) : new Color(0.93f, 0.93f, 0.90f)); mr.SetPropertyBlock(mpb, 4);
        mpb.Clear(); mpb.SetColor("_BaseColor", glassTower ? new Color(0.70f, 0.74f, 0.78f) : pal[r.Next(pal.Length)]); mr.SetPropertyBlock(mpb, 5);
        mpb.Clear(); mpb.SetColor("_BaseColor", shutterCol); mr.SetPropertyBlock(mpb, 6);
        mpb.Clear(); mpb.SetColor("_BaseColor", awningCols[r.Next(awningCols.Length)]); mr.SetPropertyBlock(mpb, 7);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.24f, 0.30f, 0.37f)); mr.SetPropertyBlock(mpb, 8);
        return go;
    }
}
