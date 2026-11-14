using UnityEngine;

/// <summary>
/// The town museum (heritage, master prompt §12).
///
/// F: the Ashmolean (1683) and the British Museum (opened 1759) were the first public museums; the Museums Act 1845
/// let boroughs build them, and most English towns had one by 1900, usually a classical building with a portico and
/// top-lit galleries under glazed lanterns. 20th-century museums were plainer; many recent ones are extensions in
/// glass beside older buildings. G: the Museum, from the Victorian era, one per town: Victorian and Edwardian, a
/// stone building with a Greek portico, a pediment and a glazed lantern; after 1940, a plain brick-and-stone gallery;
/// Modern, the Victorian museum with a glass extension. It draws visitors (more for every listed building in town).
/// </summary>
public static partial class BuildingFactory
{
    static GameObject Museum(int era)
    {
        EarlyInit(); VicInit();
        var b = new Builder();
        bool modern = era >= Eras.Modern;
        bool plain = era == Eras.Twentieth && CurrentYear >= 1940;
        float H = 8.5f;
        if (plain)
        {
            // a post-war gallery: a long low block of brick with a stone band, few windows, a flat roof and a canopy
            Body(b, -8f, 8f, -5f, 5f, 6.5f, 0);
            b.Box(new Vector3(-8.2f, 6.3f, -5.2f), new Vector3(8.2f, 6.8f, 5.2f), 2, 2);
            b.Box(new Vector3(-3f, 2.8f, 5f), new Vector3(3f, 3.1f, 6.8f), 2, 2);
            SlabBox(b, new Vector3(0f, 1.4f, 5f), SF, SR, 1.6f, 1.4f, 0f, 0.05f, 3);
            foreach (float x in new[] { -6f, 6f }) SlabBox(b, new Vector3(x, 3.6f, 5f), SF, SR, 0.5f, 2.2f, 0f, 0.04f, 3);
            var pg = ServiceFinish("Museum", b, viBrick, VBrick, Tile, new Color(0.2f, 0.2f, 0.22f), new Color(0.3f, 0.3f, 0.3f));
            Sign(pg, "MUSEUM", new Vector3(0f, 4.5f, 5.05f), 3.2f, 0.6f, new Color(0.15f, 0.15f, 0.15f), new Color(0.9f, 0.9f, 0.88f), 0f, false);
            return pg;
        }
        // the classical museum: a stone body on a plinth, a portico of four columns under a pediment, a glazed lantern
        b.Box(new Vector3(-8f, -1.5f, -5.5f), new Vector3(8f, 1.0f, 5.5f), 2, 2);                  // plinth
        b.Box(new Vector3(-7.6f, 1.0f, -5.2f), new Vector3(7.6f, H, 5.0f), 0, -1);
        b.Box(new Vector3(-7.8f, H - 0.6f, -5.4f), new Vector3(7.8f, H, 5.2f), 2, 2);              // entablature
        Hip(b, -7.6f, 7.6f, -5.2f, 5.0f, H, 2.2f, 0.25f);
        b.Box(new Vector3(-3f, H + 1.2f, -2.5f), new Vector3(3f, H + 2.6f, 2.5f), 3, 3);          // the glazed lantern over the galleries
        b.Box(new Vector3(-3.15f, H + 2.6f, -2.65f), new Vector3(3.15f, H + 2.8f, 2.65f), 4, 4);
        // steps and the portico
        for (int s = 0; s < 4; s++) b.Box(new Vector3(-4.2f + s * 0.0f, -1.5f, 5.0f + (3 - s) * 0.45f), new Vector3(4.2f, 1.0f - (3 - s) * 0.25f, 5.0f + (4 - s) * 0.45f), 2, 2);
        foreach (float x in new[] { -3.3f, -1.1f, 1.1f, 3.3f })
        {
            b.Box(new Vector3(x - 0.5f, 1.0f, 6.3f), new Vector3(x + 0.5f, 1.35f, 7.3f), 2, 2);   // column base
            b.Cyl(new Vector3(x, 0f, 6.8f), 0.36f, 1.35f, H - 1.0f, 12, 2, 2);
            b.Box(new Vector3(x - 0.5f, H - 1.0f, 6.3f), new Vector3(x + 0.5f, H - 0.6f, 7.3f), 2, 2);  // capital
        }
        b.Box(new Vector3(-4.3f, H - 0.6f, 5.0f), new Vector3(4.3f, H + 0.2f, 7.5f), 2, 2);
        Prism(b, new Vector3(0f, H + 0.2f, 7.5f), SF, SR, 4.4f, 1.8f, -2.5f, 0.02f, 2);           // pediment
        // tall windows down the sides, and the great door
        foreach (int side in new[] { -1, 1 })
            for (float z = -3.5f; z <= 3.6f; z += 2.4f)
                SlabBox(b, new Vector3(side * 7.6f, 4.6f, z), side > 0 ? SR : SL, side > 0 ? SB : SF, 0.5f, 1.5f, 0f, 0.04f, 3);
        SlabBox(b, new Vector3(0f, 2.9f, 5.0f), SF, SR, 0.9f, 1.9f, 0f, 0.05f, 6);
        if (modern)
        {
            // a glass extension beside the old museum
            b.Box(new Vector3(7.6f, -1.5f, -4f), new Vector3(13f, 6f, 3.5f), 3, 4);
            b.Box(new Vector3(7.5f, 6f, -4.1f), new Vector3(13.1f, 6.3f, 3.6f), 4, 4);
        }
        var go = ServiceFinish("Museum", b, geoAshlar, new Color(1.05f, 1.02f, 0.95f), VSlate, new Color(0.12f, 0.1f, 0.09f), new Color(0.3f, 0.3f, 0.3f));
        Sign(go, "MUSEUM", new Vector3(0f, H - 0.3f, 7.52f), 3.4f, 0.45f, new Color(0.2f, 0.17f, 0.12f), new Color(0.93f, 0.9f, 0.82f), 0f, false);
        return go;
    }
}
