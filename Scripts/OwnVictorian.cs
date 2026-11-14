using UnityEngine;

/// <summary>
/// Victorian buildings (1837-1900), from docs/research/06_VICTORIAN.md: byelaw two-up two-down workers' terraces
/// (two houses to a lot, flat fronts onto the street, rear offshots and yards with privies), bay-fronted terraces with
/// front gardens, Gothic and Italianate villas, plate-glass shops, pubs with glazed-tile fronts, and red-brick mills
/// with engine-house chimneys or north-light sheds.
/// Mesh parts: 0 red brick, 1 slate, 2 stone, 3 lit glass, 4 white paint, 5 yellow / polychrome brick or stucco,
/// 6 door and fascia paint, 7 black iron and tiles, 8 dark glass.
/// </summary>
public static partial class BuildingFactory
{
    static Material viBrick, viStock;

    static void VicInit()
    {
        EarlyInit();
        if (viBrick != null) return;
        viBrick = PbrOr("BrickWeathered", new Vector2(1.25f, 2.5f), geoBrick);
        viStock = PbrOr("BrickHand", new Vector2(3.3f, 3.3f), geoStock);
    }

    /// <summary>A Victorian sash: big panes (one-over-one, or two-over-two), horns, a stone sill and a segmental head.</summary>
    static void VicSash(Builder b, System.Random r, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, bool twoOverTwo, int headPart, bool worn)
    {
        bool wasDetail = b.detail; b.detail = true;
        SlabBox(b, c, n, t, hw, hh, -0.02f, 0.02f, worn ? 8 : (r.NextDouble() < 0.4 ? 3 : 8));
        SlabBox(b, c + Vector3.up * (hh - 0.035f), n, t, hw, 0.035f, 0f, 0.07f, 4);
        SlabBox(b, c - Vector3.up * (hh - 0.035f), n, t, hw, 0.035f, 0f, 0.07f, 4);
        foreach (int s in new[] { -1, 1 })
        {
            SlabBox(b, c + t * (s * (hw - 0.035f)), n, t, 0.035f, hh, 0f, 0.07f, 4);
            SlabBox(b, c + t * (s * (hw - 0.06f)) - Vector3.up * 0.06f, n, t, 0.025f, 0.05f, 0.04f, 0.08f, 4);   // horns
        }
        SlabBox(b, c, n, t, hw, 0.03f, 0f, 0.075f, 4);                                       // meeting rail
        if (twoOverTwo) SlabBox(b, c, n, t, 0.015f, hh, 0f, 0.05f, 4);
        b.detail = wasDetail;
        SlabBox(b, c - Vector3.up * (hh + 0.06f), n, t, hw + 0.1f, 0.06f, 0f, 0.14f, 2);     // stone sill
        SlabBox(b, c + Vector3.up * (hh + 0.13f), n, t, hw + 0.1f, 0.13f, 0f, 0.035f, headPart);   // segmental head (yellow brick or stone)
    }

    /// <summary>A canted bay window from y0 to y1 (sill at y0), projecting 'proj' from the wall at z = D, centred on x.</summary>
    static void CantedBay(Builder b, System.Random r, float x, float D, float hw, float proj, float y0, float y1, bool worn)
    {
        var p = new[] { new Vector3(x - hw, 0f, D), new Vector3(x - hw * 0.6f, 0f, D + proj), new Vector3(x + hw * 0.6f, 0f, D + proj), new Vector3(x + hw, 0f, D) };
        Vector3 up0 = Vector3.up * y0, up1 = Vector3.up * y1;
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = p[i], c = p[i + 1];
            Vector3 nrm = Vector3.Cross(Vector3.up, c - a).normalized;
            if (Vector3.Dot(nrm, Vector3.forward) < 0f) nrm = -nrm;
            b.Quad(a + Vector3.up * -1.2f, c + Vector3.up * -1.2f, c + up0, a + up0, nrm, 0);        // brick base
            b.Quad(a + up0, c + up0, c + up1, a + up1, nrm, worn ? 8 : (r.NextDouble() < 0.5 ? 3 : 8));
            bool wasDetail = b.detail; b.detail = true;
            Vector3 m = (a + c) * 0.5f + nrm * 0.02f, along = (c - a).normalized * 0.04f;
            b.Quad(m - along + up0, m + along + up0, m + along + up1, m - along + up1, nrm, 4);        // mullion
            Vector3 rail = Vector3.up * ((y0 + y1) * 0.5f);
            b.Quad(a + rail + nrm * 0.02f - Vector3.up * 0.03f, c + rail + nrm * 0.02f - Vector3.up * 0.03f, c + rail + nrm * 0.02f + Vector3.up * 0.03f, a + rail + nrm * 0.02f + Vector3.up * 0.03f, nrm, 4);
            b.detail = wasDetail;
            // stone sill and lintel bands
            b.Quad(a + up0 - Vector3.up * 0.1f + nrm * 0.05f, c + up0 - Vector3.up * 0.1f + nrm * 0.05f, c + up0 + nrm * 0.05f, a + up0 + nrm * 0.05f, nrm, 2);
            b.Quad(a + up1 + nrm * 0.03f, c + up1 + nrm * 0.03f, c + up1 + Vector3.up * 0.22f + nrm * 0.03f, a + up1 + Vector3.up * 0.22f + nrm * 0.03f, nrm, 2);
        }
        // the bay's own lead or slate roof, sloping back to the wall
        Vector3 top = Vector3.up * (y1 + 0.22f), wallTop = Vector3.up * (y1 + 0.75f);
        b.Quad(p[0] + top, p[1] + top, p[1] + wallTop - (p[1] - p[0]).z * Vector3.forward, p[0] + wallTop, Vector3.up + Vector3.forward, 1);
        b.Quad(p[1] + top, p[2] + top, new Vector3(p[2].x, 0f, D) + wallTop, new Vector3(p[1].x, 0f, D) + wallTop, Vector3.up + Vector3.forward, 1);
        b.Quad(p[2] + top, p[3] + top, p[3] + wallTop, new Vector3(p[2].x, 0f, D) + wallTop, Vector3.up + Vector3.forward, 1);
    }

    /// <summary>A Victorian front door: four panels, a rectangular fanlight above, a polychrome or stone arch.</summary>
    static void VicDoor(Builder b, Vector3 wall, Vector3 n, Vector3 t, float x, bool arch)
    {
        Vector3 c = wall + t * x;
        SlabBox(b, c + Vector3.up * 1.05f, n, t, 0.45f, 1.05f, -0.02f, 0.03f, 6);
        SlabBox(b, c + Vector3.up * 2.3f, n, t, 0.45f, 0.17f, -0.02f, 0.03f, 3);             // fanlight
        SlabBox(b, c + Vector3.up * 2.12f, n, t, 0.5f, 0.03f, 0f, 0.06f, 4);
        if (arch) HalfDisc(b, c + Vector3.up * 2.48f, n, t, 0.62f, 0.025f, 5, 10);
        else SlabBox(b, c + Vector3.up * 2.6f, n, t, 0.6f, 0.12f, 0f, 0.03f, 5);
        SlabBox(b, c + Vector3.up * 0.06f, n, t, 0.55f, 0.06f, 0f, 0.35f, 2);                // step
    }

    static readonly string[] PubNames = { "THE RAILWAY", "THE VICTORIA", "THE PRINCE ALBERT", "THE ROYAL OAK", "THE PLOUGH", "THE STATION HOTEL", "THE FOUNDRY ARMS" };

    static GameObject CreateVictorian(Tool zone, int level, int seed)
    {
        VicInit();
        var r = new System.Random(seed * 41 + level * 5 + (int)zone * 17);
        var b = new Builder();
        const float below = -1.5f;
        bool worn = CurrentCondition < 30;
        bool res = zone == Tool.Residential, ind = zone == Tool.Industrial, com = zone == Tool.Commercial;
        int kind = com ? Goods.ShopKind(seed) : -1;
        bool pub = kind == Goods.Pub;
        Vector3 F = Vector3.forward, Rt = Vector3.right, Bk = Vector3.back, Lt = Vector3.left;
        float W = CurrentAligned ? 3.96f : 3.4f, D = 3.0f;
        bool villa = res && level == 3;
        bool italianate = villa && r.NextDouble() < 0.4;
        bool workers = res && level == 1;
        string goName = "Victorian building";
        float ridge;

        if (ind)
        {
            bool mill = level >= 2 && (seed / 3) % 2 == 0;
            if (mill)
            {
                // a four-storey mill: rows of large segmental-headed windows, stone bands, a slate roof
                float fh = 3.1f, h = 4 * fh; D = 3.4f;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
                for (int f = 0; f < 4; f++)
                {
                    b.Box(new Vector3(-W - 0.04f, f * fh + 0.05f, -D - 0.04f), new Vector3(W + 0.04f, f * fh + 0.2f, D + 0.04f), 2, 2);
                    foreach (var face in new[] { (F, Rt, F * D), (Bk, Lt, Bk * D) })
                        for (float x = -W + 0.9f; x < W - 0.5f; x += 1.55f)
                            VicSash(b, r, face.Item3 + face.Item2 * x + Vector3.up * (f * fh + 1.6f), face.Item1, face.Item2, 0.5f, 0.85f, true, 5, worn);
                }
                b.Box(new Vector3(-W - 0.15f, h, -D - 0.15f), new Vector3(W + 0.15f, h + 0.35f, D + 0.15f), 2, 2);
                TerraceRoof(b, W, -D, D, h + 0.35f, 2.0f, 0.2f, 0);
                ridge = h + 2.4f;
                if ((seed / 7) % 2 == 0)
                {
                    // the engine house's chimney: a tall round stack, narrowing in stages
                    float cx = W - 1.0f, cz = -D + 1.0f;
                    b.Box(new Vector3(cx - 1.0f, below, cz - 1.0f), new Vector3(cx + 1.0f, 2.5f, cz + 1.0f), 2, 2);
                    float y = 2.5f, rad = 0.85f;
                    for (int k = 0; k < 4; k++) { b.Cyl(new Vector3(cx, 0f, cz), rad, y, y + 6f, 12, 0, 0); y += 6f; rad -= 0.1f; }
                    b.Cyl(new Vector3(cx, 0f, cz), rad + 0.18f, y, y + 0.5f, 12, 7, 7);
                    ridge = y + 0.5f;
                }
                goName = "Victorian mill";
            }
            else
            {
                // works with north-light (sawtooth) roofs: steep glazed slopes facing away from the sun
                float h = 4.2f; D = 3.5f;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
                int teeth = 3;
                float tw = 2f * D / teeth;
                for (int k = 0; k < teeth; k++)
                {
                    float z0 = -D + k * tw, z1 = z0 + tw;
                    b.Quad(new Vector3(-W, h, z0), new Vector3(W, h, z0), new Vector3(W, h + 2.2f, z1 - 0.1f), new Vector3(-W, h + 2.2f, z1 - 0.1f), new Vector3(0f, tw, -2.2f), 1);   // slate slope
                    b.Quad(new Vector3(W, h, z1), new Vector3(-W, h, z1), new Vector3(-W, h + 2.2f, z1 - 0.1f), new Vector3(W, h + 2.2f, z1 - 0.1f), F, worn ? 8 : 3);                   // glazing
                    foreach (int s in new[] { -1, 1 }) b.Tri(new Vector3(s * W, h, z0), new Vector3(s * W, h, z1), new Vector3(s * W, h + 2.2f, z1 - 0.1f), s > 0 ? Rt : Lt, 0);
                }
                SlabBox(b, F * D + Vector3.up * 1.6f, F, Rt, 1.3f, 1.6f, -0.02f, 0.05f, 6);               // cart doors
                SlabBox(b, F * D + Vector3.up * 3.35f, F, Rt, 1.45f, 0.15f, 0f, 0.05f, 5);
                for (float x = -W + 0.8f; x < -1.6f; x += 1.3f) VicSash(b, r, F * D + Rt * x + Vector3.up * 2.0f, F, Rt, 0.4f, 0.75f, true, 5, worn);
                for (float x = 2.0f; x < W - 0.4f; x += 1.3f) VicSash(b, r, F * D + Rt * x + Vector3.up * 2.0f, F, Rt, 0.4f, 0.75f, true, 5, worn);
                ridge = h + 2.2f;
                goName = "Victorian works";
            }
        }
        else if (villa)
        {
            // a detached villa set back behind a garden wall; Gothic or Italianate
            float w = 3.1f, d = 2.9f, fh = 3.0f, h = 2 * fh;
            b.Box(new Vector3(-w, below, -d), new Vector3(w, h, d), italianate ? 5 : 0, -1);
            b.Box(new Vector3(-w - 0.05f, below, -d - 0.05f), new Vector3(w + 0.05f, 0.5f, d + 0.05f), 2, 2);
            if (!italianate) for (float y = 1.2f; y < h; y += 1.5f) SlabBox(b, F * d + Vector3.up * y, F, Rt, w, 0.06f, 0f, 0.02f, 5);   // polychrome bands
            // two-storey bay on one side, door and windows on the other
            float bx = -w * 0.45f;
            CantedBay(b, r, bx, d, 1.15f, 0.7f, 0.85f, 2.55f, worn);
            CantedBay(b, r, bx, d, 1.15f, 0.7f, fh + 0.85f, fh + 2.4f, worn);
            VicDoor(b, F * d, F, Rt, w * 0.5f, !italianate);
            VicSash(b, r, F * d + Rt * (w * 0.5f) + Vector3.up * (fh + 1.6f), F, Rt, 0.5f, 0.85f, false, italianate ? 2 : 5, worn);
            foreach (var face in new[] { (Rt, Bk, Rt * w), (Lt, F, Lt * w), (Bk, Lt, Bk * d) })
                for (int f = 0; f < 2; f++) VicSash(b, r, face.Item3 + Vector3.up * (f * fh + 1.6f), face.Item1, face.Item2, 0.48f, 0.82f, false, italianate ? 2 : 5, worn);
            if (italianate)
            {
                // low hipped roof on deep bracketed eaves, a stucco front
                b.Box(new Vector3(-w - 0.5f, h - 0.15f, -d - 0.5f), new Vector3(w + 0.5f, h + 0.1f, d + 0.5f), 2, 2);
                for (float x = -w; x <= w + 0.01f; x += 0.9f)
                    foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(x - 0.08f, h - 0.45f, s * d - 0.02f), new Vector3(x + 0.08f, h - 0.15f, s * d + s * 0.45f), 2, 2);
                Hip(b, -w, w, -d, d, h + 0.1f, 1.6f, 0.55f);
                ridge = h + 1.7f;
            }
            else
            {
                // steep slate roof with a front gable over the bay, carved bargeboards and a finial
                TerraceRoof(b, w, -d, d, h, 3.0f, 0.4f, 0);
                b.Box(new Vector3(bx - 1.45f, h - 0.05f, d - 1.2f), new Vector3(bx + 1.45f, h + 1.0f, d + 0.75f), 0, -1);
                Prism(b, new Vector3(bx, h + 1.0f, d + 0.75f), F, Rt, 1.45f, 1.9f, -1.95f, 0.02f, 0);
                b.Quad(new Vector3(bx - 1.7f, h + 0.85f, d + 0.95f), new Vector3(bx, h + 3.05f, d + 0.95f), new Vector3(bx, h + 3.05f, d - 1.3f), new Vector3(bx - 1.7f, h + 0.85f, d - 1.3f), new Vector3(-1f, 1f, 0f), 1);
                b.Quad(new Vector3(bx + 1.7f, h + 0.85f, d - 1.3f), new Vector3(bx, h + 3.05f, d - 1.3f), new Vector3(bx, h + 3.05f, d + 0.95f), new Vector3(bx + 1.7f, h + 0.85f, d + 0.95f), new Vector3(1f, 1f, 0f), 1);
                foreach (int s in new[] { -1, 1 }) Beam(b, new Vector3(bx + s * 1.75f, h + 0.75f, d + 0.98f), new Vector3(bx, h + 3.1f, d + 0.98f), F, 0.09f, -0.02f, 0.05f, 4);   // bargeboards
                b.Box(new Vector3(bx - 0.04f, h + 3.0f, d + 0.9f), new Vector3(bx + 0.04f, h + 3.7f, d + 0.98f), 4, 4);              // finial
                Lancet(b, new Vector3(bx, h + 1.4f, d + 0.75f), F, Rt, 0.3f, 0.35f);
                ridge = h + 3.0f;
            }
            foreach (int s in new[] { -1, 1 }) Stack(b, s * (w - 0.4f), -0.5f, h, ridge + 0.9f, 0.32f, 0.5f, 2);
            // the garden wall with gate piers and railings
            float gz = 3.85f;
            b.Box(new Vector3(-3.9f, 0f, gz - 0.12f), new Vector3(-0.8f, 0.7f, gz + 0.12f), 0, 2);
            b.Box(new Vector3(0.8f, 0f, gz - 0.12f), new Vector3(3.9f, 0.7f, gz + 0.12f), 0, 2);
            foreach (float x in new[] { -0.8f, 0.8f }) b.Box(new Vector3(x - 0.22f, 0f, gz - 0.22f), new Vector3(x + 0.22f, 1.35f, gz + 0.22f), 2, 2);
            Railings(b, -3.85f, -0.95f, gz); Railings(b, 0.95f, 3.85f, gz);
            goName = italianate ? "Italianate villa" : "Gothic villa";
        }
        else
        {
            // terraces, shops and pubs: brick fronts on the street line, a continuous slate roof
            int floors = workers ? 2 : com ? 3 : 2;
            float fh = workers ? 2.6f : 2.9f, h = floors * fh;
            if (com) fh = 3.0f;
            h = floors * fh;
            bool front = res && !workers;                        // bay-fronted houses sit behind a small garden
            float fz = front ? 2.4f : D;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, h, fz), 0, -1);
            b.Box(new Vector3(-W - 0.03f, below, -D - 0.03f), new Vector3(W + 0.03f, 0.35f, fz + 0.03f), 2, 2);
            // polychrome bands at the sill and lintel lines on better houses and shops
            if (!workers) for (int f = 1; f < floors; f++) SlabBox(b, F * fz + Vector3.up * (f * fh + 0.05f), F, Rt, W, 0.08f, 0f, 0.03f, 5);
            Vector3 face = F * fz;

            if (workers)
            {
                // two byelaw houses side by side: door and window below, two windows above, each
                foreach (int s in new[] { -1, 1 })
                {
                    float cx = s * W * 0.5f;
                    bool doorLeft = s < 0;
                    VicDoor(b, face, F, Rt, cx + (doorLeft ? -W * 0.25f : W * 0.25f), false);
                    VicSash(b, r, face + Rt * (cx + (doorLeft ? W * 0.2f : -W * 0.2f)) + Vector3.up * 1.4f, F, Rt, 0.5f, 0.75f, true, 5, worn);
                    foreach (int k in new[] { -1, 1 }) VicSash(b, r, face + Rt * (cx + k * W * 0.22f) + Vector3.up * (fh + 1.35f), F, Rt, 0.42f, 0.7f, true, 5, worn);
                    // rear offshot, back yard wall and privy
                    b.Box(new Vector3(cx - W * 0.42f, below, -D - 2.2f), new Vector3(cx, h - 0.4f, -D), 0, -1);
                    b.Quad(new Vector3(cx - W * 0.42f - 0.1f, h - 0.4f, -D - 2.35f), new Vector3(cx + 0.1f, h - 0.4f, -D - 2.35f), new Vector3(cx + 0.1f, h + 0.3f, -D), new Vector3(cx - W * 0.42f - 0.1f, h + 0.3f, -D), new Vector3(0f, 2f, -0.7f), 1);
                    b.Box(new Vector3(cx + 0.05f, 0f, -3.95f), new Vector3(cx + W * 0.48f, 1.8f, -3.8f), 0, 2);   // yard wall
                    b.Box(new Vector3(cx + W * 0.25f, 0f, -3.8f), new Vector3(cx + W * 0.48f, 2.0f, -3.0f), 0, 1);   // privy
                }
                b.Box(new Vector3(-0.08f, 0f, -3.95f), new Vector3(0.08f, 1.8f, -D), 0, 2);                         // dividing wall
            }
            else if (res)
            {
                // a bay-fronted terrace house with a little front garden
                float bx = -W * 0.35f;
                CantedBay(b, r, bx, fz, 1.2f, 0.65f, 0.85f, 2.5f, worn);
                VicDoor(b, face, F, Rt, W * 0.55f, true);
                VicSash(b, r, face + Rt * bx + Vector3.up * (fh + 1.4f), F, Rt, 0.55f, 0.8f, false, 5, worn);
                VicSash(b, r, face + Rt * (W * 0.55f) + Vector3.up * (fh + 1.4f), F, Rt, 0.4f, 0.75f, false, 5, worn);
                b.Box(new Vector3(-W, 0f, 3.7f), new Vector3(W * 0.3f, 0.6f, 3.9f), 0, 2);                           // garden wall
                Railings(b, -W + 0.1f, W * 0.28f, 3.8f);
                b.Box(new Vector3(-W, 0.05f, fz), new Vector3(W * 0.3f, 0.12f, 3.7f), 7, 7);                         // front garden (tinted)
                b.Box(new Vector3(-W * 0.4f - 1.6f, below, -D - 2.0f), new Vector3(-W * 0.4f + 0.4f, h - 0.6f, -D), 0, -1);   // back extension
            }
            else
            {
                // shop or pub on the ground floor, two floors of flats above
                float sh = 3.0f;
                if (pub)
                {
                    SlabBox(b, face + Vector3.up * (sh * 0.5f), F, Rt, W, sh * 0.5f, 0f, 0.06f, 7);                    // glazed tiles
                    foreach (float x in new[] { -W * 0.55f, W * 0.55f })
                    {
                        SlabBox(b, face + Rt * x + Vector3.up * 1.55f, F, Rt, W * 0.33f, 0.9f, 0.06f, 0.08f, worn ? 8 : 3);
                        SlabBox(b, face + Rt * x + Vector3.up * 1.55f, F, Rt, W * 0.33f, 0.02f, 0.08f, 0.1f, 6);
                    }
                    SlabBox(b, face + Vector3.up * 1.15f, F, Rt, 0.5f, 1.15f, 0.06f, 0.09f, 6);
                    b.Box(new Vector3(-0.05f, sh + 0.2f, fz), new Vector3(0.05f, sh + 0.28f, fz + 0.7f), 7, 7);          // lamp bracket
                    b.Box(new Vector3(-0.15f, sh - 0.25f, fz + 0.55f), new Vector3(0.15f, sh + 0.2f, fz + 0.85f), 3, 7); // lamp
                }
                else
                {
                    // plate-glass shopfront between pilasters, consoles and a fascia, a recessed door and a canvas blind
                    foreach (int s in new[] { -1, 1 }) SlabBox(b, face + Rt * (s * (W - 0.2f)) + Vector3.up * (sh * 0.5f), F, Rt, 0.18f, sh * 0.5f, 0f, 0.14f, 6);
                    SlabBox(b, face + Rt * (-0.6f) + Vector3.up * 1.55f, F, Rt, W - 1.5f, 1.15f, 0f, 0.03f, worn ? 8 : 3);
                    for (int k = -1; k <= 1; k += 2) SlabBox(b, face + Rt * (-0.6f + k * (W - 1.5f) * 0.5f) + Vector3.up * 1.55f, F, Rt, 0.025f, 1.15f, 0.03f, 0.06f, 6);
                    SlabBox(b, face + Vector3.up * 0.2f, F, Rt, W - 0.2f, 0.2f, 0f, 0.06f, 6);                         // stall riser
                    SlabBox(b, face + Rt * (W - 0.9f) + Vector3.up * 1.15f, F, Rt, 0.45f, 1.15f, -0.25f, -0.2f, 6);   // recessed door
                    if (r.NextDouble() < 0.7)
                        for (int k = 0; k < 7; k++)                                                                    // striped blind
                        {
                            float x0 = -W + k * (2f * W / 7f);
                            b.Quad(new Vector3(x0, sh + 0.05f, fz), new Vector3(x0 + 2f * W / 7f, sh + 0.05f, fz), new Vector3(x0 + 2f * W / 7f, sh - 0.55f, fz + 1.3f), new Vector3(x0, sh - 0.55f, fz + 1.3f), new Vector3(0f, 1.3f, 0.6f), k % 2 == 0 ? 5 : 4);
                        }
                }
                SlabBox(b, face + Vector3.up * (sh + 0.25f), F, Rt, W, 0.25f, 0f, 0.12f, 6);                        // fascia
                foreach (int s in new[] { -1, 1 }) SlabBox(b, face + Rt * (s * (W - 0.12f)) + Vector3.up * (sh + 0.25f), F, Rt, 0.1f, 0.3f, 0f, 0.2f, 2);   // consoles
                SlabBox(b, face + Vector3.up * (sh + 0.55f), F, Rt, W + 0.03f, 0.06f, 0f, 0.22f, 2);
                for (int f = 1; f < floors; f++)
                    foreach (float x in new[] { -W * 0.55f, 0f, W * 0.55f })
                        VicSash(b, r, face + Rt * x + Vector3.up * (f * fh + 1.5f), F, Rt, 0.42f, 0.78f, f == floors - 1, 5, worn);
            }
            TerraceRoof(b, W, -D, fz, h, 2.2f, 0.3f, 0);
            ridge = h + 2.2f;
            // chimney stacks on the party walls (and between the two workers' houses)
            foreach (float x in workers ? new[] { -W + 0.25f, 0f, W - 0.25f } : new[] { -W + 0.25f, W - 0.25f })
                Stack(b, x, (fz - D) * 0.5f, h, ridge + 0.75f, 0.26f, 0.42f, workers ? 2 : 3);
            goName = workers ? "Workers' terrace" : res ? "Bay-fronted terrace" : pub ? "Victorian pub" : "Victorian shop";
        }

        var go = MakeLod(goName, b, new[] { viBrick, ownSlate, geoAshlar, ownGlass, ownFrame, villa && italianate ? geoPlaster : viStock, ownAccent, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer farMr);
        float soot = (ind || CurrentDistrict == 2 ? 0.88f : 1f) * (worn ? 0.78f : 1f);
        Color brick = new[] { new Color(1.32f, 1.12f, 1.0f), new Color(1.4f, 1.12f, 0.95f), new Color(1.2f, 1.05f, 0.98f) }[r.Next(3)];
        Color door = new[] { new Color(0.1f, 0.24f, 0.16f), new Color(0.35f, 0.08f, 0.1f), new Color(0.07f, 0.07f, 0.08f), new Color(0.12f, 0.14f, 0.3f) }[r.Next(4)];
        SetPart(mr, 0, brick * soot);
        SetPart(mr, 1, new Color(1.3f, 1.36f, 1.5f) * soot);
        SetPart(mr, 2, new Color(1.0f, 1.0f, 1.02f) * soot);
        SetPart(mr, 3, new Color(0.26f, 0.31f, 0.36f));
        SetPart(mr, 4, new Color(0.88f, 0.88f, 0.85f) * (worn ? 0.7f : 1f));
        SetPart(mr, 5, villa && italianate ? new Color(1.0f, 0.96f, 0.88f) * soot : new Color(1.35f, 1.22f, 0.88f) * soot);   // stucco, or yellow-brick bands
        SetPart(mr, 6, door);
        SetPart(mr, 7, pub ? new Color(0.12f, 0.28f, 0.2f) : res && !workers ? new Color(0.32f, 0.5f, 0.24f) : new Color(0.06f, 0.06f, 0.07f));   // tiles, garden, or iron
        SetPart(mr, 8, new Color(0.16f, 0.19f, 0.23f));
        CopyColours(mr, farMr);
        if (com)
        {
            string name = pub ? PubNames[Mathf.Abs(seed / 8) % PubNames.Length] : Surnames[Mathf.Abs(seed / 7) % Surnames.Length] + "  " + GeorgianTrade(kind, seed);
            Sign(go, name, new Vector3(0f, 3.25f, (pub ? D : D) + 0.13f), 2f * W - 0.8f, 0.36f, door, new Color(1f, 0.9f, 0.6f), 0f, false);
        }
        return go;
    }
}
