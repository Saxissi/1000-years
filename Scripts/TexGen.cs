using UnityEngine;

/// <summary>
/// Generates the game's textures in code (asphalt, pavement, facades, roofs).
/// These are original placeholders; they can be swapped for asset-pack textures later.
/// </summary>
public static class TexGen
{
    delegate Color PixelFn(float u, float v, int x, int y);

    static Texture2D Make(int w, int h, PixelFn f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = f((x + 0.5f) / w, (y + 0.5f) / h, x, y);
                c.a = 1f;
                px[y * w + x] = c;
            }
        t.SetPixels(px);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 8;
        t.Apply(true);
        return t;
    }

    static float Noise(float x, float y, float s) { return Mathf.PerlinNoise(x * s + 0.37f, y * s + 0.71f); }

    static float Rand(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h & 0xffff) / 65535f;
        }
    }

    static bool In(float v, float a, float b) { return v >= a && v <= b; }

    // -------- roads --------

    /// <summary>Asphalt, 8 m across x 8 m along. With markings: edge lines and dashed centre.</summary>
    public static Texture2D Asphalt(bool markings)
    {
        // photo-scanned asphalt (CC0, ambientCG) when it's there, painted lines on top
        var photo = Resources.Load<Texture2D>("PBR/R_Asphalt");
        if (photo != null && !photo.isReadable) photo = null;
        int size = photo != null ? 512 : 256;
        return Make(size, size, (u, v, x, y) =>
        {
            Color c;
            if (photo != null)
            {
                Color p = photo.GetPixelBilinear(u * 3f, v * 3f);
                float wear = 0.92f + Noise(x + 300, y, 0.006f) * 0.16f;          // darker and lighter patches
                c = new Color(p.r, p.g, p.b) * 0.48f * wear;
            }
            else
            {
                float g = 0.16f + Noise(x, y, 0.05f) * 0.05f + Rand(x, y) * 0.05f;
                g *= 0.9f + Noise(x + 300, y, 0.012f) * 0.2f;           // patches / wear
                c = new Color(g, g, g * 1.03f);
            }
            if (markings)
            {
                float wear = 0.75f + Noise(x, y, 0.2f) * 0.25f;
                Color paint = new Color(0.86f, 0.86f, 0.84f) * wear;
                if (In(u, 0.065f, 0.085f) || In(u, 0.915f, 0.935f)) c = paint;
                if (In(u, 0.492f, 0.508f) && v < 0.5f) c = paint;
            }
            return c;
        });
    }

    /// <summary>Concrete pavement slabs, 2.2 m tile.</summary>
    public static Texture2D Sidewalk()
    {
        var photo = Resources.Load<Texture2D>("PBR/R_Paving");
        if (photo != null && photo.isReadable)
            return Make(256, 256, (u, v, x, y) =>
            {
                Color p = photo.GetPixelBilinear(u, v);
                float grey = (p.r + p.g + p.b) / 3f;
                return Color.Lerp(new Color(grey, grey, grey), p, 0.5f) * 0.95f;     // greyer, like city paving
            });
        return Make(128, 128, (u, v, x, y) =>
        {
            float g = 0.60f + Noise(x, y, 0.08f) * 0.06f + Rand(x, y) * 0.04f;
            if (x % 64 < 2 || y % 64 < 2) g *= 0.75f;
            return new Color(g, g * 0.99f, g * 0.96f);
        });
    }

    // -------- facades (one tile = one 3 m bay x one 3 m floor) --------

    static Color Glass(float v, int x, int y)
    {
        float r = 0.14f + v * 0.18f + Rand(x / 4, y / 4) * 0.03f;   // sky reflection gradient
        return new Color(r * 0.85f, r * 0.95f, r * 1.15f);
    }

    /// <summary>0 house, 1 apartment, 2 office glass, 3 shop front, 4 industrial siding.</summary>
    public static Texture2D Facade(int style)
    {
        return Make(128, 128, (u, v, x, y) =>
        {
            float n = Noise(x, y, 0.15f) * 0.05f + Rand(x, y) * 0.03f;
            switch (style)
            {
                case 0: // plastered house with framed window
                {
                    Color wall = new Color(0.90f, 0.88f, 0.84f) * (0.95f + n);
                    if (In(u, 0.28f, 0.72f) && In(v, 0.30f, 0.82f))
                    {
                        if (In(u, 0.30f, 0.70f) && In(v, 0.32f, 0.80f))
                            return In(u, 0.495f, 0.505f) ? new Color(0.95f, 0.95f, 0.95f) : Glass(v, x, y);
                        return new Color(0.96f, 0.96f, 0.95f);
                    }
                    if (In(u, 0.26f, 0.74f) && In(v, 0.26f, 0.30f)) return new Color(0.7f, 0.7f, 0.68f);
                    return wall;
                }
                case 1: // apartment: wide windows, floor slab line
                {
                    Color wall = new Color(0.82f, 0.80f, 0.76f) * (0.95f + n);
                    if (v < 0.07f) return new Color(0.62f, 0.62f, 0.60f);
                    if (In(u, 0.12f, 0.88f) && In(v, 0.32f, 0.84f))
                        return (In(u, 0.12f, 0.14f) || In(u, 0.86f, 0.88f) || In(u, 0.49f, 0.51f) || In(v, 0.32f, 0.34f) || In(v, 0.82f, 0.84f))
                            ? new Color(0.35f, 0.35f, 0.36f) : Glass(v, x, y);
                    return wall;
                }
                case 2: // office curtain wall
                {
                    if (v < 0.16f) return new Color(0.28f, 0.30f, 0.33f) * (0.95f + n);
                    if (x % 64 < 3) return new Color(0.62f, 0.64f, 0.66f);
                    return Glass(v * 0.8f + 0.2f, x, y) * 1.1f;
                }
                case 3: // shop front
                {
                    Color wall = new Color(0.86f, 0.82f, 0.76f) * (0.95f + n);
                    if (In(u, 0.06f, 0.94f) && In(v, 0.04f, 0.78f))
                        return (In(u, 0.06f, 0.09f) || In(u, 0.91f, 0.94f) || In(v, 0.04f, 0.07f) || In(v, 0.75f, 0.78f))
                            ? new Color(0.18f, 0.18f, 0.19f) : Glass(v, x, y) * 1.2f;
                    if (In(v, 0.80f, 0.92f)) return new Color(0.30f, 0.32f, 0.36f);  // sign band
                    return wall;
                }
                default: // corrugated metal siding with a window band
                {
                    float rib = 0.82f + 0.1f * Mathf.Sin(x * Mathf.PI * 2f / 8f);
                    Color c = new Color(0.78f, 0.79f, 0.80f) * rib * (0.96f + n);
                    if (In(v, 0.70f, 0.82f) && In(u, 0.1f, 0.9f)) return Glass(v, x, y);
                    return c;
                }
            }
        });
    }

    // -------- roofs (3 m tile) --------

    public static Texture2D RoofTiles()
    {
        return Make(128, 128, (u, v, x, y) =>
        {
            int row = y / 16;
            float g = 0.80f + Noise(x, y, 0.2f) * 0.08f + Rand(x / 4, y / 4) * 0.06f;
            if (y % 16 < 2) g *= 0.6f;                                      // tile edge shadow
            if ((x + (row % 2) * 8) % 16 < 1) g *= 0.75f;                  // staggered joints
            return new Color(g, g, g);
        });
    }

    public static Texture2D Gravel()
    {
        return Make(128, 128, (u, v, x, y) =>
        {
            float g = 0.50f + Rand(x, y) * 0.12f + Noise(x, y, 0.1f) * 0.06f;
            return new Color(g, g, g * 0.98f);
        });
    }

    public static Texture2D MetalRoof()
    {
        return Make(128, 128, (u, v, x, y) =>
        {
            float g = 0.62f + 0.08f * Mathf.Sin(x * Mathf.PI * 2f / 10f) + Noise(x, y, 0.05f) * 0.06f;
            return new Color(g * 0.95f, g, g * 1.02f);
        });
    }

    public static Texture2D Concrete()
    {
        return Make(128, 128, (u, v, x, y) =>
        {
            float g = 0.58f + Noise(x, y, 0.06f) * 0.08f + Rand(x, y) * 0.04f;
            return new Color(g, g * 0.98f, g * 0.95f);
        });
    }
}
