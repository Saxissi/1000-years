using UnityEngine;

/// <summary>
/// English Georgian buildings (1714-1836), from the research in docs/research/04_GEORGIAN.md:
/// working-class brick cottages, three-bay town houses with sash windows, fanlit doors and parapets, five-bay
/// merchants' houses with quoins and hipped roofs, stucco "prestige" houses, shops with bow windows, coaching inns
/// with a carriage arch, and brick warehouses. A house given a Georgian front in a renovation keeps its older body
/// and steep roof behind the new front (refronting), as many market-town houses did.
///
/// Fronts face +Z. Side walls are plain party walls, so houses on a straight street join into terraces.
/// Mesh parts: 0 brick, 1 roof, 2 stone, 3 lit glass, 4 white paint, 5 stucco / plaster, 6 door and fascia paint,
/// 7 black iron / old timber, 8 dark glass.
/// </summary>
public static partial class BuildingFactory
{
    /// <summary>Set by the zone system: the lot faces a straight, grid-aligned street (terrace houses fill the frontage).</summary>
    public static bool CurrentAligned;
    /// <summary>Set by the zone system: the era of an older structure kept behind a new front (-1 = none).</summary>
    public static int CurrentCore = -1;
    /// <summary>Set by the zone system: the building's condition (0-100); neglected buildings look worn.</summary>
    public static int CurrentCondition = 100;

    static Material geoBrick, geoStock, geoTile, geoAshlar, geoPlaster;

    /// <summary>A photo material if its textures are present, otherwise the fallback. tile: repeats per 3 m.</summary>
    static Material PbrOr(string set, Vector2 tile, Material fallback)
    {
        return Tex("PBR/" + set + "_BaseColor") != null ? Pbr(set, tile, 1f) : fallback;
    }

    static void GeoInit()
    {
        OwnInit();
        if (geoBrick != null) return;
        // tiling from the photos' real sizes: handmade brick ~0.9 m a tile, ashlar ~1.8 m, plain clay tiles ~1.3 m
        geoStock = PbrOr("RedBrick", new Vector2(2.5f, 2.5f), ownBrick);                 // tinted for yellow London stock
        geoBrick = PbrOr("BrickHand", new Vector2(3.3f, 3.3f), geoStock);
        geoTile = PbrOr("ClayTile", new Vector2(2.3f, 2.3f), ownSlate);
        geoAshlar = PbrOr("Ashlar", new Vector2(1.7f, 1.7f), ownTrim);
        geoPlaster = PbrOr("Plaster", new Vector2(1.0f, 1.0f), ownPlaster);
    }

    // ---------------- shared parts ----------------

    /// <summary>A triangular prism standing on a base line (pediments): base along t, apex up, from depth d0 to d1 along n.</summary>
    static void Prism(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float rise, float d0, float d1, int part)
    {
        Vector3 l0 = c - t * hw + n * d0, r0 = c + t * hw + n * d0, a0 = c + Vector3.up * rise + n * d0;
        Vector3 l1 = c - t * hw + n * d1, r1 = c + t * hw + n * d1, a1 = c + Vector3.up * rise + n * d1;
        b.Tri(l1, r1, a1, n, part);
        b.Tri(l0, a0, r0, -n, part);
        b.Quad(l0, l1, a1, a0, (-t * rise + Vector3.up * hw).normalized, part);
        b.Quad(r1, r0, a0, a1, (t * rise + Vector3.up * hw).normalized, part);
    }

    /// <summary>A flat half-disc on a wall (fanlights, arch heads), at depth d in front of the point c.</summary>
    static void HalfDisc(Builder b, Vector3 c, Vector3 n, Vector3 t, float rad, float d, int part, int seg = 8)
    {
        Vector3 o = c + n * d;
        for (int i = 0; i < seg; i++)
        {
            float a0 = Mathf.PI * i / seg, a1 = Mathf.PI * (i + 1) / seg;
            Vector3 p0 = o + t * (Mathf.Cos(a0) * rad) + Vector3.up * (Mathf.Sin(a0) * rad);
            Vector3 p1 = o + t * (Mathf.Cos(a1) * rad) + Vector3.up * (Mathf.Sin(a1) * rad);
            b.Tri(o, p0, p1, n, part);
        }
    }

    /// <summary>A hipped roof over x0..x1, z0..z1 at height y (ridge along X), with an overhang.</summary>
    static void Hip(Builder b, float x0, float x1, float z0, float z1, float y, float rise, float o, float endInset = -1f)
    {
        float midZ = (z0 + z1) * 0.5f, half = (z1 - z0) * 0.5f;
        // endInset: how far the ridge stops short of the end walls; less than half the depth gives steeper hipped ends
        float inset = Mathf.Min(endInset >= 0f ? endInset : half, (x1 - x0) * 0.5f - 0.05f);
        float drop = o * rise / half, e = y - drop, top = y + rise;
        Vector3 A = new Vector3(x0 - o, e, z0 - o), B = new Vector3(x1 + o, e, z0 - o), C = new Vector3(x1 + o, e, z1 + o), D = new Vector3(x0 - o, e, z1 + o);
        Vector3 R0 = new Vector3(x0 + inset, top, midZ), R1 = new Vector3(x1 - inset, top, midZ);
        if (b.sag > 0.01f && R1.x - R0.x > 1f)
        {
            // an old roof settles: the ridge dips between the hips, the eaves stay straight
            Vector3 M = (R0 + R1) * 0.5f + Vector3.down * b.sag, E0 = (A + B) * 0.5f, E1 = (C + D) * 0.5f;
            b.Quad(A, E0, M, R0, new Vector3(0f, half, -rise), 1);
            b.Quad(E0, B, R1, M, new Vector3(0f, half, -rise), 1);
            b.Quad(C, E1, M, R1, new Vector3(0f, half, rise), 1);
            b.Quad(E1, D, R0, M, new Vector3(0f, half, rise), 1);
        }
        else
        {
            b.Quad(A, B, R1, R0, new Vector3(0f, half, -rise), 1);
            b.Quad(C, D, R0, R1, new Vector3(0f, half, rise), 1);
        }
        b.Tri(D, A, R0, new Vector3(-rise, half, 0f), 1);
        b.Tri(B, C, R1, new Vector3(rise, half, 0f), 1);
    }

    /// <summary>A pitched roof whose ridge runs along X, ending flush with the party walls at x = +-W, with eaves front and back.</summary>
    static void TerraceRoof(Builder b, float W, float z0, float z1, float y, float rise, float eaves, int gablePart)
    {
        float midZ = (z0 + z1) * 0.5f, half = (z1 - z0) * 0.5f, top = y + rise, drop = eaves * rise / half;
        if (b.sag > 0.01f)
        {
            float ym = top - b.sag;
            b.Quad(new Vector3(-W, y - drop, z0 - eaves), new Vector3(0f, y - drop, z0 - eaves), new Vector3(0f, ym, midZ), new Vector3(-W, top, midZ), new Vector3(0f, half, -rise), 1);
            b.Quad(new Vector3(0f, y - drop, z0 - eaves), new Vector3(W, y - drop, z0 - eaves), new Vector3(W, top, midZ), new Vector3(0f, ym, midZ), new Vector3(0f, half, -rise), 1);
            b.Quad(new Vector3(W, y - drop, z1 + eaves), new Vector3(0f, y - drop, z1 + eaves), new Vector3(0f, ym, midZ), new Vector3(W, top, midZ), new Vector3(0f, half, rise), 1);
            b.Quad(new Vector3(0f, y - drop, z1 + eaves), new Vector3(-W, y - drop, z1 + eaves), new Vector3(-W, top, midZ), new Vector3(0f, ym, midZ), new Vector3(0f, half, rise), 1);
        }
        else
        {
            b.Quad(new Vector3(-W, y - drop, z0 - eaves), new Vector3(W, y - drop, z0 - eaves), new Vector3(W, top, midZ), new Vector3(-W, top, midZ), new Vector3(0f, half, -rise), 1);
            b.Quad(new Vector3(W, y - drop, z1 + eaves), new Vector3(-W, y - drop, z1 + eaves), new Vector3(-W, top, midZ), new Vector3(W, top, midZ), new Vector3(0f, half, rise), 1);
        }
        b.Tri(new Vector3(-W, y, z0), new Vector3(-W, y, z1), new Vector3(-W, top, midZ), Vector3.left, gablePart);
        b.Tri(new Vector3(W, y, z1), new Vector3(W, y, z0), new Vector3(W, top, midZ), Vector3.right, gablePart);
    }

    /// <summary>A Georgian sash window: frame, meeting rail, glazing bars (3 panes across), stone sill, and a flat arch
    /// (gauged brick, or stone with a keystone on better houses). c is the centre of the opening on the wall face.</summary>
    static void Sash(Builder b, System.Random r, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, bool stoneHead, bool worn)
    {
        bool wasDetail = b.detail; b.detail = true;
        int glass = worn ? 8 : (r.NextDouble() < 0.45 ? 3 : 8);
        SlabBox(b, c, n, t, hw, hh, -0.02f, 0.02f, glass);
        SlabBox(b, c + Vector3.up * (hh - 0.03f), n, t, hw, 0.03f, 0f, 0.07f, 4);
        SlabBox(b, c - Vector3.up * (hh - 0.03f), n, t, hw, 0.03f, 0f, 0.07f, 4);
        SlabBox(b, c + t * (hw - 0.03f), n, t, 0.03f, hh, 0f, 0.07f, 4);
        SlabBox(b, c - t * (hw - 0.03f), n, t, 0.03f, hh, 0f, 0.07f, 4);
        SlabBox(b, c, n, t, hw, 0.025f, 0f, 0.07f, 4);                                   // meeting rail
        for (int k = -1; k <= 1; k += 2) SlabBox(b, c + t * (k * hw / 3f), n, t, 0.012f, hh, 0f, 0.05f, 4);   // glazing bars
        for (int k = -1; k <= 1; k += 2) SlabBox(b, c + Vector3.up * (k * hh * 0.5f), n, t, hw, 0.012f, 0f, 0.05f, 4);
        SlabBox(b, c - Vector3.up * (hh + 0.05f), n, t, hw + 0.08f, 0.05f, 0f, 0.13f, 2);   // sill
        if (stoneHead)
        {
            SlabBox(b, c + Vector3.up * (hh + 0.13f), n, t, hw + 0.1f, 0.13f, 0f, 0.04f, 2);
            SlabBox(b, c + Vector3.up * (hh + 0.15f), n, t, 0.09f, 0.16f, 0f, 0.07f, 2);   // keystone
        }
        else SlabBox(b, c + Vector3.up * (hh + 0.12f), n, t, hw + 0.08f, 0.12f, 0f, 0.025f, 0);   // gauged brick arch
        b.detail = wasDetail;
    }

    /// <summary>A small casement window (cottages): frame, one upright and one cross bar, a brick head.</summary>
    static void Casement(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, bool worn)
    {
        bool wasDetail = b.detail; b.detail = true;
        SlabBox(b, c, n, t, hw, hh, -0.02f, 0.02f, worn ? 8 : 3);
        SlabBox(b, c + Vector3.up * (hh - 0.03f), n, t, hw, 0.03f, 0f, 0.06f, 4);
        SlabBox(b, c - Vector3.up * (hh - 0.03f), n, t, hw, 0.03f, 0f, 0.06f, 4);
        SlabBox(b, c + t * (hw - 0.03f), n, t, 0.03f, hh, 0f, 0.06f, 4);
        SlabBox(b, c - t * (hw - 0.03f), n, t, 0.03f, hh, 0f, 0.06f, 4);
        SlabBox(b, c, n, t, 0.025f, hh, 0f, 0.06f, 4);
        SlabBox(b, c, n, t, hw, 0.015f, 0f, 0.05f, 4);
        SlabBox(b, c + Vector3.up * (hh + 0.1f), n, t, hw + 0.06f, 0.1f, 0f, 0.025f, 0);    // segmental brick head
        SlabBox(b, c - Vector3.up * (hh + 0.04f), n, t, hw + 0.05f, 0.04f, 0f, 0.08f, 0);   // brick sill
        b.detail = wasDetail;
    }

    /// <summary>A front door. style 0: plank door under a hood; 1: six-panelled door with a fanlight and a plain
    /// surround; 2: pilasters and an entablature; 3: columns and a pediment, with steps. x is the door's centre.</summary>
    static void GDoor(Builder b, Vector3 wall, Vector3 n, Vector3 t, float x, int style)
    {
        float dh = style == 0 ? 1.0f : 1.1f;            // half height of the leaf
        Vector3 c = wall + t * x + Vector3.up * dh;
        SlabBox(b, c, n, t, 0.48f, dh, -0.02f, 0.03f, 6);
        if (style > 0)
        {
            bool wasDetail = b.detail; b.detail = true;
            // raised panels
            for (int row = -1; row <= 1; row++)
                for (int col = -1; col <= 1; col += 2)
                    SlabBox(b, c + t * (col * 0.2f) + Vector3.up * (row * 0.62f), n, t, 0.14f, 0.24f, 0.03f, 0.05f, 6);
            // fanlight over the door, in a semicircle
            Vector3 fc = wall + t * x + Vector3.up * (2 * dh + 0.02f);
            HalfDisc(b, fc, n, t, 0.5f, 0.03f, 3, 8);
            HalfDisc(b, fc, n, t, 0.6f, 0.015f, 4, 8);
            for (int k = -1; k <= 1; k++) SlabBox(b, fc + t * (k * 0.22f) + Vector3.up * 0.2f, n, t, 0.012f, 0.2f, 0.03f, 0.05f, 4);
            b.detail = wasDetail;
        }
        else SlabBox(b, wall + t * x + Vector3.up * (2 * dh + 0.12f), n, t, 0.65f, 0.06f, 0f, 0.3f, 6);   // little timber hood

        float top = 2 * dh + 0.65f;
        if (style == 2 || style == 3)
        {
            foreach (int s in new[] { -1, 1 })
            {
                if (style == 2) SlabBox(b, wall + t * (x + s * 0.72f) + Vector3.up * (top * 0.5f), n, t, 0.1f, top * 0.5f, 0f, 0.1f, 4);
                else b.Cyl(wall + t * (x + s * 0.78f) + n * 0.32f, 0.11f, 0f, top, 8, 4, 4);
            }
            SlabBox(b, wall + t * x + Vector3.up * (top + 0.12f), n, t, 0.95f, 0.12f, 0f, style == 3 ? 0.48f : 0.16f, 4);   // entablature
            if (style == 3) Prism(b, wall + t * x + Vector3.up * (top + 0.24f), n, t, 1.0f, 0.45f, 0f, 0.5f, 4);              // pediment
        }
        // steps up to the door
        int steps = style >= 2 ? 2 : style == 1 ? 1 : 0;
        for (int s = 0; s < steps; s++)
            SlabBox(b, wall + t * x + Vector3.up * (0.08f + s * 0.16f - 0.16f * (steps - 1)), n, t, 0.75f - s * 0.08f, 0.08f, 0f, 0.55f - s * 0.18f, 2);
    }

    /// <summary>A brick chimney stack on a party wall with a stone cap and pots.</summary>
    static void Stack(Builder b, float x, float z, float y0, float y1, float halfX, float halfZ, int pots)
    {
        b.Box(new Vector3(x - halfX, y0, z - halfZ), new Vector3(x + halfX, y1, z + halfZ), 0, 0);
        b.Box(new Vector3(x - halfX - 0.06f, y1, z - halfZ - 0.06f), new Vector3(x + halfX + 0.06f, y1 + 0.12f, z + halfZ + 0.06f), 2, 2);
        for (int i = 0; i < pots; i++)
        {
            float pz = z - halfZ + (i + 0.5f) * (2f * halfZ / pots);
            b.Cyl(new Vector3(x, 0f, pz), 0.11f, y1 + 0.12f, y1 + 0.5f, 6, 0, 0);
        }
    }

    /// <summary>Iron railings in front of a house, from x0 to x1 at distance d from the front wall.</summary>
    static void Railings(Builder b, float x0, float x1, float z, float gapX0 = 1f, float gapX1 = -1f)
    {
        bool wasDetail = b.detail; b.detail = true;
        b.Box(new Vector3(x0, 0.86f, z - 0.02f), new Vector3(x1, 0.9f, z + 0.02f), 7, 7);
        b.Box(new Vector3(x0, 0.12f, z - 0.02f), new Vector3(x1, 0.16f, z + 0.02f), 7, 7);
        b.Box(new Vector3(x0, 0f, z - 0.06f), new Vector3(x1, 0.12f, z + 0.06f), 2, 2);   // stone kerb
        for (float x = x0 + 0.06f; x < x1; x += 0.22f)
        {
            if (x > gapX0 && x < gapX1) continue;
            b.Box(new Vector3(x - 0.012f, 0.12f, z - 0.012f), new Vector3(x + 0.012f, 1.0f, z + 0.012f), 7, 7);
        }
        b.detail = wasDetail;
    }

    /// <summary>Stone quoins up both front corners.</summary>
    static void Quoins(Builder b, float W, float D, float h)
    {
        bool wasDetail = b.detail; b.detail = true;
        int k = 0;
        for (float y = 0.2f; y < h - 0.3f; y += 0.42f, k++)
        {
            float len = k % 2 == 0 ? 0.62f : 0.38f;
            foreach (int s in new[] { -1, 1 })
            {
                float xo = s * W;
                b.Box(new Vector3(Mathf.Min(xo, xo - s * len), y, D - 0.0f), new Vector3(Mathf.Max(xo, xo - s * len), y + 0.36f, D + 0.035f), 2, 2);
            }
        }
        b.detail = wasDetail;
    }

    /// <summary>A projecting bow window (shops): three glazed faces between x-hw and x+hw, from height y0 to y1.</summary>
    static void Bow(Builder b, float x, float D, float hw, float proj, float y0, float y1)
    {
        var p = new[] { new Vector3(x - hw, 0f, D), new Vector3(x - hw * 0.55f, 0f, D + proj), new Vector3(x + hw * 0.55f, 0f, D + proj), new Vector3(x + hw, 0f, D) };
        Vector3 up0 = Vector3.up * y0, up1 = Vector3.up * y1, ub = Vector3.up * 0.25f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = p[i], c = p[i + 1];
            Vector3 nrm = Vector3.Cross(Vector3.up, c - a).normalized;
            if (Vector3.Dot(nrm, Vector3.forward) < 0f) nrm = -nrm;
            b.Quad(a + up0, c + up0, c + up1, a + up1, nrm, 3);                        // glass
            b.Quad(a + ub, c + ub, c + up0, a + up0, nrm, 6);                          // stall riser below
            // glazing bars: two across, one down the middle of each face
            Vector3 off = nrm * 0.015f;
            for (int k = 1; k <= 2; k++)
            {
                Vector3 y = Vector3.up * Mathf.Lerp(y0, y1, k / 3f);
                b.Quad(a + y + off - Vector3.up * 0.015f, c + y + off - Vector3.up * 0.015f, c + y + off + Vector3.up * 0.015f, a + y + off + Vector3.up * 0.015f, nrm, 4);
            }
            Vector3 m = (a + c) * 0.5f + off;
            Vector3 along = (c - a).normalized * 0.015f;
            b.Quad(m - along + up0, m + along + up0, m + along + up1, m - along + up1, nrm, 4);
        }
        // posts at the corners, a cornice and a lead roof
        for (int i = 1; i <= 2; i++) b.Box(p[i] + new Vector3(-0.04f, 0.25f, -0.04f), p[i] + new Vector3(0.04f, y1, 0.04f), 4, 4);
        b.Quad(p[0] + up1, p[1] + up1, p[2] + up1, p[3] + up1, Vector3.up, 1);
        b.Quad(p[0] + up1 + Vector3.up * 0.18f, p[1] + up1 + Vector3.up * 0.18f + Vector3.forward * 0.08f, p[2] + up1 + Vector3.up * 0.18f + Vector3.forward * 0.08f, p[3] + up1 + Vector3.up * 0.18f, Vector3.up, 4);
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = p[i] + up1, c = p[i + 1] + up1;
            Vector3 nrm = Vector3.Cross(Vector3.up, c - a).normalized;
            if (Vector3.Dot(nrm, Vector3.forward) < 0f) nrm = -nrm;
            b.Quad(a, c, c + Vector3.up * 0.18f + nrm * 0.08f, a + Vector3.up * 0.18f + nrm * 0.08f, nrm, 4);
        }
    }

    // ---------------- the buildings ----------------

    // tints over the handmade-brick photo (index 3 is yellow London stock, on the plainer brick texture)
    static readonly Color[] GeoBricks =
    {
        new Color(1.40f, 1.30f, 1.24f),   // red, as the photo (brightened: the photo is dark under the game's light)
        new Color(1.52f, 1.30f, 1.10f),   // orange-red
        new Color(1.20f, 1.10f, 1.05f),   // brown-red
        new Color(1.30f, 1.16f, 0.86f),   // yellow-grey London stock
        new Color(1.34f, 1.20f, 1.06f)    // soft brown
    };
    static readonly Color[] GeoDoors =
    {
        new Color(0.07f, 0.07f, 0.08f), new Color(0.09f, 0.20f, 0.14f), new Color(0.32f, 0.08f, 0.08f),
        new Color(0.09f, 0.12f, 0.24f), new Color(0.24f, 0.15f, 0.09f), new Color(0.85f, 0.84f, 0.80f)
    };
    static readonly string[] Surnames = { "FLETCHER", "MASON", "COOPER", "TURNER", "WEBB", "HARDING", "FOSTER", "CARTER", "LANE", "PALMER", "SHEPHERD", "WARD", "BAILEY", "HAYWARD", "PIKE" };

    /// <summary>The trade written on a Georgian shop's fascia.</summary>
    public static string GeorgianTrade(int kind, int seed)
    {
        var r = new System.Random(seed * 13 + 5);
        switch (kind)
        {
            case Goods.Supermarket: return "GROCER";
            case Goods.Cafe: return "COFFEE HOUSE";
            case Goods.Bakery: return "BAKER";
            case Goods.Petrol: return "COAL MERCHANT";
            case Goods.Office: return Pick(r, "BANK", "ATTORNEY", "LAND AGENT");
            case Goods.Pub: return Pick(r, "THE GEORGE", "THE RED LION", "THE WHITE HART", "THE BELL", "THE SWAN", "THE KING'S ARMS", "THE ANGEL");
            default: return Pick(r, "DRAPER", "IRONMONGER", "BOOKSELLER", "APOTHECARY", "HATTER", "WATCHMAKER", "STATIONER", "SADDLER", "GLOVER");
        }
    }

    static GameObject CreateGeorgian(Tool zone, int level, int seed)
    {
        GeoInit();
        var r = new System.Random(seed * 29 + level * 11 + (int)zone * 7);
        var b = new Builder();
        const float below = -1.5f;
        bool worn = CurrentCondition < 30;
        int dist = CurrentDistrict;
        bool res = zone == Tool.Residential, ind = zone == Tool.Industrial;
        int kind = zone == Tool.Commercial ? Goods.ShopKind(seed) : -1;
        bool inn = kind == Goods.Pub && level >= 2;
        bool shop = zone == Tool.Commercial && !inn;

        // tier: 0 cottage, 1 town house, 2 merchant's house, 3 prestige house
        int tier = ind ? 1 : level == 1 ? 0 : level == 2 ? 1 : 2;
        if (res && tier == 2 && dist == 0 && r.NextDouble() < 0.3) tier = 3;
        if (shop && tier == 0 && r.NextDouble() < 0.5) tier = 1;
        bool refront = CurrentCore >= 0 && CurrentCore < 3 && !ind;     // an older house behind a new front

        // frontage: a terrace house fills its lot along a straight street
        float W = CurrentAligned && !ind ? 3.96f : 3.3f;
        if (tier == 0) W -= CurrentAligned ? 0f : 0.4f;
        const float D = 3.3f;
        Vector3 n = Vector3.forward, t = Vector3.right;
        Vector3 front = n * D;

        // floors and their heights
        float[] fh = tier == 0 ? new[] { 2.5f, 2.3f } : tier == 1 ? new[] { 3.0f, 3.3f, 2.7f } : new[] { 3.2f, 3.5f, 2.9f };
        if (inn) fh = new[] { 3.2f, 3.1f, 2.6f };
        if (ind) fh = new[] { 3.0f, 2.8f, 2.6f };
        if (shop && level == 1) fh = new[] { 3.0f, 2.9f };
        float h = 0f; foreach (var f in fh) h += f;
        int bays = tier >= 2 || inn ? 5 : tier == 0 ? (r.NextDouble() < 0.5 ? 2 : 3) : 3;
        if (ind) bays = 4;
        float span = 2f * W - 0.9f, bay = span / bays;
        float[] bx = new float[bays];
        for (int i = 0; i < bays; i++) bx[i] = -W + 0.45f + bay * (i + 0.5f);

        // roof form
        int roof = tier == 0 ? 0                                   // steep tiled gable
                 : tier == 3 ? 2                                   // parapet with balustrade
                 : tier == 2 ? (r.NextDouble() < 0.6 ? 3 : 2)      // hipped with dormers, or parapet
                 : ind ? 0
                 : (r.NextDouble() < 0.55 ? 2 : 1);                // parapet, or eaves cornice
        if (refront) roof = 2;                                     // the new front rises as a parapet; the old roof stays behind

        // ---- body ----
        if (refront)
        {
            // the old house: plastered timber-framed walls, its steep roof
            b.Box(new Vector3(-W + 0.05f, below, -D), new Vector3(W - 0.05f, h - 0.3f, D - 0.18f), 5, -1);
            for (float x = -W + 0.35f; x < W; x += 0.9f)
                b.Box(new Vector3(x - 0.06f, 0f, -D - 0.03f), new Vector3(x + 0.06f, h - 0.3f, -D), 7, 7);      // studs on the back
            for (float z = -D + 0.3f; z < D - 0.2f; z += 0.9f)
                foreach (int s in new[] { -1, 1 })
                    b.Box(new Vector3(s * (W - 0.05f) - 0.03f, 0f, z - 0.06f), new Vector3(s * (W - 0.05f) + 0.03f, h - 0.3f, z + 0.06f), 7, 7);
            // the new brick front, a little in front of the old wall, rising into a parapet
            b.Box(new Vector3(-W, below, D - 0.2f), new Vector3(W, h + 0.8f, D), 0, 2);
            b.Gable(new Vector3(-W + 0.05f, below, -D), new Vector3(W - 0.05f, h - 0.3f, D - 0.2f), D * 1.15f, 0.25f);
        }
        else
            b.Box(new Vector3(-W, below, -D), new Vector3(W, roof == 2 ? h + 0.8f : h, D), 0, roof == 2 ? 2 : -1);

        // stucco ground floor (Regency) or a whole stucco front on the grandest houses
        bool stuccoFront = tier == 3;
        bool stuccoGround = !stuccoFront && tier >= 1 && !ind && !shop && r.NextDouble() < 0.18;
        if (stuccoFront) SlabBox(b, front + Vector3.up * ((h + 0.8f) * 0.5f), n, t, W, (h + 0.8f) * 0.5f, 0f, 0.03f, 5);
        else if (stuccoGround) SlabBox(b, front + Vector3.up * (fh[0] * 0.5f), n, t, W, fh[0] * 0.5f, 0f, 0.03f, 5);
        if (tier == 3)
            for (float y = 0.35f; y < fh[0]; y += 0.45f) SlabBox(b, front + Vector3.up * y, n, t, W, 0.02f, 0.03f, 0.05f, 2);   // rusticated joints

        // plinth and band course
        SlabBox(b, front + Vector3.up * 0.2f, n, t, W, 0.25f, 0f, 0.06f, 2);
        if (tier >= 1 && !ind) SlabBox(b, front + Vector3.up * (fh[0] + 0.06f), n, t, W, 0.07f, 0f, 0.07f, 2);
        if (tier == 2 && !refront && r.NextDouble() < 0.7) Quoins(b, W, D, h);

        // ---- front: ground floor ----
        int doorBay = bays / 2;
        if (tier == 1 && bays == 3 && res && r.NextDouble() < 0.5) doorBay = 0;            // door to one side
        if (tier == 0 && bays == 2) doorBay = r.NextDouble() < 0.5 ? 0 : 1;
        int doorStyle = tier == 0 ? (r.NextDouble() < 0.6 ? 0 : 1) : tier == 1 ? (r.NextDouble() < 0.55 ? 1 : 2) : 3;
        if (tier == 3) doorStyle = 3;

        bool bow = false;
        if (shop)
        {
            // shopfront: pilasters, fascia, cornice; bow windows either side of the door, or one flat multi-pane window
            float sh = 2.75f;
            bow = r.NextDouble() < 0.55;
            SlabBox(b, front + Vector3.up * (sh * 0.5f), n, t, W - 0.05f, sh * 0.5f, 0f, 0.05f, 6);                 // timber shopfront
            foreach (int s in new[] { -1, 1 }) SlabBox(b, front + t * (s * (W - 0.2f)) + Vector3.up * (sh * 0.5f), n, t, 0.16f, sh * 0.5f, 0f, 0.14f, 4);   // pilasters
            SlabBox(b, front + Vector3.up * (sh + 0.22f), n, t, W - 0.05f, 0.22f, 0f, 0.12f, 6);                 // fascia
            SlabBox(b, front + Vector3.up * (sh + 0.5f), n, t, W + 0.02f, 0.06f, 0f, 0.24f, 4);                  // cornice
            float doorX = 0f;
            SlabBox(b, front + t * doorX + Vector3.up * 1.1f, n, t, 0.45f, 1.1f, 0.05f, 0.08f, 6);
            SlabBox(b, front + t * doorX + Vector3.up * 1.75f, n, t, 0.3f, 0.3f, 0.08f, 0.1f, 3);                // glazed upper door
            if (bow)
            {
                float bw = (W - 0.85f) * 0.5f;
                Bow(b, -0.6f - bw, D + 0.05f, bw, 0.5f, 0.75f, 2.45f);
                Bow(b, 0.6f + bw, D + 0.05f, bw, 0.5f, 0.75f, 2.45f);
            }
            else
                foreach (int s in new[] { -1, 1 })
                {
                    float cx = s * (W * 0.5f + 0.28f), hwW = W * 0.5f - 0.6f;
                    SlabBox(b, front + t * cx + Vector3.up * 1.6f, n, t, hwW, 0.85f, 0.05f, 0.08f, worn ? 8 : 3);
                    for (int k = -2; k <= 2; k++) SlabBox(b, front + t * (cx + k * hwW / 2.5f) + Vector3.up * 1.6f, n, t, 0.015f, 0.85f, 0.08f, 0.1f, 4);
                    for (int k = -1; k <= 1; k++) SlabBox(b, front + t * cx + Vector3.up * (1.6f + k * 0.42f), n, t, hwW, 0.015f, 0.08f, 0.1f, 4);
                }
        }
        else if (inn)
        {
            // carriage arch through the middle bay into the yard, the inn door beside it
            float ax = bx[doorBay];
            SlabBox(b, front + t * ax + Vector3.up * 1.35f, n, t, 1.25f, 1.35f, 0.01f, 0.02f, 7);
            HalfDisc(b, front + t * ax + Vector3.up * 2.7f, n, t, 1.25f, 0.02f, 7, 10);
            HalfDisc(b, front + t * ax + Vector3.up * 2.7f, n, t, 1.5f, 0.01f, 2, 10);
            foreach (int s in new[] { -1, 1 }) SlabBox(b, front + t * (ax + s * 1.38f) + Vector3.up * 1.35f, n, t, 0.13f, 1.35f, 0f, 0.06f, 2);
            GDoor(b, front, n, t, bx[doorBay + 1], 1);
            Sash(b, r, front + t * bx[0] + Vector3.up * 1.6f, n, t, bay * 0.3f, 0.85f, false, worn);
            Sash(b, r, front + t * bx[bays - 1] + Vector3.up * 1.6f, n, t, bay * 0.3f, 0.85f, false, worn);
            // hanging sign on an iron bracket
            b.Box(new Vector3(bx[0] - 0.05f, fh[0] + 0.55f, D), new Vector3(bx[0] + 0.05f, fh[0] + 0.62f, D + 1.25f), 7, 7);
            b.Box(new Vector3(bx[0] - 0.03f, fh[0] - 0.35f, D + 0.45f), new Vector3(bx[0] + 0.03f, fh[0] + 0.52f, D + 1.15f), 6, 6);
        }
        else if (ind)
        {
            // warehouse: loading doors stacked in the middle, small-paned windows either side
            for (int f = 0; f < fh.Length; f++)
            {
                float y0 = 0f; for (int k = 0; k < f; k++) y0 += fh[k];
                SlabBox(b, front + Vector3.up * (y0 + 1.15f), n, t, 0.62f, 1.1f, 0f, 0.05f, 6);
                for (int i = 0; i < bays; i++)
                {
                    if (Mathf.Abs(bx[i]) < 1.0f) continue;
                    Casement(b, front + t * bx[i] + Vector3.up * (y0 + 1.55f), n, t, 0.42f, 0.55f, worn);
                }
            }
            // hoist beam and its hood at the top
            b.Box(new Vector3(-0.08f, h - 0.4f, D), new Vector3(0.08f, h - 0.25f, D + 1.0f), 6, 6);
            b.Box(new Vector3(-0.9f, h - 0.2f, D), new Vector3(0.9f, h + 0.05f, D + 1.1f), 1, 1);
        }
        else
        {
            for (int i = 0; i < bays; i++)
            {
                if (i == doorBay) { GDoor(b, front, n, t, bx[i], doorStyle); continue; }
                if (tier == 0) Casement(b, front + t * bx[i] + Vector3.up * 1.3f, n, t, 0.42f, 0.5f, worn);
                else Sash(b, r, front + t * bx[i] + Vector3.up * (fh[0] * 0.55f), n, t, Mathf.Min(0.5f, bay * 0.3f), fh[0] * 0.27f, tier >= 2, worn);
            }
        }

        // ---- front: upper floors (windows get shorter with each floor) ----
        if (!ind)
        {
            float y = fh[0];
            for (int f = 1; f < fh.Length; f++)
            {
                for (int i = 0; i < bays; i++)
                {
                    Vector3 c = front + t * bx[i] + Vector3.up * (y + fh[f] * (tier == 0 ? 0.5f : 0.55f));
                    if (tier == 0) Casement(b, c, n, t, 0.4f, 0.45f, worn);
                    else
                    {
                        float hh = fh[f] * (f == 1 ? 0.3f : 0.24f);
                        // the window tax: a few blind windows, bricked up rather than pay
                        if (f == 2 && bays >= 3 && i == bays - 1 && r.NextDouble() < 0.12)
                        {
                            SlabBox(b, c, n, t, Mathf.Min(0.5f, bay * 0.3f), hh, 0f, 0.015f, 0);
                            SlabBox(b, c - Vector3.up * (hh + 0.05f), n, t, Mathf.Min(0.5f, bay * 0.3f) + 0.08f, 0.05f, 0f, 0.13f, 2);
                            continue;
                        }
                        Sash(b, r, c, n, t, Mathf.Min(0.5f, bay * 0.3f), hh, tier >= 2, worn);
                    }
                }
                y += fh[f];
            }
        }

        // a Regency balcony on the first floor of the grandest houses
        if (tier == 3)
        {
            SlabBox(b, front + Vector3.up * (fh[0] + 0.12f), n, t, W - 0.4f, 0.06f, 0f, 0.7f, 2);
            for (float x = -W + 0.45f; x < W - 0.4f; x += 0.2f) b.Box(new Vector3(x - 0.012f, fh[0] + 0.18f, D + 0.62f), new Vector3(x + 0.012f, fh[0] + 1.05f, D + 0.65f), 7, 7);
            b.Box(new Vector3(-W + 0.4f, fh[0] + 1.02f, D + 0.6f), new Vector3(W - 0.4f, fh[0] + 1.07f, D + 0.68f), 7, 7);
        }

        // ---- back: plainer, fewer windows ----
        {
            Vector3 bn = Vector3.back, bt = new Vector3(bn.z, 0f, -bn.x), back = bn * D;
            float y = 0f;
            for (int f = 0; f < fh.Length; f++)
            {
                for (int i = 0; i < bays; i += 2)
                {
                    Vector3 c = back + bt * bx[i] + Vector3.up * (y + fh[f] * 0.55f);
                    if (tier == 0 || ind) Casement(b, c, bn, bt, 0.4f, 0.45f, worn);
                    else Sash(b, r, c, bn, bt, 0.45f, fh[f] * 0.25f, false, worn);
                }
                y += fh[f];
            }
            // a lean-to outshut at the back of cottages and some town houses
            if (!ind && (tier == 0 || r.NextDouble() < 0.4))
            {
                float ox = R(r, -W + 1.4f, W - 1.4f), ow = 1.2f;
                b.Box(new Vector3(ox - ow, below, -D - 1.6f), new Vector3(ox + ow, 2.3f, -D), 0, -1);
                b.Quad(new Vector3(ox - ow - 0.1f, 2.3f, -D - 1.75f), new Vector3(ox + ow + 0.1f, 2.3f, -D - 1.75f), new Vector3(ox + ow + 0.1f, 3.1f, -D), new Vector3(ox - ow - 0.1f, 3.1f, -D), new Vector3(0f, 1.6f, -0.8f), 1);
            }
        }

        // ---- side walls: blind party walls in a terrace; a window or two on a house standing on its own ----
        if (!CurrentAligned && tier >= 1 && !refront)
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 sn = s > 0 ? Vector3.right : Vector3.left, st = new Vector3(sn.z, 0f, -sn.x);
                float y = fh[0];
                for (int f = 1; f < fh.Length; f++) { Sash(b, r, sn * W + Vector3.up * (y + fh[f] * 0.55f), sn, st, 0.42f, fh[f] * 0.24f, false, worn); y += fh[f]; }
            }

        // ---- roof ----
        float ridgeTop;
        if (refront)
        {
            ridgeTop = h - 0.3f + D * 1.15f;
            SlabBox(b, front + Vector3.up * (h + 0.05f), n, t, W + 0.03f, 0.1f, 0f, 0.16f, 2);                 // cornice below the parapet
            Stack(b, R(r, -1.2f, 1.2f), -0.4f, h - 1f, ridgeTop + 0.6f, 0.5f, 0.45f, 2);                     // the old central stack
        }
        else if (roof == 0)
        {
            float rise = ind ? 2.0f : 2.7f;
            TerraceRoof(b, W, -D, D, h, rise, 0.3f, 0);
            ridgeTop = h + rise;
            if (!ind)
                foreach (int s in new[] { -1, 1 }) Stack(b, s * (W - 0.32f), 0f, h, ridgeTop + 0.55f, 0.3f, 0.42f, s > 0 ? 1 : 2);
            else if (r.NextDouble() < 0.3) Stack(b, W - 0.9f, -1.6f, 0f, ridgeTop + 2.2f, 0.36f, 0.36f, 0);      // a brewhouse or forge chimney on some
            else Stack(b, W - 0.32f, 0f, h, ridgeTop + 0.5f, 0.3f, 0.42f, 1);
        }
        else if (roof == 1)
        {
            SlabBox(b, front + Vector3.up * (h - 0.12f), n, t, W, 0.14f, 0f, 0.26f, 2);                       // eaves cornice
            SlabBox(b, Vector3.back * D + Vector3.up * (h - 0.12f), Vector3.back, Vector3.left, W, 0.1f, 0f, 0.12f, 2);
            float rise = 2.3f;
            TerraceRoof(b, W, -D, D, h, rise, 0.3f, 0);
            ridgeTop = h + rise;
            foreach (int s in new[] { -1, 1 }) Stack(b, s * (W - 0.3f), 0f, h, ridgeTop + 0.6f, 0.32f, 0.7f, 3);
            if (r.NextDouble() < 0.5)
                for (int i = 0; i < bays; i += 2)
                {
                    // dormer: a small box with a lead roof
                    Vector3 dc = new Vector3(bx[i], h + 0.65f, D - 1.0f);
                    b.Box(dc + new Vector3(-0.42f, -0.65f, -0.6f), dc + new Vector3(0.42f, 0.55f, 0.35f), 1, 1);
                    SlabBox(b, dc + new Vector3(0f, -0.05f, 0.35f), n, t, 0.28f, 0.38f, 0f, 0.03f, worn ? 8 : 3);
                    SlabBox(b, dc + new Vector3(0f, -0.05f, 0.35f), n, t, 0.015f, 0.38f, 0.03f, 0.05f, 4);
                }
        }
        else if (roof == 2)
        {
            // parapet: cornice below, coping on top, a low roof behind it
            SlabBox(b, front + Vector3.up * (h + 0.04f), n, t, W + 0.03f, 0.12f, 0f, 0.2f, 2);
            b.Box(new Vector3(-W - 0.04f, h + 0.75f, D - 0.25f), new Vector3(W + 0.04f, h + 0.86f, D + 0.06f), 2, 2);
            b.Box(new Vector3(-W - 0.04f, h + 0.75f, -D - 0.06f), new Vector3(W + 0.04f, h + 0.86f, -D + 0.25f), 2, 2);
            if (tier == 3)
                for (float x = -W + 0.35f; x < W - 0.2f; x += 0.3f)
                    b.Cyl(new Vector3(x, 0f, D - 0.1f), 0.06f, h + 0.25f, h + 0.75f, 6, 2, 2);                // balustrade
            TerraceRoof(b, W - 0.02f, -D + 0.25f, D - 0.25f, h + 0.2f, 1.8f, 0f, 0);
            ridgeTop = h + 2.0f;
            foreach (int s in new[] { -1, 1 }) Stack(b, s * (W - 0.3f), 0f, h, ridgeTop + 0.7f, 0.32f, 0.85f, 4);
        }
        else
        {
            // hipped roof with three dormers, eaves cornice; stacks rise through it
            SlabBox(b, front + Vector3.up * (h - 0.12f), n, t, W, 0.15f, 0f, 0.3f, 2);
            float rise = 2.5f;
            Hip(b, -W, W, -D, D, h, rise, 0.35f);
            ridgeTop = h + rise;
            foreach (int s in new[] { -1, 1 }) Stack(b, s * (W - 1.1f), 0f, h + 0.5f, ridgeTop + 0.7f, 0.32f, 0.6f, 3);
            for (int i = 1; i < bays; i += 2)
            {
                Vector3 dc = new Vector3(bx[i], h + 0.75f, D - 0.95f);
                b.Box(dc + new Vector3(-0.4f, -0.7f, -0.55f), dc + new Vector3(0.4f, 0.5f, 0.3f), 1, -1);
                Prism(b, dc + new Vector3(0f, 0.5f, 0f), Vector3.forward, Vector3.right, 0.5f, 0.35f, -0.55f, 0.38f, 1);
                SlabBox(b, dc + new Vector3(0f, -0.05f, 0.3f), n, t, 0.26f, 0.38f, 0f, 0.03f, worn ? 8 : 3);
                SlabBox(b, dc + new Vector3(0f, -0.05f, 0.3f), n, t, 0.015f, 0.38f, 0.03f, 0.05f, 4);
            }
        }

        // railings in front of better houses (a basement area behind them)
        if (res && tier >= 1 && !refront && r.NextDouble() < (tier >= 2 ? 0.85 : 0.45))
        {
            float dx = bx[doorBay];
            Railings(b, -W + 0.1f, W - 0.1f, D + 0.62f, dx - 0.75f, dx + 0.75f);
        }

        string goName = ind ? "Georgian warehouse" : inn ? "Coaching inn" : shop ? "Georgian shop" : "Georgian house L" + level;
        // ---- materials and colours ----
        float wear = worn ? 0.78f : 1f;
        int brickPick = r.Next(GeoBricks.Length);
        if (dist == 2 && r.NextDouble() < 0.5) brickPick = 0;                              // market quarter: red brick
        Color brick = GeoBricks[brickPick];
        bool stock = brickPick == 3 && geoStock != geoBrick;
        if (stock) brick = new Color(1.22f, 1.10f, 0.90f);
        bool tiles = tier == 0 || refront || ind || (roof == 1 && r.NextDouble() < 0.4);
        bool tilePhoto = tiles && geoTile != ownSlate;
        var go = MakeLod(goName, b, new[] { stock ? geoStock : geoBrick, tilePhoto ? geoTile : ownSlate, geoAshlar, ownGlass, ownFrame, geoPlaster, ownAccent, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer farMr);
        Color roofCol = tilePhoto ? new Color(0.78f, 0.75f, 0.75f) : tiles ? new Color(1.95f, 1.0f, 0.74f) : new Color(1.35f, 1.42f, 1.58f);   // clay tiles or Welsh slate
        Color stone = geoAshlar != ownTrim ? new Color(1.02f, 1.04f, 1.08f) : new Color(1.32f, 1.36f, 1.58f);   // pale Portland stone
        bool plasterPhoto = geoPlaster != ownPlaster;
        Color stucco = tier == 3 ? (r.NextDouble() < 0.5 ? new Color(1.0f, 0.98f, 0.93f) : new Color(1.0f, 0.88f, 0.66f))   // stucco or Bath stone
                     : refront ? new Color(0.98f, 0.92f, 0.8f) : new Color(1.0f, 0.98f, 0.94f);
        if (!plasterPhoto) stucco *= 1.48f;
        Color door = ind ? new Color(0.36f, 0.25f, 0.16f) : GeoDoors[r.Next(GeoDoors.Length)];   // warehouses: plain timber doors
        Color iron = refront ? new Color(0.14f, 0.1f, 0.07f) : new Color(0.06f, 0.06f, 0.07f);
        SetPart(mr, 0, brick * wear);
        SetPart(mr, 1, roofCol * wear);
        SetPart(mr, 2, stone * wear);
        SetPart(mr, 3, new Color(0.26f, 0.31f, 0.36f));
        SetPart(mr, 4, new Color(0.86f, 0.86f, 0.83f) * (worn ? 0.7f : 1f));
        SetPart(mr, 5, stucco * wear);
        SetPart(mr, 6, door);
        SetPart(mr, 7, iron);
        SetPart(mr, 8, new Color(0.16f, 0.19f, 0.23f));
        CopyColours(mr, farMr);

        // the shop's or inn's name, painted on the fascia or the sign
        if (zone == Tool.Commercial)
        {
            string trade = GeorgianTrade(kind, seed);
            if (inn) Sign(go, trade, new Vector3(bx[0], fh[0] + 0.08f, D + 0.85f), 0.6f, 0.75f, door, new Color(1f, 0.88f, 0.55f), 90f, false);
            else Sign(go, Surnames[Mathf.Abs(seed / 7) % Surnames.Length] + "  " + trade, new Vector3(0f, 3.0f, D + 0.13f), 2f * W - 0.6f, 0.34f, door, new Color(1f, 0.88f, 0.55f), 0f, false);
        }
        return go;
    }

    static void SetPart(MeshRenderer mr, int part, Color c)
    {
        if (part >= mr.sharedMaterials.Length) return;
        mpb.Clear(); mpb.SetColor("_BaseColor", c); mr.SetPropertyBlock(mpb, part);
    }
}
