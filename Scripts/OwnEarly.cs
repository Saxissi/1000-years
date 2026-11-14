using UnityEngine;

/// <summary>
/// Norman, medieval and Tudor buildings (1066-1713), from docs/research/03_EARLY_FAMILIES.md:
/// Norman post-built cottages and longhouses with smoke louvres and no chimneys; medieval cruck cottages, Wealden
/// hall houses, jettied town houses, shops with stall boards and alehouses with an ale-stake; Tudor houses with close
/// studding, brick chimney stacks, glazed windows, front gables and oriels, and brick houses with crow-stepped gables.
/// Timber is plain oak with limewashed infill; once the town is Victorian some surviving frames are blackened, as the
/// 19th-century fashion did.
/// Mesh parts: 0 daub / plaster, 1 roof, 2 rubble stone, 3 warm openings (glass or firelight), 4 oak, 5 brick,
/// 6 boards (doors, shutters), 7 cloth / goods / greenery, 8 dark openings.
/// </summary>
public static partial class BuildingFactory
{
    static Material eaPlaster, eaThatch, eaTile, eaRubble, eaOak, eaBrick;

    static void EarlyInit()
    {
        GeoInit();
        if (eaPlaster != null) return;
        eaPlaster = PbrOr("Plaster", new Vector2(1.2f, 1.2f), ownPlaster);
        eaThatch = PbrOr("Thatch", new Vector2(1.6f, 1.6f), gravelRoof);
        eaTile = geoTile;
        eaRubble = PbrOr("Rubble", new Vector2(1.6f, 3.2f), ownTrim);          // 2:1 photo
        eaOak = PbrOr("OldOak", new Vector2(1.0f, 1.0f), ownAccent);
        eaBrick = PbrOr("BrickWeathered", new Vector2(1.25f, 2.5f), geoBrick);   // 2:1 photo, ~1.2 m of courses
    }

    // ---------------- parts ----------------

    /// <summary>A straight timber between two points on a wall face (normal n), width 2*hw, standing out d0..d1.</summary>
    static void Beam(Builder b, Vector3 p0, Vector3 p1, Vector3 n, float hw, float d0, float d1, int part)
    {
        Vector3 dir = (p1 - p0).normalized;
        Vector3 side = Vector3.Cross(n, dir).normalized * hw;
        Vector3 f0 = n * d1, f1 = n * d0;
        b.Quad(p0 - side + f0, p0 + side + f0, p1 + side + f0, p1 - side + f0, n, part);
        b.Quad(p0 + side + f1, p0 + side + f0, p1 + side + f0, p1 + side + f1, side, part);
        b.Quad(p0 - side + f0, p0 - side + f1, p1 - side + f1, p1 - side + f0, -side, part);
    }

    /// <summary>A timber-framed wall face: sill, wall plate, corner posts, studs every 'gap' metres, a mid rail on tall
    /// walls, and braces from the corners. c = bottom centre of the face.</summary>
    static void Frame(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hgt, float gap, bool braces, bool rail, int part = 4)
    {
        bool wasDetail = b.detail; b.detail = true;
        const float d0 = 0f, d1 = 0.06f;
        Vector3 up = Vector3.up;
        SlabBox(b, c + up * 0.08f, n, t, hw, 0.08f, d0, d1, part);                      // sill beam
        SlabBox(b, c + up * (hgt - 0.08f), n, t, hw, 0.08f, d0, d1, part);              // wall plate
        foreach (int s in new[] { -1, 1 }) SlabBox(b, c + t * (s * (hw - 0.09f)) + up * (hgt * 0.5f), n, t, 0.09f, hgt * 0.5f, d0, d1, part);
        if (rail) SlabBox(b, c + up * (hgt * 0.5f), n, t, hw, 0.06f, d0, d1, part);
        int k = Mathf.Max(1, Mathf.RoundToInt(2f * hw / gap));
        for (int i = 1; i < k; i++)
        {
            float x = -hw + i * (2f * hw / k);
            SlabBox(b, c + t * x + up * (hgt * 0.5f), n, t, 0.05f, hgt * 0.5f - 0.1f, d0, d1 - 0.01f, part);
        }
        if (braces)
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 a = c + t * (s * (hw - 0.15f)) + up * 0.18f;
                Vector3 e = c + t * (s * (hw - Mathf.Min(1.1f, hw * 0.6f))) + up * Mathf.Min(hgt - 0.2f, 1.6f);
                Beam(b, a, e, n, 0.07f, d0, d1 + 0.005f, part);
            }
        b.detail = wasDetail;
    }

    /// <summary>A pair of cruck blades on a gable end (normal n): curved timbers from the ground to the ridge.</summary>
    static void Cruck(Builder b, Vector3 end, Vector3 n, Vector3 t, float halfSpan, float apexY)
    {
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 prev = end + t * (s * (halfSpan - 0.15f));
            for (int k = 1; k <= 4; k++)
            {
                float u = k / 4f;
                // bowed: steep at the foot, leaning in towards the apex
                float x = Mathf.Lerp(halfSpan - 0.15f, 0.12f, Mathf.Pow(u, 1.6f));
                Vector3 p = end + t * (s * x) + Vector3.up * (apexY * u);
                Beam(b, prev, p, n, 0.11f, 0f, 0.08f, 4);
                prev = p;
            }
        }
        SlabBox(b, end + Vector3.up * (apexY * 0.55f), n, t, halfSpan * 0.62f, 0.07f, 0f, 0.07f, 4);     // tie beam
    }

    /// <summary>A pitched roof with its ridge along Z (gable to the street), eaves on the sides, gable triangles at +-Z.</summary>
    static void RoofZ(Builder b, float W, float z0, float z1, float y, float rise, float o, int gablePart)
    {
        float top = y + rise, drop = o * rise / W;
        b.Quad(new Vector3(-W - o, y - drop, z1 + o), new Vector3(-W - o, y - drop, z0 - o), new Vector3(0f, top, z0 - o), new Vector3(0f, top, z1 + o), new Vector3(-rise, W, 0f), 1);
        b.Quad(new Vector3(W + o, y - drop, z0 - o), new Vector3(W + o, y - drop, z1 + o), new Vector3(0f, top, z1 + o), new Vector3(0f, top, z0 - o), new Vector3(rise, W, 0f), 1);
        b.Tri(new Vector3(-W, y, z1), new Vector3(W, y, z1), new Vector3(0f, top, z1), Vector3.forward, gablePart);
        b.Tri(new Vector3(W, y, z0), new Vector3(-W, y, z0), new Vector3(0f, top, z0), Vector3.back, gablePart);
    }

    /// <summary>Thick thatch at the eaves (the roll that shows its depth). ends: also along the hipped ends.</summary>
    static void ThatchEaves(Builder b, float x0, float x1, float z0, float z1, float y, float o, bool ends = true)
    {
        // a rounded roll, as the thatcher dresses the eaves: the outer face bulges and curls under
        Roll(b, new Vector3(x0 - o, y, z1 + o), new Vector3(x1 + o, y, z1 + o), Vector3.forward);
        Roll(b, new Vector3(x1 + o, y, z0 - o), new Vector3(x0 - o, y, z0 - o), Vector3.back);
        if (!ends) return;
        Roll(b, new Vector3(x0 - o, y, z0 - o), new Vector3(x0 - o, y, z1 + o), Vector3.left);
        Roll(b, new Vector3(x1 + o, y, z1 + o), new Vector3(x1 + o, y, z0 - o), Vector3.right);
    }

    /// <summary>A thick, rounded thatch edge along a to b (the eave line), facing out along n.</summary>
    static void Roll(Builder b, Vector3 a, Vector3 c, Vector3 n)
    {
        // profile (out, up) from the roof surface round the nose to the underside
        Vector2[] pr = { new Vector2(-0.45f, 0.06f), new Vector2(-0.12f, 0.05f), new Vector2(0.04f, -0.06f), new Vector2(0.06f, -0.2f),
                         new Vector2(-0.02f, -0.32f), new Vector2(-0.2f, -0.36f), new Vector2(-0.5f, -0.3f) };
        for (int i = 0; i + 1 < pr.Length; i++)
        {
            Vector3 o0 = n * pr[i].x + Vector3.up * pr[i].y, o1 = n * pr[i + 1].x + Vector3.up * pr[i + 1].y;
            Vector3 mid = (o0 + o1) * 0.5f;
            Vector3 face = n * (pr[i + 1].y - pr[i].y) * -1f + Vector3.up * (pr[i + 1].x - pr[i].x);   // outward normal of this facet
            if (Vector3.Dot(face, mid - (n * -0.2f + Vector3.up * -0.15f)) < 0f) face = -face;
            b.Quad(a + o0, c + o0, c + o1, a + o1, face, 1);
        }
        // closed ends
        foreach (var e in new[] { a, c })
            for (int i = 1; i + 1 < pr.Length; i++)
                b.Tri(e + n * pr[0].x + Vector3.up * pr[0].y, e + n * pr[i].x + Vector3.up * pr[i].y, e + n * pr[i + 1].x + Vector3.up * pr[i + 1].y, e == a ? (a - c).normalized : (c - a).normalized, 1);
    }

    /// <summary>
    /// The ridge of a thatched roof: a thick band of sedge or straw laid over the top, as on every thatched cottage
    /// (often cut into a pattern along its lower edge). Follows the ridge's sag in two runs. On tiles, a row of ridge tiles.
    /// </summary>
    static void RoofRidge(Builder b, float x0, float x1, float top, float z, bool thatch)
    {
        float hw = thatch ? 0.34f : 0.13f, d0 = thatch ? -0.3f : -0.08f, d1 = thatch ? 0.13f : 0.07f;
        Vector3 a = new Vector3(x0, top, z), c = new Vector3(x1, top, z), m = new Vector3((x0 + x1) * 0.5f, top - b.sag, z);
        if (b.sag > 0.01f) { Beam(b, a, m, Vector3.up, hw, d0, d1, 1); Beam(b, m, c, Vector3.up, hw, d0, d1, 1); }
        else Beam(b, a, c, Vector3.up, hw, d0, d1, 1);
        // the ends of the band
        foreach (var p in new[] { a, c })
            b.Box(new Vector3(p.x - 0.04f, p.y + d0, z - hw), new Vector3(p.x + 0.04f, p.y + d1, z + hw), 1, 1);
    }

    /// <summary>
    /// A half-hipped (jerkinhead) roof: gabled walls up to part of the height, then a short hip above, the commonest
    /// form for thatch in southern England. k: the fraction of the rise taken by the gable. Returns the ridge ends.
    /// </summary>
    static void HalfHip(Builder b, float x0, float x1, float z0, float z1, float y, float rise, float o, float k, out float r0, out float r1)
    {
        float midZ = (z0 + z1) * 0.5f, half = (z1 - z0) * 0.5f, drop = o * rise / half, e = y - drop, top = y + rise;
        float yh = y + rise * k, hw = half * (1f - k), ins = hw * 0.75f;
        float gx0 = x0 - o * 0.5f, gx1 = x1 + o * 0.5f;
        Vector3 A = new Vector3(gx0, e, z0 - o), B = new Vector3(gx1, e, z0 - o), C = new Vector3(gx1, e, z1 + o), D = new Vector3(gx0, e, z1 + o);
        Vector3 Af = new Vector3(gx0, yh, midZ - hw), Bf = new Vector3(gx1, yh, midZ - hw), Cb = new Vector3(gx1, yh, midZ + hw), Db = new Vector3(gx0, yh, midZ + hw);
        Vector3 R0 = new Vector3(gx0 + ins, top, midZ), R1 = new Vector3(gx1 - ins, top, midZ);
        Vector3 nf = new Vector3(0f, half, -rise), nb = new Vector3(0f, half, rise);
        b.Quad(A, B, Bf, Af, nf, 1);
        b.Quad(C, D, Db, Cb, nb, 1);
        if (b.sag > 0.01f)
        {
            Vector3 M = (R0 + R1) * 0.5f + Vector3.down * b.sag, Mf = (Af + Bf) * 0.5f + Vector3.down * b.sag * 0.5f, Mb = (Cb + Db) * 0.5f + Vector3.down * b.sag * 0.5f;
            b.Quad(Af, Mf, M, R0, nf, 1); b.Quad(Mf, Bf, R1, M, nf, 1);
            b.Quad(Cb, Mb, M, R1, nb, 1); b.Quad(Mb, Db, R0, M, nb, 1);
        }
        else
        {
            b.Quad(Af, Bf, R1, R0, nf, 1);
            b.Quad(Cb, Db, R0, R1, nb, 1);
        }
        b.Tri(Db, Af, R0, new Vector3(-rise, hw, 0f), 1);
        b.Tri(Bf, Cb, R1, new Vector3(rise, hw, 0f), 1);
        // the gabled lower part of each end wall
        b.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, yh, midZ + hw), new Vector3(x0, yh, midZ - hw), Vector3.left, 0);
        b.Quad(new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(x1, yh, midZ - hw), new Vector3(x1, yh, midZ + hw), Vector3.right, 0);
        // under the short hip, the gable's overhang is closed by the roof itself
        r0 = R0.x; r1 = R1.x;
    }

    /// <summary>
    /// A lean-to outshut at the back (a scullery, dairy or store added later), under a catslide roof that carries on
    /// the slope of the main roof: almost every surviving cottage has one, and it breaks the plain box.
    /// </summary>
    static void Outshut(Builder b, System.Random r, float W, float D, float top, float below)
    {
        float x0 = R(r, -W, -W * 0.15f), x1 = Mathf.Min(W, x0 + R(r, 2.2f, 3.4f));
        float depth = R(r, 1.4f, 1.85f), low = Mathf.Max(1.45f, top - depth * 0.95f);
        float zb = -D - depth;
        b.Box(new Vector3(x0, below, zb), new Vector3(x1, low, -D), 0, -1);
        b.Tri(new Vector3(x0, low, zb), new Vector3(x0, low, -D), new Vector3(x0, top, -D), Vector3.left, 0);
        b.Tri(new Vector3(x1, low, -D), new Vector3(x1, low, zb), new Vector3(x1, top, -D), Vector3.right, 0);
        float run = depth + 0.25f, fall = top - low + 0.12f;
        b.Quad(new Vector3(x0 - 0.15f, low - 0.12f, zb - 0.25f), new Vector3(x1 + 0.15f, low - 0.12f, zb - 0.25f),
               new Vector3(x1 + 0.15f, top + 0.04f, -D + 0.1f), new Vector3(x0 - 0.15f, top + 0.04f, -D + 0.1f), new Vector3(0f, run, -fall), 1);
        // its plank door
        b.detail = true;
        b.Box(new Vector3(x1 - 0.05f, 0f, zb + 0.35f), new Vector3(x1 + 0.03f, Mathf.Min(1.75f, low - 0.1f), zb + 1.05f), 6, 6);
        b.detail = false;
    }

    /// <summary>A thatched roof in one of the forms seen on surviving cottages: a long hip with steep ends, a half-hip,
    /// or a plain gable. Thick eaves and a ridge band. Returns the ridge height.</summary>
    static float ThatchRoof(Builder b, System.Random r, float W, float D, float below, float eave, float rise, float o)
    {
        int form = r.Next(10);
        float x0r, x1r, top = eave + rise, eaveY = eave - o * rise / D;
        if (form < 3)
        {
            float ins = D * R(r, 0.5f, 0.7f);
            Hip(b, -W, W, -D, D, eave, rise, o, ins);
            ThatchEaves(b, -W, W, -D, D, eaveY, o);
            x0r = -W + ins; x1r = W - ins;
        }
        else if (form < 8)
        {
            HalfHip(b, -W, W, -D, D, eave, rise, o, R(r, 0.4f, 0.6f), out x0r, out x1r);
            ThatchEaves(b, -W, W, -D, D, eaveY, o, false);
        }
        else
        {
            b.Gable(new Vector3(-W, below, -D), new Vector3(W, eave, D), rise, o);
            ThatchEaves(b, -W, W, -D, D, eaveY, o, false);
            x0r = -W - o; x1r = W + o;
        }
        RoofRidge(b, x0r, x1r, top, 0f, true);
        return top;
    }

    /// <summary>A smoke louvre on the ridge: a little roofed box where the smoke of the open hearth escapes.</summary>
    static void Louvre(Builder b, float x, float ridgeY)
    {
        b.Box(new Vector3(x - 0.32f, ridgeY - 0.25f, -0.3f), new Vector3(x + 0.32f, ridgeY + 0.35f, 0.3f), 4, -1);
        SlabBox(b, new Vector3(x, ridgeY + 0.12f, 0.3f), Vector3.forward, Vector3.right, 0.22f, 0.14f, 0f, 0.01f, 8);
        b.Gable(new Vector3(x - 0.4f, ridgeY + 0.35f, -0.38f), new Vector3(x + 0.4f, ridgeY + 0.35f, 0.38f), 0.32f, 0.04f);
    }

    /// <summary>A small unglazed window: a dark (firelit at night) opening, oak mullions, and a board shutter beside it.</summary>
    static void Opening(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh, int mullions, bool shutter)
    {
        bool wasDetail = b.detail; b.detail = true;
        SlabBox(b, c, n, t, hw, hh, -0.02f, 0.02f, 3);
        SlabBox(b, c + Vector3.up * (hh + 0.05f), n, t, hw + 0.06f, 0.06f, 0f, 0.07f, 4);
        SlabBox(b, c - Vector3.up * (hh + 0.05f), n, t, hw + 0.06f, 0.06f, 0f, 0.09f, 4);
        for (int i = 1; i <= mullions; i++) SlabBox(b, c + t * (-hw + i * 2f * hw / (mullions + 1)), n, t, 0.035f, hh, 0f, 0.06f, 4);
        if (shutter) SlabBox(b, c + t * (hw + hw * 0.55f + 0.08f), n, t, hw * 0.55f, hh, 0.04f, 0.08f, 6);
        b.detail = wasDetail;
    }

    /// <summary>A glazed leaded window (Tudor): oak frame, mullion and transom.</summary>
    static void Leaded(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh)
    {
        bool wasDetail = b.detail; b.detail = true;
        SlabBox(b, c, n, t, hw, hh, -0.02f, 0.02f, 3);
        SlabBox(b, c + Vector3.up * (hh - 0.04f), n, t, hw, 0.04f, 0f, 0.07f, 4);
        SlabBox(b, c - Vector3.up * (hh - 0.04f), n, t, hw, 0.04f, 0f, 0.09f, 4);
        foreach (int s in new[] { -1, 1 }) SlabBox(b, c + t * (s * (hw - 0.04f)), n, t, 0.04f, hh, 0f, 0.07f, 4);
        int m = Mathf.Max(1, Mathf.RoundToInt(hw / 0.32f));
        for (int i = 1; i < m + 1; i++) SlabBox(b, c + t * (-hw + i * 2f * hw / (m + 1)), n, t, 0.03f, hh, 0f, 0.06f, 4);
        SlabBox(b, c + Vector3.up * (hh * 0.3f), n, t, hw, 0.025f, 0f, 0.06f, 4);
        b.detail = wasDetail;
    }

    /// <summary>A plank door in an oak frame.</summary>
    static void PlankDoor(Builder b, Vector3 wallBase, Vector3 n, Vector3 t, float x, float hh, float hw = 0.45f)
    {
        SlabBox(b, wallBase + t * x + Vector3.up * hh, n, t, hw, hh, -0.02f, 0.04f, 6);
        SlabBox(b, wallBase + t * x + Vector3.up * (2f * hh + 0.06f), n, t, hw + 0.1f, 0.07f, 0f, 0.08f, 4);
        foreach (int s in new[] { -1, 1 }) SlabBox(b, wallBase + t * (x + s * (hw + 0.05f)) + Vector3.up * hh, n, t, 0.06f, hh, 0f, 0.08f, 4);
    }

    /// <summary>A brick chimney stack with one to four shafts.</summary>
    static void BrickStack(Builder b, float x, float z, float y0, float y1, int shafts)
    {
        float hx = 0.28f + 0.16f * (shafts - 1), hz = 0.42f;
        b.Box(new Vector3(x - hx, y0, z - hz), new Vector3(x + hx, y1 - 0.9f, z + hz), 5, 5);
        b.Box(new Vector3(x - hx - 0.06f, y1 - 0.95f, z - hz - 0.06f), new Vector3(x + hx + 0.06f, y1 - 0.82f, z + hz + 0.06f), 5, 5);
        for (int i = 0; i < shafts; i++)
        {
            float sx = shafts == 1 ? x : x - hx + 0.25f + i * ((2f * hx - 0.5f) / (shafts - 1));
            b.Box(new Vector3(sx - 0.15f, y1 - 0.82f, z - 0.15f), new Vector3(sx + 0.15f, y1, z + 0.15f), 5, 5);
            b.Box(new Vector3(sx - 0.2f, y1 - 0.08f, z - 0.2f), new Vector3(sx + 0.2f, y1 + 0.05f, z + 0.2f), 5, 5);
        }
    }

    /// <summary>A medieval shop window: a fold-down stall board as the counter, a lift-up canopy, goods inside.</summary>
    static void StallFront(Builder b, System.Random r, Vector3 wallBase, Vector3 n, Vector3 t, float x, float hw)
    {
        bool wasDetail = b.detail; b.detail = true;
        Vector3 c = wallBase + t * x;
        SlabBox(b, c + Vector3.up * 1.55f, n, t, hw, 0.62f, -0.02f, 0.02f, 8);
        SlabBox(b, c + Vector3.up * 0.88f, n, t, hw, 0.05f, 0f, 0.75f, 6);                      // stall board
        foreach (int s in new[] { -1, 1 }) Beam(b, c + t * (s * (hw - 0.1f)) + Vector3.up * 0.3f, c + t * (s * (hw - 0.1f)) + Vector3.up * 0.86f + n * 0.6f, t * s, 0.03f, -0.03f, 0.03f, 4);
        b.Quad(c - t * hw + Vector3.up * 2.2f, c + t * hw + Vector3.up * 2.2f, c + t * hw + Vector3.up * 2.45f + n * 0.75f, c - t * hw + Vector3.up * 2.45f + n * 0.75f, n + Vector3.up, 6);   // canopy
        for (int i = 0; i < 4; i++)
        {
            float gx = -hw + 0.35f + i * (2f * hw - 0.7f) / 3f;
            b.Box(c + t * gx + n * (0.12f + (float)r.NextDouble() * 0.3f) + new Vector3(-0.15f, 0.93f, -0.12f), c + t * gx + n * 0.45f + new Vector3(0.15f, 0.93f + 0.12f + (float)r.NextDouble() * 0.2f, 0.12f), 7, 7);
        }
        b.detail = wasDetail;
    }

    // ---------------- the buildings ----------------

    static readonly Color[] Limewash =
    {
        new Color(1.00f, 0.98f, 0.92f),   // lime white
        new Color(1.02f, 0.90f, 0.66f),   // ochre
        new Color(1.00f, 0.84f, 0.78f),   // red-ochre pink
        new Color(0.98f, 0.96f, 0.90f)
    };

    static GameObject CreateEarly(Tool zone, int level, int seed)
    {
        EarlyInit();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        int era = Mathf.Clamp(CurrentEra, 0, 2);
        var r = new System.Random(seed * 37 + level * 13 + (int)zone * 3 + era * 101);
        var b = new Builder();
        const float below = -1.5f;
        bool worn = CurrentCondition < 30;
        bool res = zone == Tool.Residential, ind = zone == Tool.Industrial, com = zone == Tool.Commercial;
        int kind = com ? Goods.ShopKind(seed) : -1;
        bool ale = kind == Goods.Pub;
        Vector3 F = Vector3.forward, Rt = Vector3.right;
        bool thatch = true, smoke = false;
        float ridge = 0f;
        // timber roofs settle with age: a few centimetres on a new house, a visible dip on an old or neglected one
        b.sag = R(r, 0.04f, 0.16f) + (worn ? 0.12f : 0f) + (CurrentYear > 0 && CurrentYear < 1300 ? 0.05f : 0f);

        if (era == 0)
        {
            // ======== NORMAN ========
            bool longhouse = res && level >= 2;
            float W = longhouse ? (CurrentAligned ? 3.8f : 3.7f) : R(r, 2.9f, 3.5f);
            float D = longhouse ? R(r, 2.05f, 2.3f) : R(r, 1.7f, 2.05f);
            float eave = longhouse ? 2.0f : R(r, 1.8f, 2.1f);
            if (ind) { W = 3.2f; D = 2.6f; eave = 2.3f; }
            float foot = longhouse ? 0.6f : 0.15f;
            if (foot > 0.2f) b.Box(new Vector3(-W - 0.06f, below, -D - 0.06f), new Vector3(W + 0.06f, foot, D + 0.06f), 2, 2);   // rubble footings
            if (ind)
            {
                // open-fronted workshop: back and sides walled, posts along the open front
                b.Box(new Vector3(-W, below, -D), new Vector3(W, eave, -D + 0.2f), 0, -1);
                foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s > 0 ? W - 0.2f : -W, below, -D), new Vector3(s > 0 ? W : -W + 0.2f, eave, D), 0, -1);
                for (float x = -W + 0.1f; x <= W; x += 2f * W / 3f) b.Box(new Vector3(x - 0.1f, 0f, D - 0.2f), new Vector3(x + 0.1f, eave, D), 4, 4);
                b.Box(new Vector3(-W, 0f, -D + 0.2f), new Vector3(W, 0.06f, D), 8, 8);                                  // trodden floor
                b.Box(new Vector3(W - 1.4f, 0f, -D + 0.3f), new Vector3(W - 0.3f, 0.9f, -D + 1.3f), 2, 2);              // stone hearth
                b.Box(new Vector3(-0.3f, 0f, 0.4f), new Vector3(0.3f, 0.75f, 0.8f), 2, 2);                              // anvil block
                for (int k = 0; k < 4; k++) b.Cyl(new Vector3(-W - 0.5f, 0f, -D + 0.6f + k * 0.4f), 0.16f, 0f, 1.2f - k * 0.1f, 6, 4, 4);   // logs
            }
            else
            {
                b.Box(new Vector3(-W, below, -D), new Vector3(W, eave, D), 0, -1);
                // earth-fast posts showing in the daub
                foreach (var side in new[] { F, Vector3.back })
                    for (float x = -W + 0.1f; x <= W + 0.01f; x += longhouse ? 1.25f : 1.6f)
                        SlabBox(b, side * D + Rt * Mathf.Min(x, W - 0.1f) + Vector3.up * (eave * 0.5f), side, Rt, 0.09f, eave * 0.5f, 0f, 0.05f, 4);
                if (longhouse)
                {
                    // cross-passage doors front and back; the byre end has a wide door and no window
                    PlankDoor(b, F * D, F, Rt, -0.5f, 0.9f);
                    PlankDoor(b, Vector3.back * D, Vector3.back, Vector3.left, 0.5f, 0.9f);
                    SlabBox(b, F * D + Rt * (W - 1.3f) + Vector3.up * 0.9f, F, Rt, 0.7f, 0.9f, -0.02f, 0.05f, 6);   // byre door
                    SlabBox(b, F * D + Rt * (W * 0.5f) + Vector3.up * (eave * 0.5f), F, Rt, W * 0.5f - 0.05f, eave * 0.5f - 0.05f, 0f, 0.015f, 0);   // rougher daub
                    Opening(b, F * D + Rt * (-W + 1.1f) + Vector3.up * 1.25f, F, Rt, 0.28f, 0.22f, 1, true);
                }
                else
                {
                    float dx = r.NextDouble() < 0.5 ? -W * 0.35f : W * 0.35f;
                    PlankDoor(b, F * D, F, Rt, dx, 0.85f, 0.4f);
                    Opening(b, F * D + Rt * (-dx) + Vector3.up * 1.2f, F, Rt, 0.26f, 0.22f, 1, true);
                }
            }
            // steep hipped thatch, thick at the eaves
            float rise = Mathf.Max(D * R(r, 1.15f, 1.45f), 2.1f), o = R(r, 0.38f, 0.52f);
            ridge = ThatchRoof(b, r, W, D, below, eave, rise, o);
            if (res && !longhouse && r.NextDouble() < 0.5) Outshut(b, r, W, D, eave - o * rise / D - 0.05f, below);
            smoke = r.NextDouble() < 0.3;
            Louvre(b, longhouse ? -W * 0.4f : 0f, ridge - 0.1f - b.sag * 0.8f);
            // a wattle hurdle fence along the front of the plot
            if (res && !CurrentAligned)
            {
                float fz = 3.75f;
                b.Box(new Vector3(-3.8f, 0f, fz - 0.04f), new Vector3(-1.0f, 0.85f, fz + 0.04f), 7, 7);
                b.Box(new Vector3(1.0f, 0f, fz - 0.04f), new Vector3(3.8f, 0.85f, fz + 0.04f), 7, 7);
                for (float x = -3.7f; x <= 3.7f; x += 0.9f) if (Mathf.Abs(x) > 1.0f) b.Box(new Vector3(x - 0.04f, 0f, fz - 0.05f), new Vector3(x + 0.04f, 1.0f, fz + 0.05f), 4, 4);
            }
            if (com) StallFront(b, r, F * D, F, Rt, 0.4f, 1.0f);
        }
        else if (era == 1 && !(res && level == 3) && !(com && level >= 2) && !ind)
        {
            // ======== MEDIEVAL: cruck cottage (level 1) or Wealden hall house (level 2), small shops ========
            bool wealden = res && level == 2;
            if (!wealden)
            {
                float W = CurrentAligned ? 3.4f : R(r, 2.6f, 3.0f), D = 2.4f, eave = 2.4f;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, eave, D), 0, -1);
                b.Box(new Vector3(-W - 0.05f, below, -D - 0.05f), new Vector3(W + 0.05f, 0.35f, D + 0.05f), 2, 2);
                foreach (var side in new[] { F, Vector3.back }) Frame(b, side * D + Vector3.up * 0.35f, side, side == F ? Rt : Vector3.left, W, eave - 0.35f, 0.95f, false, true);
                float rise = R(r, 2.3f, 2.8f);
                b.Gable(new Vector3(-W, below, -D), new Vector3(W, eave, D), rise, 0.45f);
                ridge = eave + rise;
                foreach (int s in new[] { -1, 1 }) Cruck(b, (s > 0 ? Rt : Vector3.left) * W, s > 0 ? Rt : Vector3.left, s > 0 ? Vector3.back : F, D, ridge - 0.05f);
                PlankDoor(b, F * D, F, Rt, com ? W - 0.75f : -W * 0.35f, 0.95f);
                if (com) StallFront(b, r, F * D, F, Rt, -0.55f, Mathf.Min(1.3f, W - 1.2f));
                else Opening(b, F * D + Rt * (W * 0.4f) + Vector3.up * 1.35f, F, Rt, 0.35f, 0.3f, 2, true);
                smoke = r.NextDouble() < 0.25;
                thatch = r.NextDouble() < 0.75;
                if (thatch) ThatchEaves(b, -W, W, -D, D, eave - 0.45f * rise / D, 0.45f, false);
                RoofRidge(b, -W - 0.45f, W + 0.45f, ridge, 0f, thatch);
                if (res && r.NextDouble() < 0.45) Outshut(b, r, W, D, eave - 0.45f * rise / D - 0.05f, below);
                Louvre(b, 0f, ridge - 0.1f - b.sag + (thatch ? 0.12f : 0f));
            }
            else
            {
                // Wealden: floored end bays jettied to the front, the open hall recessed between them, one hipped roof
                float W = CurrentAligned ? 3.96f : 3.7f, D = 2.7f, fl = 2.4f, eave = 4.9f, bay = 1.85f, jet = 0.45f;
                b.Box(new Vector3(-W, below, -D), new Vector3(W, eave, D), 0, -1);                         // body (hall front at z = D)
                foreach (int s in new[] { -1, 1 })
                {
                    float xa = s > 0 ? W - bay : -W, xb = s > 0 ? W : -W + bay;
                    b.Box(new Vector3(xa, fl, D), new Vector3(xb, eave, D + jet), 0, -1);                   // jettied upper floor
                    b.detail = true;
                    for (float x = xa + 0.15f; x < xb; x += 0.4f) b.Box(new Vector3(x - 0.05f, fl - 0.12f, D), new Vector3(x + 0.05f, fl, D + jet + 0.05f), 4, 4);   // joist ends
                    b.detail = false;
                    b.Box(new Vector3(xa, fl - 0.02f, D + jet - 0.02f), new Vector3(xb, fl + 0.16f, D + jet + 0.06f), 4, 4);   // bressumer
                    Frame(b, new Vector3((xa + xb) * 0.5f, 0f, D), F, Rt, bay * 0.5f, fl, 0.5f, false, false);
                    Frame(b, new Vector3((xa + xb) * 0.5f, fl + 0.16f, D + jet), F, Rt, bay * 0.5f, eave - fl - 0.16f, 0.5f, true, false);
                    Opening(b, new Vector3((xa + xb) * 0.5f, fl + 1.25f, D + jet), F, Rt, 0.45f, 0.38f, 3, false);
                }
                // the hall: framed, a tall window, the cross-passage door; the wall plate flies across the recess
                float hx0 = -W + bay, hx1 = W - bay;
                Frame(b, new Vector3(0f, 0f, D), F, Rt, (hx1 - hx0) * 0.5f, eave, 0.5f, false, false);
                Opening(b, new Vector3(0.35f, 2.6f, D), F, Rt, 0.65f, 1.15f, 4, false);
                PlankDoor(b, F * D, F, Rt, hx0 + 0.6f, 1.0f, 0.42f);
                b.Box(new Vector3(hx0, eave - 0.2f, D + jet - 0.04f), new Vector3(hx1, eave, D + jet + 0.04f), 4, 4);
                foreach (int s in new[] { -1, 1 }) Beam(b, new Vector3(s * hx1, eave - 1.0f, D + jet * 0.5f), new Vector3(s * (hx1 - 0.7f), eave - 0.15f, D + jet), F, 0.06f, -0.03f, 0.03f, 4);   // flying braces
                Frame(b, Vector3.back * D, Vector3.back, Vector3.left, W, eave, 0.9f, true, true);
                float rise = 2.9f;
                Hip(b, -W, W, -D, D + jet, eave, rise, 0.35f);
                ridge = eave + rise;
                thatch = r.NextDouble() < 0.3;
                if (thatch) ThatchEaves(b, -W, W, -D, D + jet, eave - 0.35f * rise / ((2 * D + jet) * 0.5f), 0.35f);
                { float ins = Mathf.Min((2 * D + jet) * 0.5f, W - 0.05f); RoofRidge(b, -W + ins, W - ins, ridge, (D + jet - D) * 0.5f, thatch); }
                Louvre(b, 0f, ridge - 0.1f - b.sag);
                smoke = r.NextDouble() < 0.3;
            }
        }
        else
        {
            // ======== MEDIEVAL TOWN HOUSES, SHOPS, INNS, WORKSHOPS; and all TUDOR buildings ========
            bool tudor = era == 2;
            bool brickHouse = tudor && res && level == 3 && r.NextDouble() < 0.25;
            bool inn = com && ale && level >= 2;
            int floors = ind ? 2 : res ? (tudor ? Mathf.Min(level + 1, 3) : 3) : (level >= 2 ? 3 : 2);
            if (tudor && res && level == 1) floors = 2;
            float W = CurrentAligned ? 3.96f : (res && level == 1 ? 2.9f : 3.4f), D = 3.0f;
            float[] fh = new float[floors];
            for (int f = 0; f < floors; f++) fh[f] = f == 0 ? 2.7f : 2.45f;
            float jet = brickHouse || ind ? 0f : tudor ? 0.4f : 0.45f;
            bool gableToStreet = !tudor && !ind;                             // medieval town houses stand gable-on to the street
            float studGap = tudor ? (level >= 2 ? 0.34f : 0.6f) : 0.6f;     // close studding shows wealth
            if (worn && studGap < 0.5f) studGap = 0.5f;

            // each floor jetties out over the one below on the street side
            float y = 0f, front = D;
            for (int f = 0; f < floors; f++)
            {
                float fz = D + f * jet;
                float y0 = f == 0 ? below : y;
                int wallPart = brickHouse || (ind && tudor && f == 0) ? 5 : 0;
                b.Box(new Vector3(-W, y0, -D), new Vector3(W, y + fh[f], fz), wallPart, -1);
                if (f > 0 && jet > 0f)
                {
                    b.detail = true;
                    for (float x = -W + 0.15f; x < W; x += 0.38f) b.Box(new Vector3(x - 0.05f, y - 0.12f, fz - jet), new Vector3(x + 0.05f, y, fz + 0.05f), 4, 4);   // joist ends
                    b.detail = false;
                    b.Box(new Vector3(-W, y - 0.02f, fz - 0.03f), new Vector3(W, y + 0.18f, fz + 0.06f), 4, 4);                                                // bressumer
                }
                if (wallPart == 0)
                {
                    Frame(b, new Vector3(0f, y + (f > 0 ? 0.18f : 0f), fz), F, Rt, W, fh[f] - (f > 0 ? 0.18f : 0f), studGap, !tudor || level == 1, studGap > 0.5f);
                    if (!CurrentAligned) foreach (int s in new[] { -1, 1 }) Frame(b, new Vector3(s * W, y, 0f), s > 0 ? Rt : Vector3.left, s > 0 ? Vector3.back : F, D, fh[f], 0.8f, true, true);
                    Frame(b, new Vector3(0f, y, -D), Vector3.back, Vector3.left, W, fh[f], 0.8f, true, true);
                }
                else if (brickHouse)
                    for (float yy = y + 0.6f; yy < y + fh[f]; yy += 1.4f) SlabBox(b, new Vector3(0f, yy, fz), F, Rt, W, 0.05f, 0f, 0.04f, 2);   // stone string courses
                y += fh[f];
                front = fz;
            }
            float h = y;
            b.Box(new Vector3(-W - 0.04f, below, -D - 0.04f), new Vector3(W + 0.04f, 0.3f, D + 0.04f), 2, 2);   // stone plinth

            // ground floor: shop, inn, workshop doors or a house door and windows
            Vector3 g = F * D;
            if (com && !inn)
            {
                if (tudor)
                {
                    Leaded(b, g + Rt * (-0.7f) + Vector3.up * 1.5f, F, Rt, Mathf.Min(1.5f, W - 1.5f), 0.65f);
                    SlabBox(b, g + Rt * (-0.7f) + Vector3.up * 0.75f, F, Rt, Mathf.Min(1.5f, W - 1.5f) + 0.1f, 0.05f, 0f, 0.5f, 6);   // shutter let down as a counter
                }
                else StallFront(b, r, g, F, Rt, -0.6f, Mathf.Min(1.5f, W - 1.4f));
                PlankDoor(b, g, F, Rt, W - 0.75f, 1.0f, 0.42f);
            }
            else if (inn)
            {
                // a carriage entry into the inn yard, the inn door beside it
                SlabBox(b, g + Rt * (-W + 1.5f) + Vector3.up * 1.4f, F, Rt, 1.15f, 1.4f, 0.01f, 0.02f, 8);
                SlabBox(b, g + Rt * (-W + 1.5f) + Vector3.up * 2.85f, F, Rt, 1.3f, 0.1f, 0f, 0.1f, 4);
                foreach (int s in new[] { -1, 1 }) SlabBox(b, g + Rt * (-W + 1.5f + s * 1.22f) + Vector3.up * 1.4f, F, Rt, 0.09f, 1.4f, 0f, 0.1f, 4);
                PlankDoor(b, g, F, Rt, 0.9f, 1.0f, 0.45f);
                if (tudor) Leaded(b, g + Rt * (W - 0.9f) + Vector3.up * 1.5f, F, Rt, 0.5f, 0.55f);
                else Opening(b, g + Rt * (W - 0.9f) + Vector3.up * 1.5f, F, Rt, 0.5f, 0.45f, 2, true);
            }
            else if (ind)
            {
                SlabBox(b, g + Vector3.up * 1.25f, F, Rt, 1.1f, 1.25f, -0.02f, 0.05f, 6);                 // wide doors
                SlabBox(b, g + Vector3.up * 1.25f, F, Rt, 0.03f, 1.25f, 0.05f, 0.08f, 4);
                if (tudor) Leaded(b, g + Rt * (W - 0.8f) + Vector3.up * 1.5f, F, Rt, 0.4f, 0.45f);
                else Opening(b, g + Rt * (W - 0.8f) + Vector3.up * 1.5f, F, Rt, 0.4f, 0.4f, 2, true);
            }
            else
            {
                float dx = r.NextDouble() < 0.5 ? -W * 0.45f : W * 0.45f;
                PlankDoor(b, g, F, Rt, dx, 1.0f, 0.45f);
                if (tudor) Leaded(b, g + Rt * (-dx) + Vector3.up * 1.5f, F, Rt, 0.55f, 0.45f);
                else Opening(b, g + Rt * (-dx) + Vector3.up * 1.5f, F, Rt, 0.45f, 0.4f, 2, true);
            }

            // upper floors: windows (oriels on Tudor merchants' houses)
            y = fh[0];
            for (int f = 1; f < floors; f++)
            {
                float fz = D + f * jet;
                int count = W > 3.5f ? 2 : 1;
                for (int i = 0; i < count; i++)
                {
                    float wx = count == 1 ? 0f : (i == 0 ? -W * 0.48f : W * 0.48f);
                    Vector3 c = new Vector3(wx, y + 1.35f, fz);
                    if (tudor && level == 3 && f == 1 && !brickHouse)
                    {
                        // oriel window on brackets
                        b.Box(new Vector3(wx - 0.75f, y + 0.55f, fz), new Vector3(wx + 0.75f, y + 2.05f, fz + 0.4f), 0, 4);
                        Leaded(b, new Vector3(wx, y + 1.35f, fz + 0.4f), F, Rt, 0.65f, 0.55f);
                        foreach (int s in new[] { -1, 1 }) Beam(b, new Vector3(wx + s * 0.6f, y + 0.0f, fz), new Vector3(wx + s * 0.6f, y + 0.55f, fz + 0.38f), Rt * s, 0.05f, -0.05f, 0.05f, 4);
                    }
                    else if (tudor || brickHouse) Leaded(b, c, F, Rt, 0.55f, 0.45f);
                    else Opening(b, c, F, Rt, 0.42f, 0.38f, 2, true);
                }
                y += fh[f];
            }

            // roof
            if (gableToStreet)
            {
                float rise = W * 1.15f;
                RoofZ(b, W, -D, front, h, rise, 0.3f, 0);
                if (!worn) Frame(b, new Vector3(0f, h, front), F, Rt, W * 0.55f, rise * 0.45f, 0.6f, false, false);   // framing in the gable
                foreach (int s in new[] { -1, 1 }) Beam(b, new Vector3(s * (W + 0.25f), h - 0.2f, front + 0.32f), new Vector3(0f, h + rise + 0.05f, front + 0.32f), F, 0.08f, -0.02f, 0.04f, 4);   // bargeboards
                ridge = h + rise;
                thatch = false;
                if (!ind) { Louvre(b, 0f, ridge - 0.1f); smoke = r.NextDouble() < 0.2; ridge += 0.2f; }
            }
            else
            {
                float rise = brickHouse ? 2.6f : 2.8f;
                TerraceRoof(b, W, -D, front, h, rise, 0.35f, brickHouse ? 5 : 0);
                ridge = h + rise;
                thatch = tudor && res && level == 1 && r.NextDouble() < 0.5;
                if (thatch) ThatchEaves(b, -W, W, -D, front, h - 0.35f * rise / ((D + front) * 0.5f), 0.35f, false);
                RoofRidge(b, -W, W, ridge, (front - D) * 0.5f, thatch);
                // Tudor front gables (cross-gables) breaking the eaves, with bargeboards
                if (tudor && !thatch && level >= 2 && !ind)
                {
                    int gables = W > 3.5f ? 2 : 1;
                    for (int i = 0; i < gables; i++)
                    {
                        float gx = gables == 1 ? 0f : (i == 0 ? -W * 0.5f : W * 0.5f), gw = gables == 1 ? 1.4f : 1.3f;
                        b.Box(new Vector3(gx - gw, h - 0.1f, front - 1.6f), new Vector3(gx + gw, h + 0.9f, front), brickHouse ? 5 : 0, -1);
                        Prism(b, new Vector3(gx, h + 0.9f, front), F, Rt, gw, gw * 1.0f, -1.7f, 0.08f, brickHouse ? 5 : 0);
                        // its roof: two slopes over the prism
                        b.Quad(new Vector3(gx - gw - 0.15f, h + 0.85f, front + 0.2f), new Vector3(gx, h + 0.9f + gw * 1.05f, front + 0.2f), new Vector3(gx, h + 0.9f + gw * 1.05f, front - 1.9f), new Vector3(gx - gw - 0.15f, h + 0.85f, front - 1.9f), new Vector3(-1f, 1f, 0f), 1);
                        b.Quad(new Vector3(gx + gw + 0.15f, h + 0.85f, front - 1.9f), new Vector3(gx, h + 0.9f + gw * 1.05f, front - 1.9f), new Vector3(gx, h + 0.9f + gw * 1.05f, front + 0.2f), new Vector3(gx + gw + 0.15f, h + 0.85f, front + 0.2f), new Vector3(1f, 1f, 0f), 1);
                        if (brickHouse)
                            for (int k = 0; k < 4; k++)   // crow steps
                                foreach (int s in new[] { -1, 1 })
                                    b.Box(new Vector3(gx + s * (gw - k * gw / 4f) - 0.2f, h + 0.9f + k * gw / 4f, front - 0.15f), new Vector3(gx + s * (gw - k * gw / 4f) + 0.2f, h + 0.9f + (k + 1) * gw / 4f + 0.1f, front + 0.12f), 5, 2);
                        else Leaded(b, new Vector3(gx, h + 0.7f, front), F, Rt, 0.45f, 0.35f);
                    }
                }
            }

            // chimneys: none in medieval houses (open hearths); brick stacks in Tudor ones; a stone forge chimney on workshops
            if (tudor)
            {
                int shafts = res ? (level == 1 ? 1 : level == 2 ? 2 : 3) : 2;
                BrickStack(b, CurrentAligned ? W - 0.5f : R(r, -0.6f, 0.6f), CurrentAligned ? 0f : -0.4f, h - 1.5f, ridge + 1.2f, shafts);
            }
            else if (ind) b.Box(new Vector3(W - 1.1f, 0f, -D + 0.3f), new Vector3(W - 0.3f, ridge + 1.4f, -D + 1.1f), 2, 2);

            // signs: an ale-stake for an alehouse, a painted board for an inn or a shop
            if (ale)
            {
                Vector3 s0 = new Vector3(-W + 0.4f, fh[0] + 0.4f, D + jet);
                Beam(b, s0, s0 + F * 1.6f + Vector3.up * 0.2f, Rt, 0.05f, -0.05f, 0.05f, 4);
                b.Box(s0 + F * 1.45f + new Vector3(-0.32f, -0.55f, -0.3f), s0 + F * 1.75f + new Vector3(0.32f, 0.15f, 0.3f), 7, 7);   // the bush
            }
        }

        var go = MakeLod(res ? "Early house L" + level : com ? "Early shop" : "Early workshop", b,
                         new[] { eaPlaster, thatch ? eaThatch : eaTile, eaRubble, ownGlass, eaOak, eaBrick, eaOak, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer farMr);
        if (DevSettings.Has("perf.txt") && watch.ElapsedMilliseconds > 20)
            Debug.Log("[early] era " + era + " " + zone + " L" + level + ": " + watch.ElapsedMilliseconds + " ms");

        // ---- colours ----
        float wear = worn ? 0.75f : 1f;
        Color daub = era == 0 ? (r.NextDouble() < 0.5 ? new Color(0.80f, 0.70f, 0.55f) : new Color(0.92f, 0.86f, 0.74f))   // raw clay, or limewashed
                   : Limewash[r.Next(Limewash.Length)];
        bool blackened = era >= 1 && Eras.On && Eras.Current >= Eras.Victorian && (seed & 3) == 0;   // the Victorians blackened old frames
        Color oak = blackened ? new Color(0.16f, 0.15f, 0.15f) : r.NextDouble() < 0.5 ? new Color(1.35f, 1.28f, 1.2f) : new Color(1.55f, 1.52f, 1.5f);   // brown or silvered oak
        if (blackened) daub = new Color(1.02f, 1.0f, 0.97f);
        Color roof = thatch ? new[] { new Color(1.55f, 1.36f, 1.0f), new Color(1.3f, 1.2f, 1.0f), new Color(1.05f, 1.0f, 0.92f), new Color(1.2f, 1.18f, 1.1f) }[r.Next(4)]   // new golden straw to old grey
                   : new Color(0.74f, 0.73f, 0.74f);                                                                                                         // weathered plain tiles
        Color goods = new[] { new Color(0.62f, 0.2f, 0.16f), new Color(0.75f, 0.6f, 0.25f), new Color(0.3f, 0.42f, 0.22f), new Color(0.24f, 0.32f, 0.5f) }[r.Next(4)];
        if (ale && !com) goods = new Color(0.26f, 0.4f, 0.16f);
        SetPart(mr, 0, daub * wear);
        SetPart(mr, 1, roof * wear);
        SetPart(mr, 2, new Color(1.15f, 1.12f, 1.08f) * wear);
        SetPart(mr, 3, new Color(0.17f, 0.14f, 0.12f));
        SetPart(mr, 4, oak * wear);
        SetPart(mr, 5, new Color(1.3f, 1.12f, 1.02f) * wear);
        SetPart(mr, 6, new Color(1.1f, 1.0f, 0.92f) * wear);
        SetPart(mr, 7, ale ? new Color(0.26f, 0.4f, 0.16f) : goods);
        SetPart(mr, 8, new Color(0.08f, 0.07f, 0.06f));
        CopyColours(mr, farMr);

        if (smoke && !worn) Fx.AddSmoke(go.transform, new Vector3(0f, ridge + 0.3f, 0f));
        if (com && !ale && era >= 1)
        {
            string[] trades = { "CHANDLER", "", "COOK", "BAKER", "WOODMONGER", "MERCER", "SCRIVENER" };
            string name = trades[Mathf.Clamp(kind, 0, trades.Length - 1)];
            if (name.Length > 0) Sign(go, name, new Vector3(0f, 2.75f, 3.08f), 2.2f, 0.32f, new Color(0.3f, 0.2f, 0.12f), new Color(0.95f, 0.85f, 0.6f));
        }
        return go;
    }
}
