using UnityEngine;

/// <summary>
/// 20th-century and Modern buildings (docs/research/09_TWENTIETH_MODERN.md), chosen by the year each was built:
/// Edwardian (1901-18) red-brick houses with white-painted timber porches, square bays and half-timbered gables;
/// interwar (1919-44) semi-detached pairs with two-storey bays under mock-Tudor gables, pebbledash and hipped tiled
/// roofs, plain "homes for heroes" council cottages, and white Art Deco houses; post-war (1945-89) prefab bungalows,
/// brick council semis with shallow roofs and big windows, timber-clad terraces, deck-access flats and the odd
/// concrete tower block; shopping parades with flats above. Modern (1990-): new-build estate houses and brick and
/// grey-clad apartment blocks with glass balconies, and solar panels from 2010.
/// Mesh parts: 0 brick, 1 roof, 2 trim / concrete, 3 lit glass, 4 white frames, 5 render / pebbledash, 6 door and
/// fascia, 7 cladding / tiles, 8 dark glass.
/// </summary>
public static partial class BuildingFactory
{
    /// <summary>Set by the zone system: the year the building was put up (0 = the current year).</summary>
    public static int CurrentYear;

    static Material moConcrete;

    static void ModernInit()
    {
        VicInit();
        if (moConcrete == null) moConcrete = PbrOr("Concrete", new Vector2(1.2f, 1.2f), ownTrim);
    }

    /// <summary>A modern casement window (metal Crittall in the interwar years, white uPVC later).</summary>
    static void ModernWindow(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, bool crittall, bool worn)
    {
        bool wasDetail = b.detail; b.detail = true;
        SlabBox(b, c, n, t, hw, hh, -0.02f, 0.02f, worn ? 8 : 3);
        SlabBox(b, c + Vector3.up * (hh - 0.04f), n, t, hw, 0.04f, 0f, 0.06f, 4);
        SlabBox(b, c - Vector3.up * (hh - 0.04f), n, t, hw, 0.04f, 0f, 0.06f, 4);
        foreach (int s in new[] { -1, 1 }) SlabBox(b, c + t * (s * (hw - 0.04f)), n, t, 0.04f, hh, 0f, 0.06f, 4);
        SlabBox(b, c, n, t, 0.03f, hh, 0f, 0.05f, 4);
        if (crittall) for (int k = -1; k <= 1; k++) SlabBox(b, c + Vector3.up * (k * hh * 0.5f), n, t, hw, 0.012f, 0f, 0.04f, 4);
        else SlabBox(b, c + Vector3.up * (hh * 0.45f), n, t, hw, 0.025f, 0f, 0.05f, 4);
        b.detail = wasDetail;
        SlabBox(b, c - Vector3.up * (hh + 0.05f), n, t, hw + 0.06f, 0.05f, 0f, 0.1f, 2);
    }

    static GameObject CreateTwentiethOrModern(Tool zone, int level, int seed)
    {
        ModernInit();
        int era = CurrentEra;
        int year = CurrentYear > 0 ? CurrentYear : (Eras.On ? Eras.Year : 2026);
        var r = new System.Random(seed * 53 + level * 7 + (int)zone * 3 + year / 10);
        bool worn = CurrentCondition < 30;
        bool res = zone == Tool.Residential, com = zone == Tool.Commercial;
        int kind = com ? Goods.ShopKind(seed) : -1;
        // businesses whose existing modern designs fit once their time has come
        if (com && ((kind == Goods.Petrol && year >= 1919) || (kind == Goods.Supermarket && year >= 1955) || (kind == Goods.Office && year >= 1950) || (kind == Goods.Cafe && year >= 1990)))
            return null;
        if (zone == Tool.Industrial && year >= 1945) return null;
        if (zone == Tool.Industrial && year < 1919) return CreateVictorian(zone, level, seed);     // Edwardian works were still Victorian in form (Art Deco came in the mid-1920s)

        var b = new Builder();
        const float below = -1.5f;
        Vector3 F = Vector3.forward, Rt = Vector3.right, Bk = Vector3.back;
        float W = CurrentAligned ? 3.96f : 3.4f, D = 3.0f;
        string name;
        bool edwardian = year < 1919, interwar = year >= 1919 && year < 1945, postwar = year >= 1945 && era == Eras.Twentieth, modern = era >= Eras.Modern;
        int wallMat = 0;      // 0 red brick, 1 buff brick, 2 render
        bool tileRoof = true, solar = false;
        float ridge;

        if (zone == Tool.Industrial)
        {
            // an interwar factory: a white Art Deco office front with a stepped centre, a long brick works behind
            b.Box(new Vector3(-W, below, -D), new Vector3(W, 5.2f, D - 1.4f), 0, -1);
            b.Box(new Vector3(-W, below, D - 1.4f), new Vector3(W, 6.2f, D), 5, 5);
            b.Box(new Vector3(-1.2f, 6.2f, D - 1.4f), new Vector3(1.2f, 7.6f, D), 5, 5);
            for (float x = -W + 1.0f; x < W - 0.5f; x += 1.7f) if (Mathf.Abs(x) > 1.3f) ModernWindow(b, new Vector3(x, 2.0f, D), F, Rt, 0.65f, 0.7f, true, worn);
            for (float x = -W + 1.0f; x < W - 0.5f; x += 1.7f) ModernWindow(b, new Vector3(x, 4.6f, D), F, Rt, 0.65f, 0.6f, true, worn);
            SlabBox(b, new Vector3(0f, 1.3f, D), F, Rt, 0.9f, 1.3f, -0.02f, 0.05f, 6);
            SlabBox(b, new Vector3(0f, 3.2f, D), F, Rt, 1.0f, 0.06f, 0f, 0.6f, 2);                                // canopy
            for (int k = 0; k < 3; k++) b.Box(new Vector3(-W, 5.2f, -D + k * 1.4f), new Vector3(W, 5.2f + 1.2f, -D + k * 1.4f + 0.12f), 3, 1);   // north lights
            ridge = 7.6f; tileRoof = false; wallMat = 0;
            name = "Interwar factory";
        }
        else if (com)
        {
            // a shopping parade: shopfront below, flats above; Edwardian faience, interwar Deco, post-war flat roof and canopy
            int floors = postwar || modern ? 2 : 3;
            float fh = 3.0f, h = floors * fh;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), postwar || modern ? 0 : 0, -1);
            SlabBox(b, F * D + Rt * (-0.6f) + Vector3.up * 1.5f, F, Rt, W - 1.4f, 1.15f, 0f, 0.03f, worn ? 8 : 3);
            SlabBox(b, F * D + Rt * (W - 0.8f) + Vector3.up * 1.15f, F, Rt, 0.45f, 1.15f, -0.2f, -0.15f, 6);
            SlabBox(b, F * D + Vector3.up * 0.2f, F, Rt, W, 0.2f, 0f, 0.06f, edwardian ? 7 : 2);
            SlabBox(b, F * D + Vector3.up * 3.0f, F, Rt, W, 0.3f, 0f, 0.12f, 6);                                  // fascia
            if (postwar || modern) SlabBox(b, F * D + Vector3.up * 2.75f, F, Rt, W, 0.06f, 0f, 1.2f, 2);        // canopy
            for (int f = 1; f < floors; f++)
                foreach (float x in new[] { -W * 0.5f, W * 0.5f })
                    if (edwardian) VicSash(b, r, F * D + Rt * x + Vector3.up * (f * fh + 1.5f), F, Rt, 0.55f, 0.8f, false, 2, worn);
                    else ModernWindow(b, F * D + Rt * x + Vector3.up * (f * fh + 1.5f), F, Rt, interwar ? 0.9f : 1.1f, 0.65f, interwar, worn);
            if (postwar || modern) { b.Box(new Vector3(-W - 0.1f, h, -D - 0.1f), new Vector3(W + 0.1f, h + 0.4f, D + 0.1f), 2, 1); ridge = h + 0.4f; tileRoof = false; }
            else if (interwar) { b.Box(new Vector3(-W, h, D - 0.3f), new Vector3(W, h + 0.9f, D), 5, 2); TerraceRoof(b, W, -D, D - 0.3f, h, 1.8f, 0f, 0); ridge = h + 1.8f; }
            else { TerraceRoof(b, W, -D, D, h, 2.4f, 0.3f, 0); ridge = h + 2.4f; Stack(b, W - 0.3f, 0f, h, ridge + 0.7f, 0.3f, 0.45f, 3); }
            wallMat = interwar ? 2 : postwar ? 1 : 0;
            name = edwardian ? "Edwardian shop" : interwar ? "Shopping parade" : postwar ? "Post-war shops" : "Shop";
        }
        else if (modern)
        {
            if (level <= 2)
            {
                // a new-build estate house: gable to the street, a canopy over the door, white uPVC windows; a garage on some
                float w = CurrentAligned ? 3.6f : 3.1f, d = 3.0f, h = 5.4f;
                wallMat = r.NextDouble() < 0.55 ? 1 : 0;
                b.Box(new Vector3(-w, below, -d), new Vector3(w, h, d), 0, -1);
                b.Box(new Vector3(-w - 0.03f, below, -d - 0.03f), new Vector3(w + 0.03f, 0.35f, d + 0.03f), 2, 2);
                if (r.NextDouble() < 0.4) SlabBox(b, F * d + Rt * (w * 0.4f) + Vector3.up * (h * 0.5f + 1.4f), F, Rt, w * 0.6f, h * 0.25f, 0f, 0.03f, 5);   // a rendered panel
                RoofZ(b, w, -d, d, h, w * 0.75f, 0.3f, 0);
                ridge = h + w * 0.75f;
                ModernWindow(b, F * d + Rt * (-w * 0.45f) + Vector3.up * 1.3f, F, Rt, 0.75f, 0.6f, false, worn);
                ModernWindow(b, F * d + Rt * (-w * 0.45f) + Vector3.up * 4.0f, F, Rt, 0.6f, 0.55f, false, worn);
                ModernWindow(b, F * d + Rt * (w * 0.5f) + Vector3.up * 4.0f, F, Rt, 0.45f, 0.5f, false, worn);
                SlabBox(b, F * d + Rt * (w * 0.5f) + Vector3.up * 1.05f, F, Rt, 0.45f, 1.05f, -0.02f, 0.04f, 6);
                SlabBox(b, F * d + Rt * (w * 0.5f) + Vector3.up * 2.35f, F, Rt, 0.7f, 0.05f, 0f, 0.7f, 1);           // door canopy
                solar = year >= 2010 && r.NextDouble() < 0.45;
                if (solar) for (int k = 0; k < 3; k++) { Vector3 c0 = new Vector3(w * 0.5f, h + w * 0.375f, -d + 0.8f + k * 1.4f); b.Box(c0 + new Vector3(-0.8f, -0.05f, -0.6f), c0 + new Vector3(0.8f, 0.08f, 0.6f), 8, 8); }
                name = "New-build house";
            }
            else
            {
                // an apartment block: brick lower floors, grey cladding above, glass balconies, a flat roof
                int floors = 4 + r.Next(2); float fh = 3.0f, h = floors * fh;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
                b.Box(new Vector3(-W - 0.02f, fh * 2f, -D - 0.02f), new Vector3(W + 0.02f, h, D + 0.02f), 7, -1);
                for (int f = 0; f < floors; f++)
                    foreach (float x in new[] { -W * 0.55f, W * 0.55f })
                    {
                        ModernWindow(b, F * D + Rt * x + Vector3.up * (f * fh + 1.5f), F, Rt, 1.1f, 0.95f, false, worn);
                        if (f > 0)
                        {
                            SlabBox(b, F * D + Rt * x + Vector3.up * (f * fh + 0.1f), F, Rt, 1.3f, 0.08f, 0f, 1.0f, 2);
                            SlabBox(b, F * D + Rt * x + Vector3.up * (f * fh + 0.65f) + F * 0.95f, F, Rt, 1.3f, 0.5f, 0f, 0.03f, 3);   // glass balustrade
                        }
                    }
                SlabBox(b, F * D + Vector3.up * 1.2f, F, Rt, 0.6f, 1.2f, -0.02f, 0.05f, 6);
                b.Box(new Vector3(-W - 0.1f, h, -D - 0.1f), new Vector3(W + 0.1f, h + 0.5f, D + 0.1f), 2, 1);
                ridge = h + 0.5f; tileRoof = false; wallMat = r.NextDouble() < 0.5 ? 1 : 0;
                solar = year >= 2010;
                if (solar) for (int k = 0; k < 4; k++) b.Box(new Vector3(-W + 0.8f + k * 1.7f, h + 0.5f, -1.5f), new Vector3(-W + 2.2f + k * 1.7f, h + 0.75f, 1.5f), 8, 8);
                name = "Apartments";
            }
        }
        else if (edwardian)
        {
            // an Edwardian house: red brick, a square two-storey bay under a half-timbered gable, a white timber porch
            float h = 5.8f; wallMat = 0;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
            float bx = -W * 0.45f;
            b.Box(new Vector3(bx - 1.3f, below, D), new Vector3(bx + 1.3f, h, D + 0.6f), 0, -1);
            for (int f = 0; f < 2; f++) VicSash(b, r, new Vector3(bx, 1.5f + f * 2.9f, D + 0.6f), F, Rt, 0.95f, 0.75f, false, 2, worn);
            b.Box(new Vector3(bx - 1.45f, h - 0.05f, D - 1.2f), new Vector3(bx + 1.45f, h + 0.8f, D + 0.6f), 5, -1);
            Prism(b, new Vector3(bx, h + 0.8f, D + 0.6f), F, Rt, 1.45f, 1.7f, -1.8f, 0.02f, 5);
            Frame(b, new Vector3(bx, h, D + 0.62f), F, Rt, 1.3f, 1.4f, 0.4f, false, false, 8);                     // mock timbering
            b.Quad(new Vector3(bx - 1.65f, h + 0.65f, D + 0.8f), new Vector3(bx, h + 2.55f, D + 0.8f), new Vector3(bx, h + 2.55f, D - 1.4f), new Vector3(bx - 1.65f, h + 0.65f, D - 1.4f), new Vector3(-1f, 1f, 0f), 1);
            b.Quad(new Vector3(bx + 1.65f, h + 0.65f, D - 1.4f), new Vector3(bx, h + 2.55f, D - 1.4f), new Vector3(bx, h + 2.55f, D + 0.8f), new Vector3(bx + 1.65f, h + 0.65f, D + 0.8f), new Vector3(1f, 1f, 0f), 1);
            VicDoor(b, F * D, F, Rt, W * 0.55f, false);
            b.Box(new Vector3(W * 0.55f - 0.9f, 2.6f, D), new Vector3(W * 0.55f + 0.9f, 2.75f, D + 1.1f), 4, 1);       // porch roof
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(W * 0.55f + s * 0.8f - 0.06f, 0f, D + 0.95f), new Vector3(W * 0.55f + s * 0.8f + 0.06f, 2.6f, D + 1.07f), 4, 4);
            VicSash(b, r, F * D + Rt * (W * 0.55f) + Vector3.up * 4.4f, F, Rt, 0.45f, 0.65f, false, 2, worn);
            TerraceRoof(b, W, -D, D, h, 2.8f, 0.35f, 0);
            ridge = h + 2.8f;
            foreach (int s in new[] { -1, 1 }) Stack(b, s * (W - 0.3f), 0f, h, ridge + 0.9f, 0.3f, 0.5f, 2);
            name = "Edwardian house";
        }
        else if (interwar)
        {
            bool deco = level == 3 && r.NextDouble() < 0.5;
            bool council = level == 1 && r.NextDouble() < 0.5;
            if (deco)
            {
                // a white Art Deco "sun-trap" house: flat roof, a curved corner of glass, horizontal metal windows
                float h = 5.8f; wallMat = 2; tileRoof = false;
                b.Box(new Vector3(-W, below, -D), new Vector3(W - 1.2f, h, D), 0, -1);
                b.Cyl(new Vector3(W - 1.2f, 0f, D - 1.2f), 1.2f, below, h, 12, 0, 2);
                b.Box(new Vector3(W - 1.2f, below, -D), new Vector3(W, h, D - 1.2f), 0, -1);
                for (int f = 0; f < 2; f++)
                {
                    ModernWindow(b, F * D + Rt * (-W * 0.4f) + Vector3.up * (1.5f + f * 2.9f), F, Rt, 1.3f, 0.6f, true, worn);
                    b.Cyl(new Vector3(W - 1.2f, 0f, D - 1.2f), 1.24f, 1.0f + f * 2.9f, 2.0f + f * 2.9f, 12, worn ? 8 : 3, -1);
                }
                b.Box(new Vector3(-W - 0.1f, h, -D - 0.1f), new Vector3(W + 0.1f, h + 0.3f, D + 0.1f), 2, 2);
                SlabBox(b, F * D + Rt * (-0.2f) + Vector3.up * 1.1f, F, Rt, 0.45f, 1.1f, -0.02f, 0.04f, 6);
                SlabBox(b, F * D + Rt * (-0.2f) + Vector3.up * 2.4f, F, Rt, 0.9f, 0.06f, 0f, 0.8f, 2);
                ridge = h + 0.3f;
                name = "Art Deco house";
            }
            else
            {
                // a pair of semi-detached houses (or plain council cottages): hipped tiled roof, mirrored doors at the sides;
                // the private semis have two-storey bays under mock-Tudor gables and pebbledash above
                float h = 5.6f; wallMat = council ? 0 : 0;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
                if (!council) SlabBox(b, F * D + Vector3.up * (h * 0.75f), F, Rt, W, h * 0.25f, 0f, 0.03f, 5);   // pebbledash upper storey
                foreach (int s in new[] { -1, 1 })
                {
                    float cx = s * W * 0.5f;
                    if (!council)
                    {
                        CantedBay(b, r, cx - s * 0.2f, D, 1.0f, 0.6f, 0.8f, 2.4f, worn);
                        CantedBay(b, r, cx - s * 0.2f, D, 1.0f, 0.6f, 3.5f, 5.0f, worn);
                        b.Box(new Vector3(cx - s * 0.2f - 1.15f, h - 0.1f, D - 0.6f), new Vector3(cx - s * 0.2f + 1.15f, h + 0.7f, D + 0.65f), 5, -1);
                        Prism(b, new Vector3(cx - s * 0.2f, h + 0.7f, D + 0.65f), F, Rt, 1.15f, 1.3f, -1.25f, 0.02f, 5);
                        Frame(b, new Vector3(cx - s * 0.2f, h, D + 0.67f), F, Rt, 1.0f, 1.1f, 0.35f, false, false, 8);
                    }
                    else
                    {
                        ModernWindow(b, F * D + Rt * (cx - s * 0.3f) + Vector3.up * 1.5f, F, Rt, 0.75f, 0.7f, true, worn);
                        ModernWindow(b, F * D + Rt * (cx - s * 0.3f) + Vector3.up * 4.2f, F, Rt, 0.7f, 0.6f, true, worn);
                    }
                    float dx = s * (W - 0.6f);
                    SlabBox(b, F * D + Rt * dx + Vector3.up * 1.05f, F, Rt, 0.42f, 1.05f, -0.02f, 0.04f, 6);
                    HalfDisc(b, F * D + Rt * dx + Vector3.up * 2.1f, F, Rt, 0.55f, 0.03f, 2, 8);
                    ModernWindow(b, F * D + Rt * dx + Vector3.up * 4.2f, F, Rt, 0.3f, 0.45f, true, worn);
                }
                Hip(b, -W, W, -D, D, h, 2.6f, 0.35f);
                ridge = h + 2.6f;
                Stack(b, 0f, -0.6f, h, ridge + 0.8f, 0.35f, 0.5f, 4);
                name = council ? "Council cottages" : "Semi-detached pair";
            }
        }
        else
        {
            // post-war: prefab bungalows (to 1950), brick council semis, timber-clad terraces, deck-access flats, tower blocks
            if (level == 1 && year < 1951)
            {
                float h = 2.7f; wallMat = 2; tileRoof = false;
                b.Box(new Vector3(-W + 0.4f, below, -D + 0.5f), new Vector3(W - 0.4f, h, D - 0.5f), 0, -1);
                for (float x = -W + 1.4f; x < W - 0.4f; x += 1.0f) SlabBox(b, F * (D - 0.5f) + Rt * x + Vector3.up * (h * 0.5f), F, Rt, 0.02f, h * 0.5f, 0f, 0.03f, 2);   // panel joints
                b.Box(new Vector3(-W + 0.3f, h, -D + 0.4f), new Vector3(W - 0.3f, h + 0.25f, D - 0.4f), 2, 1);
                ModernWindow(b, F * (D - 0.5f) + Rt * (-1.2f) + Vector3.up * 1.4f, F, Rt, 0.8f, 0.55f, true, worn);
                SlabBox(b, F * (D - 0.5f) + Rt * 1.3f + Vector3.up * 1.0f, F, Rt, 0.4f, 1.0f, -0.02f, 0.04f, 6);
                ridge = h + 0.25f;
                name = "Prefab bungalow";
            }
            else if (level == 3 && r.NextDouble() < 0.2 && year >= 1956 && year < 1975)
            {
                // a concrete point block of ten storeys
                int floors = 10; float fh = 2.8f, h = floors * fh; wallMat = 2; tileRoof = false;
                b.Box(new Vector3(-W + 0.2f, below, -D + 0.2f), new Vector3(W - 0.2f, h, D - 0.2f), 2, -1);
                for (int f = 0; f < floors; f++)
                {
                    SlabBox(b, F * (D - 0.2f) + Vector3.up * (f * fh + 0.1f), F, Rt, W - 0.2f, 0.1f, 0f, 0.05f, 2);
                    foreach (float x in new[] { -W * 0.45f, W * 0.45f }) ModernWindow(b, F * (D - 0.2f) + Rt * x + Vector3.up * (f * fh + 1.5f), F, Rt, 1.1f, 0.7f, false, worn);
                }
                b.Box(new Vector3(-1f, h, -1f), new Vector3(1f, h + 2f, 1f), 2, 2);                                  // lift motor room
                ridge = h + 2f;
                name = "Tower block";
            }
            else if (level == 3)
            {
                // deck-access flats: four storeys, open access balconies along the front, a flat roof
                int floors = 4; float fh = 2.8f, h = floors * fh; wallMat = 1; tileRoof = false;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D - 1.0f), 0, -1);
                for (int f = 1; f < floors; f++)
                {
                    SlabBox(b, F * (D - 1.0f) + Vector3.up * (f * fh), F, Rt, W, 0.12f, 0f, 1.0f, 2);
                    SlabBox(b, F * (D - 1.0f) + Vector3.up * (f * fh + 0.55f) + F * 0.95f, F, Rt, W, 0.45f, 0f, 0.05f, 2);
                }
                for (int f = 0; f < floors; f++)
                    foreach (float x in new[] { -W * 0.55f, W * 0.55f }) ModernWindow(b, F * (D - 1.0f) + Rt * x + Vector3.up * (f * fh + 1.4f), F, Rt, 0.9f, 0.65f, false, worn);
                b.Box(new Vector3(-W - 0.1f, h, -D - 0.1f), new Vector3(W + 0.1f, h + 0.35f, D - 0.9f), 2, 1);
                ridge = h + 0.35f;
                name = "Deck-access flats";
            }
            else
            {
                // brick council semis (1950s) or timber-clad terraces (1960s-70s): shallow roofs, wide windows, flat porch canopies
                float h = 5.4f; bool clad = year >= 1960 && r.NextDouble() < 0.5; wallMat = clad ? 1 : 0;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
                if (clad) SlabBox(b, F * D + Vector3.up * (h * 0.72f), F, Rt, W, h * 0.26f, 0f, 0.04f, 7);
                foreach (int s in new[] { -1, 1 })
                {
                    float cx = s * W * 0.5f;
                    ModernWindow(b, F * D + Rt * (cx - s * 0.3f) + Vector3.up * 1.4f, F, Rt, 1.1f, 0.65f, false, worn);
                    ModernWindow(b, F * D + Rt * (cx - s * 0.3f) + Vector3.up * 4.0f, F, Rt, 1.1f, 0.55f, false, worn);
                    SlabBox(b, F * D + Rt * (s * (W - 0.55f)) + Vector3.up * 1.05f, F, Rt, 0.42f, 1.05f, -0.02f, 0.04f, 6);
                    SlabBox(b, F * D + Rt * (s * (W - 0.55f)) + Vector3.up * 2.3f, F, Rt, 0.7f, 0.05f, 0f, 0.8f, 2);
                }
                TerraceRoof(b, W, -D, D, h, 1.5f, 0.35f, 0);
                ridge = h + 1.5f;
                Stack(b, 0f, 0f, h, ridge + 0.6f, 0.3f, 0.4f, 2);
                name = clad ? "Clad terrace" : "Council semis";
            }
        }

        var wall = wallMat == 1 ? geoStock : wallMat == 2 ? geoPlaster : viBrick;
        var go = MakeLod(name, b, new[] { wall, tileRoof ? geoTile : moConcrete, moConcrete, ownGlass, ownFrame, geoPlaster, ownAccent, wallMat == 1 && modern ? moConcrete : eaOak, ownGlassDark }, out MeshRenderer mr, out MeshRenderer far);
        Color wallC = wallMat == 1 ? new Color(1.25f, 1.12f, 0.92f) : wallMat == 2 ? new Color(1.0f, 0.99f, 0.96f) : new Color(1.3f, 1.08f, 0.98f);
        SetPart(mr, 0, wallC * (worn ? 0.8f : 1f));
        SetPart(mr, 1, tileRoof ? (interwar || edwardian ? new Color(0.82f, 0.74f, 0.7f) : new Color(0.55f, 0.55f, 0.56f)) : new Color(0.62f, 0.62f, 0.62f));
        SetPart(mr, 2, new Color(1.0f, 1.0f, 1.0f));
        SetPart(mr, 3, new Color(0.24f, 0.29f, 0.35f));
        SetPart(mr, 4, interwar ? new Color(0.12f, 0.12f, 0.13f) : new Color(0.95f, 0.95f, 0.94f));                // Crittall black, or white
        SetPart(mr, 5, edwardian ? new Color(1.0f, 0.97f, 0.9f) : new Color(0.92f, 0.9f, 0.84f));
        SetPart(mr, 6, new[] { new Color(0.1f, 0.24f, 0.16f), new Color(0.6f, 0.12f, 0.1f), new Color(0.1f, 0.14f, 0.32f), new Color(0.95f, 0.95f, 0.94f) }[r.Next(4)]);
        SetPart(mr, 7, modern && year < 2050 ? new Color(0.5f, 0.52f, 0.55f) : new Color(1.3f, 1.15f, 0.95f));      // grey cladding, or timber boards (and engineered timber from 2050)
        SetPart(mr, 8, solar ? new Color(0.08f, 0.1f, 0.16f) : new Color(0.16f, 0.19f, 0.23f));
        CopyColours(mr, far);
        if (com)
        {
            string trade = kind == Goods.Supermarket ? "GROCER" : kind == Goods.Cafe ? "CAFE" : kind == Goods.Bakery ? "BAKER" : kind == Goods.Pub ? "THE CROWN" : kind == Goods.Petrol ? "MOTOR GARAGE" : kind == Goods.Office ? "BANK" : Pick(r, "DRAPER", "CHEMIST", "NEWSAGENT", "HARDWARE", "BUTCHER", "GREENGROCER", "SHOES");
            Sign(go, Surnames[Mathf.Abs(seed / 7) % Surnames.Length] + "  " + trade, new Vector3(0f, 3.0f, D + 0.14f), 2f * W - 0.6f, 0.4f, new Color(0.15f, 0.2f, 0.3f), Color.white, 0f, false);
        }
        return go;
    }
}
