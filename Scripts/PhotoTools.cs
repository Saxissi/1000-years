using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Photo-mode tools (master prompt §14): historical filters and cinematic camera paths.
///
/// Filters are a second post-processing volume laid over the normal look: an old photograph (sepia, grain and a dark
/// vignette, as an albumen print), black and white (the press camera), a faded colour print (the 1970s snapshot), a
/// watercolour (the topographical painters before photography) and vivid colour. "Of its age" picks the one that
/// matches the year on screen: a watercolour before 1840, an old photograph to 1920, black and white to 1960, a faded
/// print to 1990, and true colour after.
///
/// Camera paths: K adds the current view as a keyframe, L plays the path (smoothly, through every keyframe), Backspace
/// clears it, and T makes a grand tour of the town's landmarks.
/// </summary>
public class PhotoTools : MonoBehaviour
{
    public static PhotoTools Instance;
    public static readonly string[] FilterNames = { "No filter", "Of its age", "Old photograph", "Black and white", "Faded print", "Watercolour", "Vivid" };
    public int filter;

    Volume vol;
    ColorAdjustments colour;
    Vignette vignette;
    FilmGrain grain;
    Bloom bloom;
    ChannelMixer mixer;

    struct Key { public Vector3 focus; public float yaw, pitch, distance; }
    readonly List<Key> keys = new List<Key>();
    public bool playing;
    float t;
    const float SegmentSeconds = 6f;
    public int KeyCount { get { return keys.Count; } }

    void Awake() { Instance = this; }

    void Start()
    {
        var go = new GameObject("PhotoFilter");
        go.transform.SetParent(transform, false);
        vol = go.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 60f; vol.weight = 0f;
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        colour = p.Add<ColorAdjustments>(true);
        vignette = p.Add<Vignette>(true);
        grain = p.Add<FilmGrain>(true);
        bloom = p.Add<Bloom>(true);
        mixer = p.Add<ChannelMixer>(true);
        vol.sharedProfile = p;
        if (DevSettings.TryInt("photofilter.txt", out int f)) filter = Mathf.Clamp(f, 0, FilterNames.Length - 1);
        if (DevSettings.Has("tour.txt")) StartCoroutine(DevTour());
    }

    System.Collections.IEnumerator DevTour()
    {
        yield return new WaitForSecondsRealtime(DevSettings.Has("load.txt") ? 14f : 8f);
        GameState.photoMode = true;
        GrandTour();
    }

    public void NextFilter() { filter = (filter + 1) % FilterNames.Length; }

    /// <summary>The filter actually shown (resolving "of its age").</summary>
    public int Shown
    {
        get
        {
            if (filter != 1) return filter;
            int y = TimeLapse.ShownYear;
            return y < 1840 ? 5 : y < 1920 ? 2 : y < 1960 ? 3 : y < 1990 ? 4 : 0;
        }
    }

    int applied = -2;

    void Apply(int f)
    {
        bool on = GameState.photoMode && f != 0;
        int key = on ? f : -1;
        if (key == applied) return;
        applied = key;
        vol.weight = on ? 1f : 0f;
        if (!on) return;
        // defaults for every filter, then each one's own settings
        colour.saturation.Override(0f); colour.contrast.Override(0f); colour.postExposure.Override(0f); colour.colorFilter.Override(Color.white);
        vignette.intensity.Override(0.16f); vignette.smoothness.Override(0.5f); vignette.color.Override(Color.black);
        grain.intensity.Override(0f); grain.type.Override(FilmGrainLookup.Medium1);
        bloom.intensity.Override(0.3f);
        mixer.active = f == 2;
        switch (f)
        {
            case 2:   // old photograph: brown-toned, grainy, darkened edges
                // sepia through a channel mixer (colour filters come before desaturation, so they would be lost)
                mixer.redOutRedIn.Override(39.3f); mixer.redOutGreenIn.Override(76.9f); mixer.redOutBlueIn.Override(18.9f);
                mixer.greenOutRedIn.Override(34.9f); mixer.greenOutGreenIn.Override(68.6f); mixer.greenOutBlueIn.Override(16.8f);
                mixer.blueOutRedIn.Override(27.2f); mixer.blueOutGreenIn.Override(53.4f); mixer.blueOutBlueIn.Override(13.1f);
                colour.contrast.Override(6f); colour.postExposure.Override(0.3f);
                vignette.intensity.Override(0.38f); grain.intensity.Override(0.6f); grain.type.Override(FilmGrainLookup.Thin2);
                break;
            case 3:   // black and white
                colour.saturation.Override(-100f); colour.contrast.Override(24f); colour.postExposure.Override(0.35f); grain.intensity.Override(0.35f); vignette.intensity.Override(0.3f);
                break;
            case 4:   // faded colour print: warm, washed out, lifted blacks
                colour.saturation.Override(-28f); colour.contrast.Override(-18f); colour.postExposure.Override(0.2f); colour.colorFilter.Override(new Color(1f, 0.93f, 0.82f));
                grain.intensity.Override(0.25f); vignette.intensity.Override(0.22f);
                break;
            case 5:   // watercolour: soft, light and pale, a paper-coloured edge
                colour.saturation.Override(-32f); colour.contrast.Override(-38f); colour.postExposure.Override(0.5f); colour.colorFilter.Override(new Color(1f, 0.97f, 0.88f));
                vignette.intensity.Override(0.5f); vignette.color.Override(new Color(0.96f, 0.92f, 0.82f)); bloom.intensity.Override(0.8f);
                break;
            case 6:   // vivid
                colour.saturation.Override(30f); colour.contrast.Override(15f);
                break;
        }
    }

    // ---------------------------------------------------------------------------------------------- camera paths

    RtsCamera Cam { get { return Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null; } }

    public void AddKey()
    {
        var c = Cam; if (c == null) return;
        keys.Add(new Key { focus = c.focus, yaw = c.yaw, pitch = c.pitch, distance = c.distance });
    }

    public void Clear() { keys.Clear(); playing = false; }

    public void Play()
    {
        if (playing) { playing = false; return; }
        if (keys.Count < 2) return;
        // unwrap the yaw so the camera turns the short way between keyframes
        for (int i = 1; i < keys.Count; i++)
        {
            var k = keys[i];
            while (k.yaw - keys[i - 1].yaw > 180f) k.yaw -= 360f;
            while (k.yaw - keys[i - 1].yaw < -180f) k.yaw += 360f;
            keys[i] = k;
        }
        t = 0f; playing = true;
    }

    /// <summary>A grand tour: over the town's landmarks and public buildings, at varied heights and angles.</summary>
    public void GrandTour()
    {
        keys.Clear();
        var c = Cam;
        var stops = new List<Vector3>();
        foreach (var s in GameState.services)
            if (ServiceSystem.IsLandmark(s.kind) || s.kind == Tool.Mill || s.kind == Tool.Wharf || s.kind == Tool.TownHall) stops.Add(s.pos);
        if (stops.Count < 2) foreach (var s in GameState.services) { stops.Add(s.pos); if (stops.Count >= 5) break; }
        if (stops.Count < 2 && c != null) { stops.Add(c.focus + new Vector3(-60f, 0f, 0f)); stops.Add(c.focus + new Vector3(60f, 0f, 40f)); }
        // a sensible order: each next stop is the nearest one left
        var order = new List<Vector3> { stops[0] }; stops.RemoveAt(0);
        while (stops.Count > 0 && order.Count < 7)
        {
            int best = 0;
            for (int i = 1; i < stops.Count; i++) if ((stops[i] - order[order.Count - 1]).sqrMagnitude < (stops[best] - order[order.Count - 1]).sqrMagnitude) best = i;
            order.Add(stops[best]); stops.RemoveAt(best);
        }
        float yaw = c != null ? c.yaw : 30f;
        // start high over the whole town, visit each stop, and end high again
        Vector3 mid = Vector3.zero; foreach (var o in order) mid += o; mid /= order.Count;
        keys.Add(new Key { focus = mid, yaw = yaw, pitch = 48f, distance = 320f });
        for (int i = 0; i < order.Count; i++)
        {
            yaw += 50f + 20f * (i % 2);
            keys.Add(new Key { focus = order[i], yaw = yaw, pitch = i % 2 == 0 ? 34f : 44f, distance = i % 2 == 0 ? 80f : 120f });
        }
        keys.Add(new Key { focus = mid, yaw = yaw + 60f, pitch = 40f, distance = 300f });
        playing = false;
        Play();
    }

    static float CR(float p0, float p1, float p2, float p3, float u)
    {
        return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (-p0 + 3f * p1 - 3f * p2 + p3) * u * u * u);
    }
    static Vector3 CR(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) { return new Vector3(CR(a.x, b.x, c.x, d.x, u), CR(a.y, b.y, c.y, d.y, u), CR(a.z, b.z, c.z, d.z, u)); }

    void Update()
    {
        Apply(Shown);
        if (!playing) return;
        var c = Cam;
        if (c == null || keys.Count < 2) { playing = false; return; }
        t += Time.unscaledDeltaTime / SegmentSeconds;
        int n = keys.Count - 1;
        if (t >= n) { t = n; playing = false; }
        int i = Mathf.Min(Mathf.FloorToInt(t), n - 1);
        float u = Mathf.SmoothStep(0f, 1f, t - i);
        var k0 = keys[Mathf.Max(0, i - 1)]; var k1 = keys[i]; var k2 = keys[i + 1]; var k3 = keys[Mathf.Min(n, i + 2)];
        c.focus = CR(k0.focus, k1.focus, k2.focus, k3.focus, u);
        c.yaw = CR(k0.yaw, k1.yaw, k2.yaw, k3.yaw, u);
        c.pitch = Mathf.Clamp(CR(k0.pitch, k1.pitch, k2.pitch, k3.pitch, u), 10f, 85f);
        c.distance = Mathf.Max(20f, CR(k0.distance, k1.distance, k2.distance, k3.distance, u));
    }
}
