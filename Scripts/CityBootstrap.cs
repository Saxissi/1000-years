using System.Collections.Generic;
using UnityEngine;

/// <summary>Shared material helper (works with the Universal Render Pipeline).</summary>
public static class Mats
{
    public static Material Make(Color color)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        return m;
    }

    public static Material MakeTex(Texture2D tex, float smoothness)
    {
        var m = Make(Color.white);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }
}

/// <summary>Road surface meshes that follow the terrain.</summary>
public static class RoadMesh
{
    public static Mesh Ribbon(List<Vector3> pts, float width, float y)
    {
        return Strip(pts, 0f, width, y);
    }

    /// <summary>
    /// A strip running along the curve, shifted sideways by <paramref name="offset"/>.
    /// UV: u goes 0..1 across the strip, v counts strip-widths along it (square texture tiles).
    /// </summary>
    public static Mesh Strip(List<Vector3> pts, float offset, float width, float y)
    {
        int n = pts.Count;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        var tris = new List<int>();
        float half = width * 0.5f, along = 0f;

        for (int i = 0; i < n; i++)
        {
            if (i > 0) along += Vector3.Distance(new Vector3(pts[i].x, 0f, pts[i].z), new Vector3(pts[i - 1].x, 0f, pts[i - 1].z));
            Vector3 prev = pts[Mathf.Max(i - 1, 0)];
            Vector3 next = pts[Mathf.Min(i + 1, n - 1)];
            Vector3 t = (next - prev); t.y = 0f; t.Normalize();
            Vector3 right = new Vector3(t.z, 0f, -t.x);
            Vector3 c = new Vector3(pts[i].x, 0f, pts[i].z) + right * offset;
            float h = Terra.RoadHeight(pts[i].x, pts[i].z) + y;
            verts[i * 2] = c - right * half + Vector3.up * h;
            verts[i * 2 + 1] = c + right * half + Vector3.up * h;
            uvs[i * 2] = new Vector2(0f, along / width);
            uvs[i * 2 + 1] = new Vector2(1f, along / width);
        }
        for (int i = 0; i < n - 1; i++)
        {
            int a = i * 2, b = i * 2 + 1, c = (i + 1) * 2, d = (i + 1) * 2 + 1;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        var mesh = new Mesh();
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Round patch of asphalt for junctions and road ends.</summary>
    public static Mesh Disc(Vector3 centre, float radius, float y)
    {
        const int seg = 24;
        var verts = new Vector3[seg + 1];
        var uvs = new Vector2[seg + 1];
        var tris = new int[seg * 3];
        float h = Terra.RoadHeight(centre.x, centre.z) + y;
        verts[0] = new Vector3(centre.x, h, centre.z);
        uvs[0] = new Vector2(0.25f, 0.25f);
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            verts[i + 1] = new Vector3(centre.x + Mathf.Cos(a) * radius, h, centre.z + Mathf.Sin(a) * radius);
            uvs[i + 1] = new Vector2(0.25f + Mathf.Cos(a) * 0.2f, 0.25f + Mathf.Sin(a) * 0.2f);
        }
        for (int i = 0; i < seg; i++)
        {
            tris[i * 3] = 0;
            tris[i * 3 + 1] = (i + 1) % seg + 1;
            tris[i * 3 + 2] = i + 1;
        }
        var mesh = new Mesh();
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

/// <summary>
/// Sets the whole prototype up automatically when you press Play,
/// so no scene editing is needed: ground, light, camera and road tool.
/// </summary>
public static class CityBootstrap
{
    static int initFrame = -1;
    static bool firstDone, hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        if (hooked) return;
        hooked = true;
        // starting a new map reloads the scene; rebuild everything when that happens
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { if (firstDone && Time.frameCount != initFrame) Init(); };
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (Time.frameCount == initFrame) return;
        initFrame = Time.frameCount;
        Terra.Seed = GameState.seed;
        Junctions.Nodes.Clear();

        // landscape: hills, mountains, river, lakes, farmland
        Terra.Build();

        // sun
        var sun = Object.FindFirstObjectByType<Light>();
        if (sun == null || sun.type != LightType.Directional)
        {
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.3f;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);

        // distance haze
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
        RenderSettings.fogStartDistance = 220f;
        RenderSettings.fogEndDistance = 1500f;   // a little haze gives distance and scale

        // camera
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        cam.farClipPlane = 3000f;
        if (cam.GetComponent<RtsCamera>() == null) cam.gameObject.AddComponent<RtsCamera>();

        // sky, shadows, colour grading, bloom, anti-aliasing
        Visuals.Setup(cam, sun);

        // game systems
        GameState.Reset();
        var city = new GameObject("City");
        city.AddComponent<TreeSystem>();
        city.AddComponent<RoadTool>();
        city.AddComponent<ZoneSystem>();
        city.AddComponent<GameUI>();
        city.AddComponent<ServiceSystem>();
        city.AddComponent<Traffic>();
        city.AddComponent<Junctions>();
        city.AddComponent<SaveSystem>();
        city.AddComponent<Citizens>();
        city.AddComponent<CityEvents>();
        city.AddComponent<WeatherSystem>();
        city.AddComponent<Ambience>();
        city.AddComponent<Music>();
        city.AddComponent<DayNight>();
        city.AddComponent<MiniatureLook>();
        // free-hand tools and views (ideas from the best-loved city-builder mods)
        city.AddComponent<WalkCamera>();
        city.AddComponent<InfoViews>();
        city.AddComponent<PlantTool>();
        city.AddComponent<MoveTool>();
        city.AddComponent<Seasons>();
        city.AddComponent<FloodSystem>();
        city.AddComponent<Challenge>();
        city.AddComponent<PhotoMode>();
        city.AddComponent<PhotoTools>();
        city.AddComponent<StoryTeller>();
        city.AddComponent<Chronicle>();
        city.AddComponent<Utilities>();
        city.AddComponent<Trips>();
        city.AddComponent<Floods>();
        city.AddComponent<Festivals>();
        city.AddComponent<Eras>();
        city.AddComponent<Land>();
        city.AddComponent<History>();
        city.AddComponent<Charters>();
        city.AddComponent<Decisions>();
        city.AddComponent<TimeLapse>();
        city.AddComponent<Roadside>();
        city.AddComponent<RiverHealth>();
        city.AddComponent<Future>();
        if (DevSettings.Has("perf.txt")) city.AddComponent<PerfLog>();
        if (DevSettings.Has("showroom.txt")) city.AddComponent<DevShowroom>();
        firstDone = true;
    }
}
