using UnityEngine;

/// <summary>
/// Buildings for the first three eras of the 1,000 Years game (1066-1700): low thatched Norman cottages, then
/// timber-framed medieval houses, then tall jettied Tudor houses with clay tiles; stone and timber workshops.
/// Uses the same nine mesh parts as the other hand-built buildings.
/// </summary>
public static partial class BuildingFactory
{
    /// <summary>The era the next building is made in (set by the zone system, like CurrentDistrict).</summary>
    public static int CurrentEra = 4;

    static readonly Color Timber = new Color(0.28f, 0.19f, 0.12f), Thatch = new Color(1.25f, 1.02f, 0.58f), ClayTile = new Color(1.9f, 0.95f, 0.72f);

    /// <summary>Timber framing on one face: corner posts, a rail at each floor, braces and studs.</summary>
    static void Framing(Builder b, Vector3 n, Vector3 t, float S, float h, float floors, float yBase = 0f)
    {
        float fh = h / floors;
        Vector3 up0 = Vector3.up * yBase;
        foreach (float x in new[] { -S + 0.12f, S - 0.12f }) SlabBox(b, up0 + n * S + t * x + Vector3.up * (h * 0.5f), n, t, 0.12f, h * 0.5f, 0f, 0.07f, 4);
        for (int f = 0; f <= floors; f++) SlabBox(b, up0 + n * S + Vector3.up * Mathf.Min(h - 0.08f, f * fh + 0.08f), n, t, S, 0.08f, 0f, 0.07f, 4);
        for (int f = 0; f < floors; f++)
        {
            float y0 = f * fh;
            foreach (float x in new[] { -S * 0.5f, S * 0.5f }) SlabBox(b, up0 + n * S + t * x + Vector3.up * (y0 + fh * 0.5f), n, t, 0.07f, fh * 0.5f, 0f, 0.06f, 4);
            // a pair of diagonal braces, stepped
            for (int k = 0; k < 4; k++)
            {
                float u = (k + 0.5f) / 4f;
                SlabBox(b, up0 + n * S + t * (-S + 0.2f + u * (S * 0.5f - 0.2f)) + Vector3.up * (y0 + 0.15f + u * (fh - 0.3f)), n, t, 0.22f, 0.07f, 0f, 0.06f, 4);
                SlabBox(b, up0 + n * S + t * (S - 0.2f - u * (S * 0.5f - 0.2f)) + Vector3.up * (y0 + 0.15f + u * (fh - 0.3f)), n, t, 0.22f, 0.07f, 0f, 0.06f, 4);
            }
        }
    }

    static GameObject CreateMedieval(Tool zone, int level, int seed)
    {
        OwnInit();
        var r = new System.Random(seed * 31 + level * 7 + (int)zone);
        var b = new Builder();
        const float below = -1.5f;
        bool workshop = zone == Tool.Industrial;
        float S = workshop ? 3.5f : level == 1 ? 2.8f : 3.2f;
        // Norman cottages are low and thatched; Tudor houses are tall, jettied and tiled
        int era = Mathf.Clamp(CurrentEra, 0, 2);
        int floors = workshop ? 1 : Mathf.Min(level, era + 1);
        float fh = 2.7f, h = workshop ? 3.6f + level * 0.6f : floors * fh;
        bool stone = (workshop && era > 0) || (level == 3 && era >= 1 && r.NextDouble() < 0.4);
        bool thatch = r.NextDouble() < (era == 0 ? 0.95 : era == 1 ? (level == 1 ? 0.7 : 0.4) : (level == 1 ? 0.35 : 0.1));

        // ground floor, and for taller houses an upper part that juts out over the street (jettying)
        b.Box(new Vector3(-S, below, -S), new Vector3(S, Mathf.Min(h, fh), S), stone ? 0 : 5, -1);
        if (!workshop && floors > 1)
            b.Box(new Vector3(-S - 0.35f, fh, -S - 0.35f), new Vector3(S + 0.35f, h, S + 0.35f), 5, -1);
        else if (h > fh) b.Box(new Vector3(-S, fh, -S), new Vector3(S, h, S), stone ? 0 : 5, -1);
        float topS = !workshop && floors > 1 ? S + 0.35f : S;

        Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 n = ns[side], t = new Vector3(n.z, 0f, -n.x);
            if (!stone)
            {
                Framing(b, n, t, S, Mathf.Min(h, fh), 1);
                if (floors > 1) Framing(b, n, t, topS, h - fh, floors - 1, fh);
            }
            // small windows with dark glass; doors on the street side
            for (int f = 0; f < floors; f++)
            {
                float ss = f == 0 ? S : topS;
                for (int i = -1; i <= 1; i += 2)
                {
                    if (f == 0 && side == 0 && i == 1) continue;
                    Window(b, r, n * ss + t * (i * ss * 0.5f) + Vector3.up * (f * fh + 1.5f), n, t, 0.32f, 0.42f, false);
                }
            }
            if (side == 0) SlabBox(b, n * S + t * (S * 0.5f) + Vector3.up * 1.0f, n, t, 0.48f, 1.0f, -0.02f, 0.08f, 6);   // plank door
        }
        // steep roof: thatch (rounded, thick) or clay tiles
        float rise = thatch ? topS * 1.25f : topS * 1.05f;
        b.Gable(new Vector3(-topS, below, -topS), new Vector3(topS, h, topS), rise, thatch ? 0.55f : 0.35f);
        if (thatch) b.Box(new Vector3(-topS - 0.4f, h + rise - 0.25f, -0.35f), new Vector3(topS + 0.4f, h + rise + 0.15f, 0.35f), 1, 1);   // ridge roll
        // chimney: big and stone on workshops (forge, brewhouse), small on houses
        float cx = workshop ? S - 0.9f : -S * 0.5f;
        b.Box(new Vector3(cx - (workshop ? 0.7f : 0.35f), 0f, -0.4f), new Vector3(cx + (workshop ? 0.7f : 0.35f), h + rise + (workshop ? 1.8f : 0.6f), 0.4f), 0, 2);
        if (workshop)
        {
            // a lean-to shelter and a woodpile or barrels by the door
            b.Box(new Vector3(-S - 2.2f, 0f, -1.5f), new Vector3(-S, 2.0f, 1.5f), 4, -1);
            b.Quad(new Vector3(-S - 2.4f, 2.0f, -1.7f), new Vector3(-S, 2.8f, -1.7f), new Vector3(-S, 2.8f, 1.7f), new Vector3(-S - 2.4f, 2.0f, 1.7f), new Vector3(-0.8f, 2.4f, 0f), 1);
            for (int k = 0; k < 3; k++) b.Cyl(new Vector3(-S - 1.0f, 0f, -1.0f + k * 0.9f), 0.35f, 0f, 0.9f, 8, 7, 7);
        }
        if (zone == Tool.Commercial)
        {
            // a market counter under a cloth awning in front of the shop
            b.Box(new Vector3(-S + 0.3f, 0f, S), new Vector3(S - 0.3f, 0.9f, S + 0.8f), 4, 7);
            SlabBox(b, Vector3.forward * S + Vector3.up * 2.2f, Vector3.forward, Vector3.right, S - 0.2f, 0.05f, 0f, 1.3f, 7);
        }

        var go = new GameObject((zone == Tool.Residential ? "Cottage" : zone == Tool.Commercial ? "Shop" : "Workshop") + " L" + level);
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { ownBrick, thatch ? gravelRoof : ownSlate, ownTrim, ownGlass, ownFrame, ownPlaster, ownAccent, ownAccent, ownGlassDark };
        Color[] limewash = { new Color(1.12f, 1.08f, 0.95f), new Color(1.12f, 1.02f, 0.82f), new Color(1.1f, 0.98f, 0.88f), new Color(1.05f, 1.05f, 1.0f) };
        Color[] stones = { new Color(1.0f, 0.95f, 0.85f), new Color(0.88f, 0.86f, 0.82f), new Color(1.05f, 0.92f, 0.75f) };
        Color[] cloth = { new Color(0.62f, 0.18f, 0.15f), new Color(0.2f, 0.32f, 0.5f), new Color(0.75f, 0.6f, 0.25f), new Color(0.3f, 0.45f, 0.25f) };
        Color[] c =
        {
            stones[r.Next(stones.Length)], thatch ? Thatch : ClayTile, new Color(0.82f, 0.8f, 0.76f), new Color(0.35f, 0.33f, 0.3f), Timber,
            limewash[r.Next(limewash.Length)], new Color(0.35f, 0.24f, 0.15f), cloth[r.Next(cloth.Length)], new Color(0.22f, 0.24f, 0.25f)
        };
        for (int i = 0; i < c.Length; i++) { mpb.Clear(); mpb.SetColor("_BaseColor", c[i]); mr.SetPropertyBlock(mpb, i); }
        if (zone == Tool.Commercial)
        {
            string[] names = { "MARKET", "ALEHOUSE", "BAKER", "BAKER", "SADDLER", "MERCER", "SCRIVENER" };
            Sign(go, names[Goods.ShopKind(seed)], new Vector3(0f, 2.6f, S + 0.05f), 2.6f, 0.4f, new Color(0.3f, 0.2f, 0.12f), new Color(0.95f, 0.85f, 0.6f));
        }
        else if (workshop)
        {
            string[] names = { "MILLER", "BREWHOUSE", "BAKEHOUSE", "SMITHY", "CHANDLER" };
            Sign(go, names[Goods.IndustryKind(seed)], new Vector3(0f, 2.5f, S + 0.05f), 2.8f, 0.4f, new Color(0.3f, 0.2f, 0.12f), new Color(0.95f, 0.85f, 0.6f));
        }
        return go;
    }

}
