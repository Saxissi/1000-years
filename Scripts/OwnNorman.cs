using UnityEngine;

/// <summary>
/// The Norman motte and bailey, and the farm buildings of the Norman and medieval manor (docs/research/03_EARLY_FAMILIES.md).
///
/// F: the first Norman castles (1066–1100) were mostly earth and timber: a steep earth mound (the motte) with a timber
/// tower inside a palisade, beside a ditched enclosure (the bailey) defended by a bank and timber palisade, holding the
/// hall, stables and stores. Many were later rebuilt in stone; many were not. Medieval farms kept their grain in
/// timber barns and small granaries raised on stones against rats, and folded pigs and sheep in wattle hurdle pens.
/// G: a castle built in the Norman era is an earth-and-timber motte and bailey; from the medieval era on, the stone
/// keep. Open-field farm plots now and then carry a barn, a granary or a hurdle pen.
/// </summary>
public static partial class BuildingFactory
{
    static GameObject MotteAndBailey()
    {
        EarlyInit();
        var b = new Builder();
        const float below = -1.5f;
        // the motte: a steep earth mound with a flat top, ringed by its ditch
        Vector3 mc = new Vector3(-6f, 0f, -4f);
        for (int i = 0; i < 5; i++) b.Cyl(mc, 9.5f - i * 1.6f, below + i * 1.7f, i * 1.7f + 1.7f, 20, 7, i == 4 ? 7 : -1);
        float top = 8.5f;
        // the timber tower inside its palisade on the mound top
        b.Box(mc + new Vector3(-2.2f, top - 0.3f, -2.2f), mc + new Vector3(2.2f, top + 7f, 2.2f), 4, -1);
        Cone(b, mc, 3.2f, top + 7f, 2.6f, 4, 1, Mathf.PI / 4f);
        for (int k = 0; k < 18; k++)
        {
            float a = k / 18f * Mathf.PI * 2f;
            Vector3 p = mc + new Vector3(Mathf.Cos(a) * 3.9f, 0f, Mathf.Sin(a) * 3.9f);
            b.Box(p + new Vector3(-0.32f, top - 0.4f, -0.32f), p + new Vector3(0.32f, top + 2.2f + (k % 2) * 0.25f, 0.32f), 4, 4);
        }
        // the bailey: a bank and a palisade of sharpened stakes, a timber gate tower facing the road, and the hall inside
        Vector3 bc = new Vector3(4f, 0f, 3f);
        for (int i = 0; i < 22; i++)
        {
            float a0 = i / 22f * Mathf.PI * 2f, a1 = (i + 1) / 22f * Mathf.PI * 2f;
            if (i == 5) continue;                                                     // the gate gap at the front
            Vector3 p0 = bc + new Vector3(Mathf.Cos(a0) * 11f, 0f, Mathf.Sin(a0) * 8.5f), p1 = bc + new Vector3(Mathf.Cos(a1) * 11f, 0f, Mathf.Sin(a1) * 8.5f);
            Vector3 d = (p1 - p0).normalized, side = new Vector3(d.z, 0f, -d.x);
            // the bank
            b.Quad(p0 - side * 1.4f + Vector3.up * below, p1 - side * 1.4f + Vector3.up * below, p1 - side * 0.3f + Vector3.up * 1.2f, p0 - side * 0.3f + Vector3.up * 1.2f, -side + Vector3.up, 7);
            b.Quad(p1 + side * 1.4f + Vector3.up * below, p0 + side * 1.4f + Vector3.up * below, p0 + side * 0.3f + Vector3.up * 1.2f, p1 + side * 0.3f + Vector3.up * 1.2f, side + Vector3.up, 7);
            b.Quad(p0 - side * 0.3f + Vector3.up * 1.2f, p1 - side * 0.3f + Vector3.up * 1.2f, p1 + side * 0.3f + Vector3.up * 1.2f, p0 + side * 0.3f + Vector3.up * 1.2f, Vector3.up, 7);
            // the palisade on top
            b.Quad(p0 - side * 0.2f + Vector3.up * 1.1f, p1 - side * 0.2f + Vector3.up * 1.1f, p1 - side * 0.2f + Vector3.up * 3.6f, p0 - side * 0.2f + Vector3.up * 3.6f, -side, 4);
            b.Quad(p1 + side * 0.2f + Vector3.up * 1.1f, p0 + side * 0.2f + Vector3.up * 1.1f, p0 + side * 0.2f + Vector3.up * 3.6f, p1 + side * 0.2f + Vector3.up * 3.6f, side, 4);
        }
        Vector3 g = bc + new Vector3(Mathf.Cos(5.5f / 22f * Mathf.PI * 2f) * 11f, 0f, Mathf.Sin(5.5f / 22f * Mathf.PI * 2f) * 8.5f);
        b.Box(g + new Vector3(-1.8f, 0f, -1.8f), g + new Vector3(-1.0f, 6f, 1.8f), 4, 4);
        b.Box(g + new Vector3(1.0f, 0f, -1.8f), g + new Vector3(1.8f, 6f, 1.8f), 4, 4);
        b.Box(g + new Vector3(-1.8f, 4f, -1.8f), g + new Vector3(1.8f, 6.4f, 1.8f), 4, 4);
        // the hall in the bailey: timber walls under a thatched roof
        var h0 = bc + new Vector3(-1f, below, -1.5f); var h1 = bc + new Vector3(6f, 3.6f, 2.5f);
        b.Box(h0, h1, 4, -1);
        b.Gable(h0, h1, 3.0f, 0.4f);
        var go = CivicFinish("Motte and bailey", b, eaOak, eaThatch, new Color(0.9f, 0.82f, 0.72f), new Color(1.0f, 0.92f, 0.78f), new Color(1f, 1f, 1f),
                             new Color(0.8f, 0.66f, 0.5f), new Color(0.35f, 0.25f, 0.18f), new Color(0.45f, 0.62f, 0.3f));
        return go;
    }

    /// <summary>A barn, a granary on staddle stones, or a hurdle pen in a corner of an open field (parts as EraFarm:
    /// 0 brown soil and timber, 3 straw).</summary>
    static void Steading(Builder b, System.Random r, int kind)
    {
        if (kind == 0)
        {
            // a small aisled barn: low timber walls, a tall thatched roof, a wagon door
            var a = new Vector3(0.6f, -0.2f, 1.2f); var c = new Vector3(3.8f, 1.5f, 3.8f);
            b.Box(a, c, 0, -1);
            b.Gable(a, c, 1.9f, 0.25f);
            b.Box(new Vector3(1.7f, 0f, 1.12f), new Vector3(2.7f, 1.35f, 1.2f), 3, 3);
        }
        else if (kind == 1)
        {
            // a granary raised on staddle stones, out of reach of rats
            foreach (var p in new[] { new Vector3(1.6f, 0f, 1.8f), new Vector3(3.2f, 0f, 1.8f), new Vector3(1.6f, 0f, 3.3f), new Vector3(3.2f, 0f, 3.3f) })
            {
                b.Cyl(p, 0.12f, 0f, 0.55f, 6, 3, 3);
                b.Cyl(p, 0.26f, 0.55f, 0.66f, 8, 3, 3);
            }
            var a = new Vector3(1.3f, 0.66f, 1.5f); var c = new Vector3(3.5f, 1.9f, 3.6f);
            b.Box(a, c, 0, -1);
            b.Gable(a, c, 1.2f, 0.2f);
        }
        else
        {
            // a wattle hurdle pen with a few pigs
            float x0 = 0.8f, x1 = 3.7f, z0 = 1.0f, z1 = 3.7f, hh = 0.75f, t = 0.1f;
            b.Box(new Vector3(x0, 0f, z0), new Vector3(x1, hh, z0 + t), 0, 0);
            b.Box(new Vector3(x0, 0f, z1 - t), new Vector3(x1, hh, z1), 0, 0);
            b.Box(new Vector3(x0, 0f, z0), new Vector3(x0 + t, hh, z1), 0, 0);
            b.Box(new Vector3(x1 - t, 0f, z0), new Vector3(x1, hh, z1 - 0.9f), 0, 0);
            for (int k = 0; k < 3; k++)
            {
                float x = x0 + 0.6f + (float)r.NextDouble() * 1.8f, z = z0 + 0.5f + (float)r.NextDouble() * 1.8f;
                b.Box(new Vector3(x - 0.32f, 0.12f, z - 0.17f), new Vector3(x + 0.32f, 0.5f, z + 0.17f), 3, 3);
            }
        }
    }
}
