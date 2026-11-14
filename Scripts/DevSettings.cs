using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Development shortcuts: small text files next to the game (demo.flag, hour.txt, cam.txt ...) that set up
/// screenshots and tests. They only work in the Unity Editor and in Development Builds, so a stray file
/// beside the exe of an ordinary player build can never change gameplay.
/// </summary>
public static class DevSettings
{
    static bool? enabled;

    // Unity forbids asking isDebugBuild from a constructor or field initializer, so the answer is cached
    // before the scene loads and every later call just reads it.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() { enabled = Application.isEditor || Debug.isDebugBuild; }

    /// <summary>True in the Editor and in Development Builds (Build Settings > Development Build).</summary>
    public static bool Enabled
    {
        get
        {
            if (enabled == null) Init();
            return enabled.Value;
        }
    }

    /// <summary>Is the named file present (and shortcuts enabled)?</summary>
    public static bool Has(string file) { return Enabled && File.Exists(file); }

    /// <summary>Text inside the file, trimmed, or null.</summary>
    public static string Text(string file)
    {
        if (!Has(file)) return null;
        try { return File.ReadAllText(file).Trim(); } catch { return null; }
    }

    public static bool TryFloat(string file, out float v)
    {
        v = 0f; string t = Text(file);
        return t != null && float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
    }

    public static bool TryInt(string file, out int v)
    {
        v = 0; string t = Text(file);
        return t != null && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
    }

    /// <summary>Does test.txt contain this word? (fire, flood, farm, rain ...)</summary>
    public static bool TestHas(string word)
    {
        string t = Text("test.txt");
        return t != null && t.ToLowerInvariant().Contains(word);
    }
}

/// <summary>Development only (perf.txt): logs the average frame rate and frame time every 5 seconds.</summary>
public class PerfLog : MonoBehaviour
{
    float t; int frames; float worst;
    void Update()
    {
        t += Time.unscaledDeltaTime; frames++;
        worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        if (t < 5f) return;
        if (Time.frameCount % 2 == 0 && DevSettings.Has("perf_nopost.txt") && Camera.main != null)
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main).renderPostProcessing = false;
        Debug.Log("[perf] " + (frames / t).ToString("F1") + " fps, worst frame " + (worst * 1000f).ToString("F0") + " ms, residents " + GameState.population + ", trips " + Trips.deliveries + " deliveries " + Trips.commuters + " cars, crossing closed " + Floods.Closed + ", flood rise " + FloodSystem.Rise.ToString("F2"));
        t = 0f; frames = 0; worst = 0f;
    }
}
