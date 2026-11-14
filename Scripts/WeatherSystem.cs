using UnityEngine;

/// <summary>
/// Weather: clear, rain, fog and snow. It changes every few minutes, dims the sun, thickens the fog
/// and drops particles around the camera. For testing, put "rain", "snow" or "fog" in test.txt.
/// </summary>
public class WeatherSystem : MonoBehaviour
{
    public static readonly string[] Names = { "clear", "rain", "fog", "snow" };

    ParticleSystem rain, snow;
    Transform cam;
    float change = 150f;
    float baseFogStart = 350f, baseFogEnd = 1600f;

    static readonly float[] Dim = { 1f, 0.45f, 0.65f, 0.8f };
    static readonly float[] FogScale = { 1f, 0.55f, 0.10f, 0.4f };

    void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : null;
        baseFogStart = RenderSettings.fogStartDistance;
        baseFogEnd = RenderSettings.fogEndDistance;
        rain = MakeRain();
        snow = MakeSnow();

        if (DevSettings.TestHas("rain")) { GameState.weather = 1; change = 9999f; }
        else if (DevSettings.TestHas("snow")) { GameState.weather = 3; change = 9999f; }
        else if (DevSettings.TestHas("fog")) { GameState.weather = 2; change = 9999f; }
    }

    ParticleSystem MakeRain()
    {
        var go = new GameObject("Rain");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = 1.2f; main.startSpeed = 0f;
        main.startSize = 0.1f; main.startColor = new Color(0.82f, 0.88f, 1f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 12000;
        main.gravityModifier = 3.2f;
        var em = ps.emission; em.rateOverTime = 0f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(150f, 1f, 150f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 4f; r.velocityScale = 0.05f;
        r.sharedMaterial = Fx.SoftMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    ParticleSystem MakeSnow()
    {
        var go = new GameObject("Snow");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = 8f; main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); main.startColor = new Color(1f, 1f, 1f, 0.9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 8000;
        main.gravityModifier = 0.12f;
        var em = ps.emission; em.rateOverTime = 0f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(170f, 1f, 170f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.3f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Fx.SoftMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return snow = ps;
    }

    void Update()
    {
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        change -= Time.deltaTime;
        if (change <= 0f)
        {
            change = Random.Range(120f, 260f);
            int next = Seasons.PickWeather();
            if (next != GameState.weather)
            {
                GameState.weather = next;
                GameState.Toast(next == 0 ? "The weather is clearing up" : "Weather: " + Names[next]);
            }
        }

        int w = GameState.weather;
        GameState.weatherDim = Mathf.Lerp(GameState.weatherDim, Dim[w], Time.deltaTime * 0.6f);
        float fs = Mathf.Lerp(RenderSettings.fogStartDistance / baseFogStart, FogScale[w], Time.deltaTime * 0.5f);
        RenderSettings.fogStartDistance = baseFogStart * fs;
        RenderSettings.fogEndDistance = baseFogEnd * fs;

        if (cam != null)
        {
            Vector3 f = cam.position;
            var rc = cam.GetComponent<RtsCamera>();
            if (rc != null) f = rc.focus;
            rain.transform.position = new Vector3(f.x, f.y + 22f, f.z);
            snow.transform.position = new Vector3(f.x, f.y + 32f, f.z);
        }
        SetRate(rain, w == 1 ? 6500f : 0f);
        SetRate(snow, w == 3 ? 900f : 0f);
    }

    static void SetRate(ParticleSystem ps, float rate)
    {
        var em = ps.emission;
        em.rateOverTime = rate;
    }
}
