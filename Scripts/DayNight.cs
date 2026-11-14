using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Day/night cycle (4 real minutes per day) plus street lamps that glow after dark.
/// </summary>
public class DayNight : MonoBehaviour
{
    const float DayLength = 240f;
    public static float Hour = 11f;              // 0..24

    Light sun;
    Material lampGlow, poleMat;
    readonly HashSet<Vector3[]> lit = new HashSet<Vector3[]>();
    readonly List<Transform> lamps = new List<Transform>();
    readonly List<GameObject> furniture = new List<GameObject>();
    readonly List<Vector3[]> lampPath = new List<Vector3[]>(), furniturePath = new List<Vector3[]>();
    Vector3[] placingPath; int hiddenSeen = -1;
    Material ironMat, concreteMat;
    int lampStyle = -1;

    /// <summary>Street lighting of the year shown: 0 none (before 1714), 1 Georgian oil lamps, 2 Victorian gas lamps
    /// (to 1929), 3 concrete swan-necks (1930–1989), 4 modern steel columns. See docs/research/12_STREETS_RIVER.md.</summary>
    public static int LampStyleFor(int year, bool eras)
    {
        if (!eras) return 4;
        if (year < 1714) return 0;
        if (year < 1837) return 1;
        if (year < 1930) return 2;
        if (year < 1990) return 3;
        return 4;
    }
    float lampTimer, giTimer, frozenHour = 12.5f;
    bool frozen;      // freeze.flag (development shortcut), read in Start
    bool lampsOn;

    void Start()
    {
        sun = RenderSettings.sun;
        // hour.txt (e.g. "22") sets the starting time of day; with freeze.flag the clock stays there
        frozen = DevSettings.Has("freeze.flag");
        if (DevSettings.TryFloat("hour.txt", out float hh)) { Hour = hh; frozenHour = hh; }
        poleMat = Mats.Make(new Color(0.18f, 0.19f, 0.2f));
        lampGlow = Mats.Make(new Color(1f, 0.92f, 0.7f));
        lampGlow.EnableKeyword("_EMISSION");
        
    }

    void Update()
    {
        if (frozen) Hour = frozenHour; else Hour = (Hour + Time.deltaTime * 24f / DayLength) % 24f;
        lampTimer += Time.deltaTime;
        if (lampTimer > 1f) { lampTimer = 0f; PlaceLamps(); }
        if (sun == null) sun = RenderSettings.sun;
        if (sun == null) return;

        // sun path: rises 6:00, peak 12:00, sets 18:00
        float elev = Mathf.Sin((Hour - 6f) / 12f * Mathf.PI);          // -1..1 (negative = night)
        float az = Mathf.Lerp(80f, 280f, Mathf.Clamp01((Hour - 6f) / 12f));
        float day = Mathf.Sqrt(Mathf.Clamp01(elev * 2.2f));             // 0 night .. 1 day (square root keeps golden hour bright)
        float golden = Mathf.Clamp01(1f - Mathf.Abs(elev) * 2.5f) * (elev > -0.1f ? 1f : 0f);

        if (elev > 0f)
        {
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(8f, 62f, Mathf.Clamp01(elev * 1.5f)), az, 0f);
            sun.intensity = Mathf.Lerp(0.25f, 1.15f, day) * GameState.weatherDim;
            sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), Color.Lerp(new Color(1f, 0.93f, 0.8f), new Color(1f, 0.55f, 0.3f), golden), day);
        }
        else
        {   // moonlight from the opposite side of the sky
            sun.transform.rotation = Quaternion.Euler(48f, az + 180f, 0f);
            sun.intensity = 0.42f;                         // moonlight: streets and fields stay readable at night
            sun.color = new Color(0.62f, 0.70f, 1f);
        }
        sun.shadows = LightShadows.Soft;

        if (day > 0.3f)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = Mathf.Lerp(0.7f, 1.3f, day) * (0.55f + 0.45f * GameState.weatherDim);     // skylight fills the shade
        }
        else
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            // blend from dusk into night instead of switching, and keep night bright enough to play
            float duskMix = Mathf.Clamp01(day / 0.3f);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.27f, 0.33f, 0.50f), new Color(0.55f, 0.52f, 0.55f), duskMix);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.19f, 0.23f, 0.35f), new Color(0.45f, 0.38f, 0.36f), duskMix);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.10f, 0.12f, 0.17f), new Color(0.20f, 0.18f, 0.16f), duskMix);
        }
        Color dayFog = new Color(0.72f, 0.80f, 0.88f), dusk = new Color(0.85f, 0.6f, 0.45f), night = new Color(0.07f, 0.10f, 0.18f);
        Color fog = Color.Lerp(night, Color.Lerp(dayFog, dusk, golden), day);
        float grey = Mathf.Clamp01((1f - GameState.weatherDim) * 1.6f);
        fog = Color.Lerp(fog, new Color(0.58f, 0.6f, 0.64f) * Mathf.Lerp(0.25f, 1f, day), grey);
        RenderSettings.fogColor = fog;
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0.3f, 1.2f, day));

        giTimer += Time.deltaTime;
        if (giTimer > 2.5f) { giTimer = 0f; DynamicGI.UpdateEnvironment(); }
        bool dark = elev < 0.12f;
        bool glow = (dark || GameState.weatherDim < 0.7f) && !GameState.blackout;
        if (glow != lampsOn)
        {
            lampsOn = glow;
            BuildingFactory.SetNightGlow(glow);
            lampGlow.SetColor("_EmissionColor", glow ? new Color(1f, 0.8f, 0.45f) * 3.5f : Color.black);
        }
    }

    void PlaceLamps()
    {
        int style = LampStyleFor(TimeLapse.ShownYear, Eras.On || TimeLapse.Active);
        if (style != lampStyle)
        {
            // a new age of lighting: the old lamps come down and the new ones go up along every street
            lampStyle = style;
            foreach (var l in lamps) if (l != null) Destroy(l.gameObject);
            foreach (var f in furniture) if (f != null) Destroy(f);
            lamps.Clear(); furniture.Clear(); lit.Clear(); lampPath.Clear(); furniturePath.Clear(); hiddenSeen = -1;
        }
        // the time-lapse: lamps on roads not yet laid in the year shown are hidden
        if (hiddenSeen != RoadTool.HiddenVersion)
        {
            hiddenSeen = RoadTool.HiddenVersion;
            for (int i = 0; i < lamps.Count && i < lampPath.Count; i++) if (lamps[i] != null) lamps[i].gameObject.SetActive(!RoadTool.HiddenPaths.Contains(lampPath[i]));
            for (int i = 0; i < furniture.Count && i < furniturePath.Count; i++) if (furniture[i] != null) furniture[i].SetActive(!RoadTool.HiddenPaths.Contains(furniturePath[i]));
        }
        if (style == 0) return;                                   // medieval streets were dark
        var paths = GameState.roadPaths;
        float spacing = style == 1 ? 60f : 36f;                   // oil lamps were few and far between
        // forget lamps for roads that were removed
        lit.RemoveWhere(p => !paths.Contains(p));
        for (int i = 0; i < paths.Count; i++)
        {
            var p = paths[i];
            if (lit.Contains(p) || p.Length < 3) continue;
            lit.Add(p);
            placingPath = p;
            float acc = 0f; bool left = false;
            for (int k = 1; k < p.Length; k++)
            {
                acc += Vector3.Distance(p[k - 1], p[k]);
                if (acc < spacing) continue;
                acc = 0f;
                Vector3 d = p[k] - p[k - 1]; d.y = 0f; d.Normalize();
                Vector3 right = new Vector3(d.z, 0f, -d.x);
                left = !left;
                Vector3 pos = p[k] + right * (left ? -1f : 1f) * 6.2f;
                pos.y = Terra.RoadHeight(p[k].x, p[k].z) + 0.5f;
                MakeLamp(pos, (left ? right : -right), style);
                if (RoadTool.HiddenPaths.Contains(p) && lamps.Count > 0) lamps[lamps.Count - 1].gameObject.SetActive(false);
                if (k % 3 == 0 && style >= 3) MakeFurniture(pos + d * 7f, (left ? right : -right), k % 2 == 0);
            }
        }
    }

    /// <summary>A bench or a bin on the pavement, facing the road.</summary>
    void MakeFurniture(Vector3 pos, Vector3 towardRoad, bool bench)
    {
        var g = bench ? AssetLib.Spawn("SM_LPC_Street_BenchStreetSlat_01", 1.9f, 1.0f, 0.02f)
                      : AssetLib.Spawn("SM_LPC_Street_StreetBinRound_01", 0.7f, 1.0f, 0.02f);
        if (g == null) return;
        g.transform.SetParent(transform, false);
        furniture.Add(g); furniturePath.Add(placingPath);
        pos.y = Terra.RoadHeight(pos.x, pos.z) + 0.48f;
        g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(towardRoad, Vector3.up));
    }

    GameObject Part(Transform root, PrimitiveType t, Vector3 at, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(root, false);
        g.transform.localPosition = at; g.transform.localScale = size;
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void MakeLamp(Vector3 pos, Vector3 towardRoad, int style)
    {
        var root = new GameObject("Lamp");
        root.transform.SetParent(transform, false);
        root.transform.position = pos;
        if (ironMat == null) { ironMat = Mats.Make(new Color(0.10f, 0.13f, 0.11f)); concreteMat = Mats.Make(new Color(0.62f, 0.61f, 0.58f)); }
        var rt = root.transform;
        Vector3 side = towardRoad * 0.9f;
        if (style == 1)
        {
            // Georgian oil lamp: a plain iron post at the pavement edge with a square glazed lantern
            Part(rt, PrimitiveType.Cylinder, side + new Vector3(0f, 1.4f, 0f), new Vector3(0.12f, 1.4f, 0.12f), ironMat);
            Part(rt, PrimitiveType.Cube, side + new Vector3(0f, 2.95f, 0f), new Vector3(0.36f, 0.42f, 0.36f), lampGlow);
            Part(rt, PrimitiveType.Cube, side + new Vector3(0f, 3.22f, 0f), new Vector3(0.44f, 0.08f, 0.44f), ironMat);
            lamps.Add(rt); lampPath.Add(placingPath); return;
        }
        if (style == 2)
        {
            // Victorian gas lamp: a fluted cast-iron column on a wide base, a ladder bar and a four-sided lantern
            Part(rt, PrimitiveType.Cylinder, side + new Vector3(0f, 0.35f, 0f), new Vector3(0.34f, 0.35f, 0.34f), ironMat);
            Part(rt, PrimitiveType.Cylinder, side + new Vector3(0f, 1.9f, 0f), new Vector3(0.15f, 1.6f, 0.15f), ironMat);
            var bar = Part(rt, PrimitiveType.Cube, side + new Vector3(0f, 3.25f, 0f), new Vector3(0.9f, 0.06f, 0.06f), ironMat);
            bar.transform.localRotation = Quaternion.LookRotation(towardRoad);
            Part(rt, PrimitiveType.Cube, side + new Vector3(0f, 3.75f, 0f), new Vector3(0.42f, 0.55f, 0.42f), lampGlow);
            Part(rt, PrimitiveType.Cube, side + new Vector3(0f, 4.08f, 0f), new Vector3(0.52f, 0.1f, 0.52f), ironMat);
            Part(rt, PrimitiveType.Sphere, side + new Vector3(0f, 4.18f, 0f), new Vector3(0.14f, 0.14f, 0.14f), ironMat);
            lamps.Add(rt); lampPath.Add(placingPath); return;
        }
        if (style == 3)
        {
            // post-war concrete column with a swan-neck bracket and a long lantern
            Part(rt, PrimitiveType.Cube, new Vector3(0f, 3.4f, 0f), new Vector3(0.24f, 6.8f, 0.24f), concreteMat);
            var neck = Part(rt, PrimitiveType.Cube, towardRoad * 0.5f + new Vector3(0f, 7.0f, 0f), new Vector3(0.12f, 0.12f, 1.2f), concreteMat);
            neck.transform.localRotation = Quaternion.LookRotation(towardRoad) * Quaternion.Euler(-20f, 0f, 0f);
            var lh = Part(rt, PrimitiveType.Cube, towardRoad * 1.15f + new Vector3(0f, 7.15f, 0f), new Vector3(0.3f, 0.16f, 0.8f), lampGlow);
            lh.transform.localRotation = Quaternion.LookRotation(towardRoad);
            lamps.Add(rt); lampPath.Add(placingPath); return;
        }
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(pole.GetComponent<Collider>());
        pole.transform.SetParent(root.transform, false);
        pole.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        pole.transform.localScale = new Vector3(0.18f, 3.2f, 0.18f);
        pole.GetComponent<Renderer>().sharedMaterial = poleMat;
        var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(arm.GetComponent<Collider>());
        arm.transform.SetParent(root.transform, false);
        arm.transform.localPosition = towardRoad * 0.6f + new Vector3(0f, 6.3f, 0f);
        arm.transform.localScale = new Vector3(Mathf.Abs(towardRoad.x) * 1.2f + 0.12f, 0.1f, Mathf.Abs(towardRoad.z) * 1.2f + 0.12f);
        arm.GetComponent<Renderer>().sharedMaterial = poleMat;
        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = towardRoad * 1.15f + new Vector3(0f, 6.2f, 0f);
        head.transform.localScale = new Vector3(0.5f, 0.14f, 0.5f);
        head.GetComponent<Renderer>().sharedMaterial = lampGlow;
        lamps.Add(root.transform); lampPath.Add(placingPath);
    }
}
