using UnityEngine;

/// <summary>
/// Extra surface detail made in code: a fine grain for the ground, ripples for the water.
/// </summary>
public static class Realism
{
    /// <summary>Fine grey speckle, neutral at 0.5, that breaks up the flat ground colour close up.</summary>
    public static Texture2D GroundDetail(int size = 256)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        var px = new Color[size * size];
        var rng = new System.Random(11);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // tileable noise: sum of wrapped sines plus speckle
                float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
                float n = Mathf.Sin(u * 3f + Mathf.Sin(v * 2f)) * 0.5f + Mathf.Sin(v * 5f + Mathf.Sin(u * 4f) * 1.3f) * 0.35f + Mathf.Sin((u + v) * 9f) * 0.2f;
                float speck = (float)rng.NextDouble() - 0.5f;
                float g = Mathf.Clamp01(0.5f + n * 0.07f + speck * 0.22f);
                px[y * size + x] = new Color(g, g, g, 1f);
            }
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }

    static float WaveHeight(float u, float v)
    {
        // tileable ripples (u, v in 0..2pi)
        return Mathf.Sin(u * 2f + Mathf.Sin(v * 3f) * 0.8f) * 0.5f
             + Mathf.Sin(v * 5f + Mathf.Sin(u * 2f) * 1.1f) * 0.3f
             + Mathf.Sin((u * 7f - v * 4f)) * 0.14f
             + Mathf.Sin((u * 11f + v * 9f)) * 0.07f;
    }

    /// <summary>A tileable normal map of small waves.</summary>
    public static Texture2D WaterNormal(int size = 256)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        var px = new Color[size * size];
        float step = Mathf.PI * 2f / size;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x * step, v = y * step;
                float dx = WaveHeight(u + step, v) - WaveHeight(u - step, v);
                float dy = WaveHeight(u, v + step) - WaveHeight(u, v - step);
                var n = new Vector3(-dx * 6f, -dy * 6f, 1f).normalized;
                px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        t.SetPixels(px);
        t.Apply(true);
        return t;
    }
}

/// <summary>Slowly drifts the ripples so the river looks like it is flowing.</summary>
public class WaterFlow : MonoBehaviour
{
    Material mat;
    void Start() { var r = GetComponent<Renderer>(); if (r != null) mat = r.sharedMaterial; }
    void Update()
    {
        if (mat == null || !mat.HasProperty("_BumpMap")) return;
        float t = Time.time;
        mat.SetTextureOffset("_BumpMap", new Vector2(t * 0.012f, t * 0.03f));
    }
}
