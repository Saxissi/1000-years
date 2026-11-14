using UnityEngine;

/// <summary>
/// Procedural 1.2 km map: a gently rolling buildable valley in the middle,
/// hills and mountains around the edges, a winding river, lakes, farmland
/// and a mountain pass where the highway enters.
/// </summary>
public static class Terra
{
    public const float Size = 1200f;
    public const float Half = Size * 0.5f;
    public const float WaterLevel = -1.5f;
    public const float BuildLimit = 560f;

    const float SeedX = 137.2f, SeedZ = 91.7f;
    public static int Seed;
    public static bool PrebuiltFields = false;   // different seed = different hills; 0 is the classic map

    static float Fbm(float x, float z, int octaves, float freq)
    {
        float sum = 0f, amp = 1f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * (Mathf.PerlinNoise(x * freq + SeedX + Seed * 17.31f + i * 31.7f, z * freq + SeedZ + Seed * 9.77f - i * 17.3f) - 0.5f) * 2f;
            norm += amp;
            amp *= 0.5f;
            freq *= 2f;
        }
        return sum / norm;
    }

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    public static float RiverX(float z)
    {
        return -170f + 35f * Mathf.Sin(z * 0.012f + (Seed % 7) * 0.45f) + 18f * Mathf.Sin(z * 0.031f + 1.3f);
    }

    public static float RiverDist(float x, float z) { return Mathf.Abs(x - RiverX(z)); }

    public static float Height(float x, float z)
    {
        float dist = Mathf.Sqrt(x * x + z * z);
        float hills = Fbm(x, z, 5, 0.004f);
        float ridge = 1f - Mathf.Abs(Fbm(x + 500f, z - 300f, 4, 0.003f));

        float edge = Smooth((dist - 260f) / 300f);
        if (x < 0f) edge *= Mathf.Lerp(0.12f, 1f, Smooth(Mathf.Abs(z - 20f) / 140f)); // highway pass

        float h = hills * 1.0f + edge * (hills * 25f + ridge * ridge * 70f);

        float bank = Smooth((RiverDist(x, z) - 12f) / 30f);
        return Mathf.Lerp(-5f, h, bank);
    }

    /// <summary>
    /// Height a road surface sits at. On a bridge it is the deck; elsewhere the ground, or just above the river
    /// for a low road across the water (a causeway that floods can reach).
    /// </summary>
    public static float RoadHeight(float x, float z)
    {
        if (Bridges.Count > 0 && Bridges.TryHeight(x, z, out float deck)) return deck;
        return Mathf.Max(Height(x, z), WaterLevel + Floods.LowRoad);
    }

    static float Hash(int x, int z)
    {
        float s = Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.5453f;
        return s - Mathf.Floor(s);
    }

    /// <summary>True where the land is farmland (no trees grow there).</summary>
    public static bool IsField(float x, float z)
    {
        if (!PrebuiltFields) return false;   // the player zones farmland now
        float dist = Mathf.Sqrt(x * x + z * z);
        if (dist < 170f || dist > 520f) return false;
        if (RiverDist(x, z) < 45f) return false;
        if (Height(x, z) > 10f) return false;
        return Hash(Mathf.FloorToInt(x / 45f), Mathf.FloorToInt(z / 45f)) < 0.42f;
    }

    /// <summary>
    /// The ground: a Unity Terrain painted with photo-scanned layers (grass, meadow, rock, riverbank sand) by
    /// slope, height and closeness to the river. Falls back to the older single-mesh ground if the terrain
    /// shader or textures are missing. Height() stays the one source of truth for the shape.
    /// </summary>
    public static GameObject Build()
    {
        var go = BuildTerrain();
        if (go == null) go = BuildMesh();
        BuildWater();
        return go;
    }

    static Texture2D Pbr(string n) { var t = Resources.Load<Texture2D>("PBR/" + n); if (t != null) t.anisoLevel = 8; return t; }

    static TerrainLayer Layer(string name, float tile, float smooth, Color tint)
    {
        var c = Pbr(name + "_BaseColor");
        if (c == null) return null;
        var l = new TerrainLayer { diffuseTexture = c, tileSize = new Vector2(tile, tile) };
        l.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);     // balances the photo scans under the game's sun
        var n = Pbr(name + "_Normal");
        if (n != null) { l.normalMapTexture = n; l.normalScale = 1f; }
        var m = Pbr(name + "_Mask");
        if (m != null) { l.maskMapTexture = m; l.maskMapRemapMax = new Vector4(0f, 1f, 1f, smooth); }
        l.smoothness = smooth; l.metallic = 0f;
        return l;
    }

    static GameObject BuildTerrain()
    {
        var sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        // large tiles keep the repeat from showing as stripes from the usual camera height
        var grass = Layer("T_Grass", 13f, 0.35f, new Color(0.92f, 1.12f, 0.80f));
        var meadow = Layer("T_Meadow", 21f, 0.35f, new Color(0.88f, 0.98f, 0.72f));
        var rock = Layer("T_Rock", 26f, 0.5f, new Color(1.05f, 1.05f, 1.05f));
        var sand = Layer("T_Sand", 12f, 0.45f, new Color(1.0f, 1.0f, 1.0f));
        if (sh == null || grass == null || meadow == null || rock == null || sand == null) return null;

        const int hres = 1025;
        const float minH = -8f, range = 140f;
        var td = new TerrainData { heightmapResolution = hres };
        td.size = new Vector3(Size, range, Size);
        var hs = new float[hres, hres];
        for (int z = 0; z < hres; z++)
            for (int x = 0; x < hres; x++)
            {
                float wx = -Half + x * Size / (hres - 1), wz = -Half + z * Size / (hres - 1);
                hs[z, x] = Mathf.Clamp01((Height(wx, wz) - minH) / range);
            }
        td.SetHeights(0, 0, hs);
        td.terrainLayers = new[] { grass, meadow, rock, sand };

        // paint: rock on steep slopes and high ground, sand on the riverbanks, grass and meadow mixed by noise
        const int ares = 512;
        td.alphamapResolution = ares;
        var a = new float[ares, ares, 4];
        for (int z = 0; z < ares; z++)
            for (int x = 0; x < ares; x++)
            {
                float wx = -Half + (x + 0.5f) * Size / ares, wz = -Half + (z + 0.5f) * Size / ares;
                float h = Height(wx, wz);
                float slope = (Mathf.Abs(Height(wx + 2f, wz) - h) + Mathf.Abs(Height(wx, wz + 2f) - h)) * 0.5f;   // metres per 2 m
                float n1 = Mathf.PerlinNoise(wx * 0.006f + 3f, wz * 0.006f + 7f);
                float n2 = Mathf.PerlinNoise(wx * 0.03f + 11f, wz * 0.03f + 5f);
                float wRock = Smooth((slope - 0.7f) / 0.8f) + Smooth((h - 38f) / 20f) * 0.8f;
                float wSand = Smooth((WaterLevel + 1.6f - h) / 1.4f) + (RiverDist(wx, wz) < 20f ? Smooth((20f - RiverDist(wx, wz)) / 8f) * 0.6f : 0f);
                float wMeadow = Mathf.Clamp01(n1 * 1.2f - 0.55f + (n2 - 0.5f) * 0.5f + Smooth((h - 15f) / 25f) * 0.45f);
                float wGrass = 1f - wMeadow;
                float rest = Mathf.Clamp01(1f - wRock - wSand);
                float sum = wRock + wSand + rest;
                a[z, x, 0] = wGrass * rest / sum;
                a[z, x, 1] = wMeadow * rest / sum;
                a[z, x, 2] = wRock / sum;
                a[z, x, 3] = wSand / sum;
            }
        td.SetAlphamaps(0, 0, a);

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Terrain";
        go.transform.position = new Vector3(-Half, minH, -Half);
        var t = go.GetComponent<Terrain>();
        t.materialTemplate = new Material(sh);
        t.heightmapPixelError = 2f;
        t.basemapDistance = 2500f;          // always use the full-detail layers
        t.drawInstanced = false;            // instanced terrain needs per-pixel normal variants; plain drawing is safe in builds
        t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        t.drawTreesAndFoliage = false;      // trees are drawn by TreeSystem
        return go;
    }

    static GameObject BuildMesh()
    {
        const int res = 241; // 5 m between vertices
        float step = Size / (res - 1);
        var verts = new Vector3[res * res];
        var uvs = new Vector2[res * res];
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float wx = -Half + x * step, wz = -Half + z * step;
                verts[z * res + x] = new Vector3(wx, Height(wx, wz), wz);
                uvs[z * res + x] = new Vector2(x / (float)(res - 1), z / (float)(res - 1));
            }
        var tris = new int[(res - 1) * (res - 1) * 6];
        int t = 0;
        for (int z = 0; z < res - 1; z++)
            for (int x = 0; x < res - 1; x++)
            {
                int a = z * res + x, b = a + 1, c = a + res, d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Terrain");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mat = Mats.Make(Color.white);
        var tex = BuildColourMap(1024);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        // fine grain so the ground is not a flat wash of colour close up
        if (mat.HasProperty("_DetailAlbedoMap"))
        {
            mat.SetTexture("_DetailAlbedoMap", Realism.GroundDetail());
            mat.SetTextureScale("_DetailAlbedoMap", new Vector2(260f, 260f));
            mat.SetFloat("_DetailAlbedoMapScale", 1.0f);
            mat.EnableKeyword("_DETAIL_MULX2");
        }
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static void BuildWater()
    {
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Water";
        Object.Destroy(water.GetComponent<Collider>());
        water.transform.position = new Vector3(0f, WaterLevel, 0f);
        water.transform.localScale = new Vector3(Size / 10f, 1f, Size / 10f);
        var wm = Mats.Make(new Color(0.08f, 0.17f, 0.19f));      // deep, slightly green river water
        if (wm.HasProperty("_Smoothness")) wm.SetFloat("_Smoothness", 0.94f);
        if (wm.HasProperty("_Metallic")) wm.SetFloat("_Metallic", 0.0f);
        if (wm.HasProperty("_BumpMap"))
        {
            // small moving ripples that catch the sky and the sun
            wm.SetTexture("_BumpMap", Realism.WaterNormal());
            wm.SetTextureScale("_BumpMap", new Vector2(70f, 70f));
            wm.SetFloat("_BumpScale", 0.55f);
            wm.EnableKeyword("_NORMALMAP");
        }
        water.AddComponent<WaterFlow>();
        water.GetComponent<Renderer>().sharedMaterial = wm;
    }

    static Texture2D BuildColourMap(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        Color grassA = new Color(0.26f, 0.36f, 0.18f), grassB = new Color(0.36f, 0.44f, 0.23f);     // damp English pasture
        Color dry = new Color(0.47f, 0.46f, 0.31f);
        Color sand = new Color(0.70f, 0.64f, 0.48f), mud = new Color(0.36f, 0.33f, 0.25f);
        Color rock = new Color(0.46f, 0.44f, 0.41f), snow = new Color(0.92f, 0.93f, 0.95f);
        Color hedge = new Color(0.22f, 0.33f, 0.15f);
        Color[] crops =
        {
            new Color(0.80f, 0.70f, 0.40f), new Color(0.50f, 0.60f, 0.28f),
            new Color(0.48f, 0.38f, 0.27f), new Color(0.68f, 0.70f, 0.38f)
        };

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = -Half + (x + 0.5f) / size * Size;
                float wz = -Half + (y + 0.5f) / size * Size;
                float h = Height(wx, wz);
                float slope = Mathf.Abs(Height(wx + 2f, wz) - h) + Mathf.Abs(Height(wx, wz + 2f) - h);

                // layered noise gives natural-looking colour variation
                float n1 = Mathf.PerlinNoise(wx * 0.015f + 3f, wz * 0.015f + 7f);
                float n2 = Mathf.PerlinNoise(wx * 0.08f + 11f, wz * 0.08f + 5f);
                float n3 = Mathf.PerlinNoise(wx * 0.4f + 1f, wz * 0.4f + 9f);
                Color c = Color.Lerp(grassA, grassB, n1);
                c = Color.Lerp(c, dry, Mathf.Clamp01(n2 - 0.55f) * 1.2f);
                c *= 0.92f + n3 * 0.16f;

                if (IsField(wx, wz))
                {
                    int cx = Mathf.FloorToInt(wx / 45f), cz = Mathf.FloorToInt(wz / 45f);
                    c = crops[Mathf.FloorToInt(Hash(cz, cx) * crops.Length) % crops.Length];
                    c *= 0.94f + n3 * 0.12f;
                    float fx = wx / 45f - cx, fz = wz / 45f - cz;
                    if (fx < 0.05f || fz < 0.05f) c = hedge;
                    else if (Mathf.Repeat(wx * 0.5f, 1f) < 0.3f) c *= 0.93f;
                }

                if (slope > 2.5f) c = Color.Lerp(c, rock * (0.9f + n3 * 0.2f), Smooth((slope - 2.5f) / 2.5f));
                if (h > 48f) c = Color.Lerp(c, snow, Smooth((h - 48f) / 10f));
                if (h < WaterLevel + 1.2f) c = Color.Lerp(sand, mud, Smooth((WaterLevel + 1.2f - h) / 3f));

                c.a = 1f;
                px[y * size + x] = c;
            }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 8;
        tex.Apply(true);
        return tex;
    }
}
