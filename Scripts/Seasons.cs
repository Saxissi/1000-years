using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Four seasons, each lasting a few minutes. They tint the whole picture, change which weather is likely,
/// and winter brings snow.
/// </summary>
public class Seasons : MonoBehaviour
{
    public static readonly string[] Names = { "spring", "summer", "autumn", "winter" };
    public const float SeasonLength = 110f;

    static readonly Color[] Filter =
    {
        new Color(0.97f, 1.00f, 0.96f), new Color(1.00f, 0.98f, 0.92f), new Color(1.00f, 0.84f, 0.68f), new Color(0.80f, 0.89f, 1.00f)
    };
    static readonly float[] Sat = { 0f, 6f, 10f, -18f };

    float timer;
    Color current = Color.white;
    float curSat = 4f;

    void Start() { timer = GameState.season * SeasonLength; if (DevSettings.TryInt("season.txt", out int s)) { GameState.season = Mathf.Clamp(s, 0, 3); timer = GameState.season * SeasonLength; } }

    void Update()
    {
        timer += Time.deltaTime;
        int s = ((int)(timer / SeasonLength)) % 4;
        if (s != GameState.season && !DevSettings.Has("season.txt"))
        {
            GameState.season = s;
            GameState.Toast("A new season has arrived: " + Names[s]);
        }

        var g = Visuals.Grade;
        if (g == null) return;
        current = Color.Lerp(current, Filter[GameState.season], Time.unscaledDeltaTime * 0.8f);
        curSat = Mathf.Lerp(curSat, Sat[GameState.season], Time.unscaledDeltaTime * 0.8f);
        g.colorFilter.Override(current);
        g.saturation.Override(curSat);
    }

    /// <summary>Picks the next weather, depending on the season.</summary>
    public static int PickWeather()
    {
        float r = Random.value;
        switch (GameState.season)
        {
            case 0: return r < 0.40f ? 0 : r < 0.80f ? 1 : r < 0.95f ? 2 : 0;   // spring: showers
            case 1: return r < 0.80f ? 0 : r < 0.92f ? 1 : 2;                    // summer: mostly clear
            case 2: return r < 0.35f ? 0 : r < 0.65f ? 1 : 2;                    // autumn: rain and mist
            default: return r < 0.35f ? 0 : r < 0.80f ? 3 : 2;                   // winter: snow
        }
    }
}
