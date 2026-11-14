using UnityEngine;

/// <summary>
/// Ambient sound made in code: wind, traffic hum, birdsong by day and crickets at night.
/// </summary>
public class Ambience : MonoBehaviour
{
    AudioSource wind, traffic, crickets, birds, rain;
    AudioClip chirp;
    float nextChirp = 3f;
    float day = 1f;

    static AudioClip Noise(string name, float seconds, float smooth, float gain)
    {
        int rate = 22050, n = (int)(seconds * rate);
        var data = new float[n];
        var rng = new System.Random(name.GetHashCode());
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            float w = (float)(rng.NextDouble() * 2 - 1);
            y += (w - y) * smooth;
            data[i] = y * gain;
        }
        // cross-fade the ends so the loop has no click
        int f = rate / 10;
        for (int i = 0; i < f; i++)
        {
            float t = i / (float)f;
            data[i] = Mathf.Lerp(data[n - f + i], data[i], t);
        }
        var c = AudioClip.Create(name, n, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    static AudioClip Crickets()
    {
        int rate = 22050, n = rate * 2;
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float pulse = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI * 2f * 9f) * 3f) * Mathf.Clamp01(Mathf.Sin(t * Mathf.PI * 2f * 0.5f) * 4f + 1f);
            data[i] = Mathf.Sin(t * Mathf.PI * 2f * 4300f) * pulse * 0.25f;
        }
        var c = AudioClip.Create("crickets", n, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    static AudioClip Chirp()
    {
        int rate = 22050, n = (int)(rate * 0.45f);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float freq = Mathf.Lerp(2400f, 3900f, Mathf.Abs(Mathf.Sin(t * 9f)));
            phase += freq / rate * Mathf.PI * 2f;
            float env = Mathf.Sin(t * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 40f));
            data[i] = Mathf.Sin(phase) * env * 0.35f;
        }
        var c = AudioClip.Create("chirp", n, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }

    AudioSource Loop(AudioClip clip, float volume)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip; s.loop = true; s.volume = volume; s.spatialBlend = 0f; s.playOnAwake = false;
        s.Play();
        return s;
    }

    void Start()
    {
        wind = Loop(Noise("wind", 4f, 0.02f, 2.2f), 0.15f);
        traffic = Loop(Noise("traffic", 3f, 0.008f, 3.2f), 0f);
        crickets = Loop(Crickets(), 0f);
        rain = Loop(Noise("rain", 2f, 0.45f, 0.9f), 0f);
        birds = gameObject.AddComponent<AudioSource>();
        birds.spatialBlend = 0f;
        chirp = Chirp();
    }

    void Update()
    {
        float elev = Mathf.Sin((DayNight.Hour - 6f) / 12f * Mathf.PI);
        day = Mathf.Lerp(day, Mathf.Clamp01(elev * 2.5f + 0.2f), Time.unscaledDeltaTime * 0.5f);
        float paused = Time.timeScale > 0f ? 1f : 0f;

        float cars = Mathf.Clamp01(GameState.roadMeters / 600f + (GameState.roadPaths.Count > 4 ? 0.3f : 0f));
        wind.volume = (GameState.weather == 1 || GameState.weather == 3 ? 0.2f : 0.12f) * paused;
        rain.volume = Mathf.Lerp(rain.volume, GameState.weather == 1 ? 0.35f * paused : 0f, Time.unscaledDeltaTime * 1.5f);
        traffic.volume = Mathf.Lerp(traffic.volume, cars * 0.22f * Mathf.Lerp(0.5f, 1f, day) * paused, Time.unscaledDeltaTime * 2f);
        crickets.volume = Mathf.Lerp(crickets.volume, (1f - day) * 0.12f * paused, Time.unscaledDeltaTime * 2f);

        nextChirp -= Time.deltaTime;
        if (nextChirp <= 0f)
        {
            nextChirp = Random.Range(5f, 14f);
            if (day > 0.6f)
            {
                birds.pitch = Random.Range(0.8f, 1.4f);
                birds.PlayOneShot(chirp, 0.35f);
            }
        }
    }
}
