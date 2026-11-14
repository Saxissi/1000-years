using UnityEngine;

/// <summary>
/// Public buildings in the style of the era they were built in (docs/research/05_CIVIC.md):
/// the parish church (Norman: nave, chancel and apse with a bellcote, after Kilpeck; medieval: aisled, with a west
/// tower and broach spire; Tudor: a battlemented Perpendicular tower; Georgian: a classical church with a portico and
/// a steeple), the market hall (medieval and Tudor: a timber-framed upper room jettied over an open floor on oak
/// posts, after Thaxted and Ledbury; Georgian: an arcaded market house with an assembly room and a cupola, after
/// Barnard Castle and Martock), and the town hall (Tudor: a close-studded guildhall, after Lavenham; Georgian: a
/// pedimented town hall with a clock and cupola). Victorian and later buildings use the original designs.
/// Mesh parts: 0 walls, 1 roof, 2 dressed stone, 3 windows, 4 oak, 5 brick, 6 doors, 7 lead / copper, 8 dark openings.
/// </summary>
public static partial class BuildingFactory
{
    /// <summary>Set by the service system: the era a public building was built in (-1 = the current era).</summary>
    public static int ServiceEra = -1;

    static GameObject CreateCivicEra(Tool kind, int era)
    {
        var service = ServiceForEra(kind, era);
        if (service != null) return service;
        if (era >= Eras.Victorian) return null;
        if (kind == Tool.Cathedral) return Church(era);
        if (kind == Tool.Castle && era == 0) return MotteAndBailey();
        if (kind == Tool.MarketHall && era >= 1) return EarlyMarketHall(era);
        if (kind == Tool.TownHall && era >= 2) return EarlyTownHall(era);
        return null;
    }

    // ---------------- parts ----------------

    /// <summary>A round-headed window (Norman, Georgian): a stone surround and a semicircular head.</summary>
    static void RoundWindow(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh)
    {
        SlabBox(b, c, n, t, hw + 0.14f, hh, 0f, 0.02f, 2);
        HalfDisc(b, c + Vector3.up * hh, n, t, hw + 0.14f, 0.02f, 2, 10);
        SlabBox(b, c, n, t, hw, hh, 0f, 0.035f, 3);
        HalfDisc(b, c + Vector3.up * hh, n, t, hw, 0.035f, 3, 10);
    }

    /// <summary>A pointed (Gothic) window: a stone surround, a pointed head and a mullion.</summary>
    static void Lancet(Builder b, Vector3 c, Vector3 n, Vector3 t, float hw, float hh)
    {
        Vector3 top = c + Vector3.up * hh;
        SlabBox(b, c, n, t, hw + 0.14f, hh, 0f, 0.02f, 2);
        b.Tri(top - t * (hw + 0.14f) + n * 0.02f, top + t * (hw + 0.14f) + n * 0.02f, top + Vector3.up * (hw * 1.5f + 0.2f) + n * 0.02f, n, 2);
        SlabBox(b, c, n, t, hw, hh, 0f, 0.035f, 3);
        b.Tri(top - t * hw + n * 0.035f, top + t * hw + n * 0.035f, top + Vector3.up * (hw * 1.5f) + n * 0.035f, n, 3);
        if (hw > 0.45f) SlabBox(b, c + Vector3.up * 0.2f, n, t, 0.04f, hh + 0.2f, 0f, 0.06f, 2);
    }

    /// <summary>A cone or pyramid roof (apse, spire, cupola): 'sides' faces from a ring of radius rad at height y up to an apex.</summary>
    static void Cone(Builder b, Vector3 c, float rad, float y, float rise, int sides, int part, float startAngle = 0f)
    {
        Vector3 apex = new Vector3(c.x, y + rise, c.z);
        for (int i = 0; i < sides; i++)
        {
            float a0 = startAngle + i * Mathf.PI * 2f / sides, a1 = startAngle + (i + 1) * Mathf.PI * 2f / sides;
            Vector3 p0 = new Vector3(c.x + Mathf.Cos(a0) * rad, y, c.z + Mathf.Sin(a0) * rad);
            Vector3 p1 = new Vector3(c.x + Mathf.Cos(a1) * rad, y, c.z + Mathf.Sin(a1) * rad);
            Vector3 mid = (p0 + p1) * 0.5f - new Vector3(c.x, y, c.z);
            b.Tri(p0, p1, apex, mid + Vector3.up * (rad * rad / Mathf.Max(0.1f, rise)), part);
        }
    }

    /// <summary>An arcade bay: the wall above a round arch between x0 and x1 (on the face at z = zf, depth d into
    /// the building), from the arch up to 'top'; the arch soffit underneath, and a stone ring.</summary>
    static void ArcadeBay(Builder b, float x0, float x1, float zf, float d, float spring, float top, int wallPart)
    {
        float r = (x1 - x0) * 0.5f, cx = (x0 + x1) * 0.5f;
        const int m = 8;
        for (int i = 0; i < m; i++)
        {
            float a0 = Mathf.PI * i / m, a1 = Mathf.PI * (i + 1) / m;
            float xa = cx + Mathf.Cos(a0) * r, xb = cx + Mathf.Cos(a1) * r;
            float ya = spring + Mathf.Sin(a0) * r, yb = spring + Mathf.Sin(a1) * r;
            // the wall above this slice of the arch, front and back faces
            b.Quad(new Vector3(xa, ya, zf), new Vector3(xb, yb, zf), new Vector3(xb, top, zf), new Vector3(xa, top, zf), Vector3.forward, wallPart);
            b.Quad(new Vector3(xb, yb, zf - d), new Vector3(xa, ya, zf - d), new Vector3(xa, top, zf - d), new Vector3(xb, top, zf - d), Vector3.back, wallPart);
            // the soffit (underside of the arch)
            b.Quad(new Vector3(xa, ya, zf), new Vector3(xa, ya, zf - d), new Vector3(xb, yb, zf - d), new Vector3(xb, yb, zf), Vector3.down, 2);
            // the stone ring
            float ra = r + 0.22f;
            b.Quad(new Vector3(xa, ya, zf + 0.03f), new Vector3(xb, yb, zf + 0.03f), new Vector3(cx + Mathf.Cos(a1) * ra, spring + Mathf.Sin(a1) * ra, zf + 0.03f), new Vector3(cx + Mathf.Cos(a0) * ra, spring + Mathf.Sin(a0) * ra, zf + 0.03f), Vector3.forward, 2);
        }
    }

    static GameObject CivicFinish(string name, Builder b, Material wall, Material roof, Color wallC, Color roofC, Color stoneC, Color oakC, Color doorC, Color leadC)
    {
        var go = MakeLod(name, b, new[] { wall, roof, geoAshlar, ownGlass, eaOak, eaBrick, eaOak, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer far);
        SetPart(mr, 0, wallC); SetPart(mr, 1, roofC); SetPart(mr, 2, stoneC); SetPart(mr, 3, new Color(0.22f, 0.24f, 0.28f));
        SetPart(mr, 4, oakC); SetPart(mr, 5, new Color(1.3f, 1.12f, 1.02f)); SetPart(mr, 6, doorC); SetPart(mr, 7, leadC); SetPart(mr, 8, new Color(0.07f, 0.065f, 0.06f));
        CopyColours(mr, far);
        return go;
    }

    // ---------------- the parish church ----------------

    static GameObject Church(int era)
    {
        EarlyInit();
        var b = new Builder();
        const float below = -1.5f;
        Vector3 F = Vector3.forward, Rt = Vector3.right, Bk = Vector3.back, Lt = Vector3.left;
        Color stoneSlate = new Color(1.25f, 1.18f, 1.08f);

        if (era == 0)
        {
            // Norman: nave, narrower chancel, a round apse; small round-headed windows; a carved south doorway; a bellcote
            float nh = 6.4f, ch = 5.2f;
            b.Box(new Vector3(-10f, below, -3.6f), new Vector3(4f, nh, 3.6f), 0, -1);
            b.Gable(new Vector3(-10f, below, -3.6f), new Vector3(4f, nh, 3.6f), 4.2f, 0.3f);
            b.Box(new Vector3(4f, below, -2.7f), new Vector3(9f, ch, 2.7f), 0, -1);
            b.Gable(new Vector3(4f, below, -2.7f), new Vector3(9f, ch, 2.7f), 3.1f, 0.25f);
            b.Cyl(new Vector3(9f, 0f, 0f), 2.7f, below, ch, 14, 0, -1);
            Cone(b, new Vector3(9f, 0f, 0f), 2.95f, ch - 0.15f, 2.6f, 14, 1);
            b.Box(new Vector3(-10.1f, below, -3.7f), new Vector3(9f, 0.5f, 3.7f), 2, 2);                       // plinth
            foreach (var sz in new[] { 1f, -1f })
            {
                Vector3 n = sz > 0 ? F : Bk, t = sz > 0 ? Rt : Lt;
                for (float x = -8f; x <= 2.5f; x += 3.4f) RoundWindow(b, new Vector3(x, 3.6f, sz * 3.6f), n, t, 0.28f, 0.6f);
                RoundWindow(b, new Vector3(6.5f, 3.1f, sz * 2.7f), n, t, 0.26f, 0.5f);
                for (float x = -10f; x <= 4f; x += 4.65f) b.Box(new Vector3(x - 0.3f, 0f, sz * 3.6f - 0.15f), new Vector3(x + 0.3f, nh, sz * 3.6f + 0.15f), 2, 2);   // flat buttresses
            }
            // the south doorway: an arch of several carved orders
            Vector3 dw = new Vector3(-6.3f, 0f, 3.6f);
            for (int k = 3; k >= 0; k--) HalfDisc(b, dw + Vector3.up * 2.4f, F, Rt, 0.75f + k * 0.2f, 0.02f + (3 - k) * 0.03f, k % 2 == 0 ? 2 : 0, 12);
            foreach (int s in new[] { -1, 1 }) SlabBox(b, dw + Rt * (s * 0.95f) + Vector3.up * 1.2f, F, Rt, 0.2f, 1.2f, 0f, 0.12f, 2);
            SlabBox(b, dw + Vector3.up * 1.2f, F, Rt, 0.75f, 1.2f, 0f, 0.14f, 6);
            HalfDisc(b, dw + Vector3.up * 2.4f, F, Rt, 0.75f, 0.14f, 2, 12);                                 // the carved tympanum
            // west end: a round window and the bellcote on the gable
            RoundWindow(b, new Vector3(-10f, 4.2f, 0f), Lt, F, 0.3f, 0.5f);
            b.Box(new Vector3(-10.3f, nh + 3.6f, -0.9f), new Vector3(-9.7f, nh + 5.6f, 0.9f), 0, 2);
            foreach (float z in new[] { -0.45f, 0.45f }) SlabBox(b, new Vector3(-10.3f, nh + 4.6f, z), Lt, F, 0.25f, 0.45f, -0.01f, 0.02f, 8);
            b.Box(new Vector3(-10.4f, nh + 5.6f, -1.0f), new Vector3(-9.6f, nh + 5.8f, 1.0f), 2, 2);
            return CivicFinish("Norman church", b, eaRubble, ownSlate, new Color(1.12f, 1.08f, 1.02f), stoneSlate, new Color(1.0f, 0.97f, 0.9f), new Color(1.2f, 1.1f, 1.0f), new Color(0.9f, 0.82f, 0.74f), new Color(0.6f, 0.62f, 0.65f));
        }

        if (era <= 2)
        {
            // medieval and Tudor: nave with lean-to aisles, a chancel, a south porch, a west tower
            Material wall = PbrOr("Sandstone", new Vector2(1.5f, 3f), eaRubble);
            float nh = 8.2f, ah = 5.2f, chh = 7f;
            b.Box(new Vector3(-9f, below, -3.4f), new Vector3(5f, nh, 3.4f), 0, -1);
            b.Gable(new Vector3(-9f, below, -3.4f), new Vector3(5f, nh, 3.4f), 3.6f, 0.3f);
            foreach (var sz in new[] { 1f, -1f })
            {
                Vector3 n = sz > 0 ? F : Bk, t = sz > 0 ? Rt : Lt;
                b.Box(new Vector3(-9f, below, sz > 0 ? 3.4f : -6.4f), new Vector3(5f, ah, sz > 0 ? 6.4f : -3.4f), 0, -1);
                b.Quad(new Vector3(-9.2f, ah, sz * 6.7f), new Vector3(5.2f, ah, sz * 6.7f), new Vector3(5.2f, nh - 1.6f, sz * 3.4f), new Vector3(-9.2f, nh - 1.6f, sz * 3.4f), new Vector3(0f, 3f, sz * 2.6f), 1);   // aisle roof
                for (float x = -7.3f; x <= 3.6f; x += 3.5f)
                {
                    Lancet(b, new Vector3(x, 2.5f, sz * 6.4f), n, t, era == 2 ? 0.7f : 0.45f, 1.3f);
                    Lancet(b, new Vector3(x, nh - 0.9f, sz * 3.4f), n, t, 0.35f, 0.35f);                          // clerestory
                    b.Box(new Vector3(x + 1.5f, below, sz * 6.4f - 0.35f), new Vector3(x + 2.0f, ah + 0.4f, sz * 6.4f + 0.35f), 0, 2);   // buttress
                }
            }
            b.Box(new Vector3(5f, below, -2.9f), new Vector3(11.5f, chh, 2.9f), 0, -1);
            b.Gable(new Vector3(5f, below, -2.9f), new Vector3(11.5f, chh, 2.9f), 3.0f, 0.25f);
            foreach (var sz in new[] { 1f, -1f }) Lancet(b, new Vector3(8.3f, 3.0f, sz * 2.9f), sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.45f, 1.4f);
            Lancet(b, new Vector3(11.5f, 3.2f, 0f), Rt, Bk, 1.1f, 1.8f);                                         // east window
            // south porch with a pointed doorway
            b.Box(new Vector3(-6.5f, below, 6.4f), new Vector3(-3.7f, 3.6f, 8.6f), 0, -1);
            RoofZ(b, 1.4f, 6.4f, 8.6f, 3.6f, 1.6f, 0.15f, 0);
            Lancet(b, new Vector3(-5.1f, 1.2f, 8.6f), F, Rt, 0.6f, 1.2f);
            SlabBox(b, new Vector3(-5.1f, 1.2f, 8.6f), F, Rt, 0.55f, 1.2f, 0.035f, 0.05f, 8);
            // west tower
            float tx0 = -14f, tx1 = -9f, tz = 2.5f, th = 18f;
            b.Box(new Vector3(tx0, below, -tz), new Vector3(tx1, th, tz), 0, -1);
            foreach (float y in new[] { 6f, 12f }) b.Box(new Vector3(tx0 - 0.1f, y, -tz - 0.1f), new Vector3(tx1 + 0.1f, y + 0.25f, tz + 0.1f), 2, 2);
            foreach (var face in new[] { (F, Rt, new Vector3((tx0 + tx1) * 0.5f, 0f, tz)), (Lt, F, new Vector3(tx0, 0f, 0f)), (Bk, Lt, new Vector3((tx0 + tx1) * 0.5f, 0f, -tz)) })
            {
                Lancet(b, face.Item3 + Vector3.up * (th - 3.0f), face.Item1, face.Item2, 0.55f, 1.0f);           // belfry openings
                SlabBox(b, face.Item3 + Vector3.up * (th - 3.0f), face.Item1, face.Item2, 0.5f, 0.95f, 0.035f, 0.05f, 8);
            }
            Lancet(b, new Vector3(tx0, 3.5f, 0f), Lt, F, 0.8f, 1.6f);                                            // great west window
            foreach (int sx in new[] { 0, 1 }) foreach (int sz in new[] { -1, 1 })
                b.Box(new Vector3(sx == 0 ? tx0 - 0.4f : tx1 - 0.2f, below, sz * tz - 0.4f), new Vector3(sx == 0 ? tx0 + 0.2f : tx1 + 0.4f, th - 4f, sz * tz + 0.4f), 0, 2);   // corner buttresses
            if (era == 1)
            {
                // a broach spire
                Cone(b, new Vector3((tx0 + tx1) * 0.5f, 0f, 0f), 3.45f, th, 13f, 8, 1, Mathf.PI / 8f);
            }
            else
            {
                // Perpendicular: battlements and four corner pinnacles
                b.Box(new Vector3(tx0 - 0.15f, th, -tz - 0.15f), new Vector3(tx1 + 0.15f, th + 0.3f, tz + 0.15f), 2, 2);
                for (float x = tx0; x <= tx1 - 0.4f; x += 0.9f)
                    foreach (int sz in new[] { -1, 1 }) b.Box(new Vector3(x, th + 0.3f, sz * tz - 0.25f), new Vector3(x + 0.5f, th + 1.1f, sz * tz + 0.25f), 2, 2);
                for (float z = -tz; z <= tz - 0.4f; z += 0.9f)
                    foreach (float x in new[] { tx0, tx1 }) b.Box(new Vector3(x - 0.25f, th + 0.3f, z), new Vector3(x + 0.25f, th + 1.1f, z + 0.5f), 2, 2);
                foreach (float x in new[] { tx0, tx1 }) foreach (int sz in new[] { -1, 1 })
                {
                    b.Box(new Vector3(x - 0.3f, th, sz * tz - 0.3f), new Vector3(x + 0.3f, th + 1.8f, sz * tz + 0.3f), 2, 2);
                    Cone(b, new Vector3(x, 0f, sz * tz), 0.35f, th + 1.8f, 1.4f, 4, 2, Mathf.PI / 4f);
                }
            }
            return CivicFinish(era == 1 ? "Parish church" : "Parish church (Perpendicular)", b, wall, ownSlate, new Color(1.08f, 1.05f, 1.0f), stoneSlate, new Color(1.02f, 1.0f, 0.95f), new Color(1.2f, 1.1f, 1.0f), new Color(0.9f, 0.82f, 0.74f), new Color(0.6f, 0.62f, 0.65f));
        }

        {
            // Georgian: a classical brick box with tall round-headed windows, a portico, and a west steeple
            float h = 9.5f;
            b.Box(new Vector3(-9f, below, -5f), new Vector3(6f, h, 5f), 5, -1);
            b.Box(new Vector3(-9.15f, h - 0.4f, -5.15f), new Vector3(6.15f, h, 5.15f), 2, 2);                    // cornice
            b.Gable(new Vector3(-9f, below, -5f), new Vector3(6f, h, 5f), 2.6f, 0.2f);
            b.Box(new Vector3(-9.1f, below, -5.1f), new Vector3(6.1f, 0.7f, 5.1f), 2, 2);
            foreach (var sz in new[] { 1f, -1f })
            {
                Vector3 n = sz > 0 ? F : Bk, t = sz > 0 ? Rt : Lt;
                for (float x = -7.2f; x <= 4.5f; x += 2.9f)
                {
                    if (sz > 0 && Mathf.Abs(x + 1.4f) < 2.5f) continue;     // behind the portico
                    RoundWindow(b, new Vector3(x, 2.4f, sz * 5f), n, t, 0.42f, 0.8f);
                    RoundWindow(b, new Vector3(x, 6.4f, sz * 5f), n, t, 0.45f, 1.1f);
                }
            }
            // portico: four columns and a pediment
            float px = -1.4f;
            b.Box(new Vector3(px - 3.4f, 0f, 5f), new Vector3(px + 3.4f, 0.6f, 7.9f), 2, 2);
            foreach (float x in new[] { -2.6f, -0.9f, 0.9f, 2.6f }) b.Cyl(new Vector3(px + x, 0f, 7.3f), 0.32f, 0.6f, 6.6f, 12, 2, 2);
            b.Box(new Vector3(px - 3.3f, 6.6f, 5f), new Vector3(px + 3.3f, 7.5f, 7.8f), 2, 2);
            Prism(b, new Vector3(px, 7.5f, 7.8f), F, Rt, 3.4f, 1.6f, -2.9f, 0.05f, 2);
            SlabBox(b, new Vector3(px, 1.95f, 5f), F, Rt, 0.75f, 1.35f, 0f, 0.06f, 6);
            HalfDisc(b, new Vector3(px, 3.3f, 5f), F, Rt, 0.75f, 0.06f, 3, 10);
            // west steeple: a square tower in stages, an open belfry, an octagonal lantern and a slender spire
            float tx = -10.8f, tz = 2.2f;
            b.Box(new Vector3(tx - 2.2f, below, -tz), new Vector3(tx + 2.2f, h + 3.5f, tz), 5, -1);
            b.Box(new Vector3(tx - 2.35f, h + 3.5f, -tz - 0.15f), new Vector3(tx + 2.35f, h + 3.9f, tz + 0.15f), 2, 2);
            b.Box(new Vector3(tx - 1.8f, h + 3.9f, -1.8f), new Vector3(tx + 1.8f, h + 7.6f, 1.8f), 2, -1);
            foreach (var face in new[] { (F, Rt, new Vector3(tx, 0f, 1.8f)), (Lt, F, new Vector3(tx - 1.8f, 0f, 0f)), (Bk, Lt, new Vector3(tx, 0f, -1.8f)), (Rt, Bk, new Vector3(tx + 1.8f, 0f, 0f)) })
            {
                SlabBox(b, face.Item3 + Vector3.up * (h + 5.4f), face.Item1, face.Item2, 0.55f, 1.0f, 0f, 0.03f, 8);
                HalfDisc(b, face.Item3 + Vector3.up * (h + 6.4f), face.Item1, face.Item2, 0.55f, 0.03f, 8, 8);
                SlabBox(b, face.Item3 + Vector3.up * 7.2f, face.Item1, face.Item2, 0.45f, 0.75f, 0f, 0.035f, 3);   // clock or window
            }
            b.Box(new Vector3(tx - 1.95f, h + 7.6f, -1.95f), new Vector3(tx + 1.95f, h + 8.0f, 1.95f), 2, 2);
            b.Cyl(new Vector3(tx, 0f, 0f), 1.3f, h + 8.0f, h + 10.6f, 8, 2, 2);
            Cone(b, new Vector3(tx, 0f, 0f), 1.35f, h + 10.6f, 6.5f, 8, 7, Mathf.PI / 8f);
            return CivicFinish("Georgian church", b, geoBrick, ownSlate, new Color(1.4f, 1.3f, 1.24f), new Color(1.35f, 1.42f, 1.58f), new Color(1.02f, 1.04f, 1.08f), new Color(1.2f, 1.1f, 1.0f), new Color(0.12f, 0.12f, 0.13f), new Color(0.62f, 0.66f, 0.7f));
        }
    }

    // ---------------- the market hall ----------------

    static GameObject EarlyMarketHall(int era)
    {
        EarlyInit();
        var b = new Builder();
        const float below = -1.5f;
        Vector3 F = Vector3.forward, Rt = Vector3.right, Bk = Vector3.back, Lt = Vector3.left;
        b.Box(new Vector3(-9.3f, -0.6f, -5.3f), new Vector3(9.3f, 0.12f, 5.3f), 2, 2);                          // flagged floor

        if (era <= 2)
        {
            // an upper room, jettied on every side, over an open market floor on oak posts
            float fl = 3.0f, top = 6.2f, jet = 0.5f;
            for (float x = -7.5f; x <= 7.6f; x += 2.5f)
                foreach (float z in new[] { -3.8f, 0f, 3.8f })
                {
                    if (z == 0f && Mathf.Abs(x) > 6f) continue;
                    b.Box(new Vector3(x - 0.17f, 0.12f, z - 0.17f), new Vector3(x + 0.17f, fl, z + 0.17f), 4, 4);
                    if (Mathf.Abs(z) > 1f) Beam(b, new Vector3(x, fl - 0.9f, z), new Vector3(x + (x < 0 ? 0.7f : -0.7f), fl - 0.05f, z), z > 0 ? F : Bk, 0.07f, -0.08f, 0.08f, 4);   // brackets
                }
            b.Box(new Vector3(-8f - jet, fl - 0.2f, -4.3f - jet), new Vector3(8f + jet, fl, 4.3f + jet), 4, 4);   // floor frame
            b.Box(new Vector3(-8f - jet, fl, -4.3f - jet), new Vector3(8f + jet, top, 4.3f + jet), 0, -1);
            float gap = era == 2 ? 0.36f : 0.6f;
            Frame(b, new Vector3(0f, fl, 4.3f + jet), F, Rt, 8f + jet, top - fl, gap, era == 1, false);
            Frame(b, new Vector3(0f, fl, -4.3f - jet), Bk, Lt, 8f + jet, top - fl, gap, era == 1, false);
            Frame(b, new Vector3(8f + jet, fl, 0f), Rt, Bk, 4.3f + jet, top - fl, gap, era == 1, false);
            Frame(b, new Vector3(-8f - jet, fl, 0f), Lt, F, 4.3f + jet, top - fl, gap, era == 1, false);
            foreach (float x in new[] { -5.5f, -2f, 2f, 5.5f })
                foreach (var sz in new[] { 1f, -1f })
                {
                    Vector3 c = new Vector3(x, fl + 1.6f, sz * (4.3f + jet));
                    if (era == 2) Leaded(b, c, sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.7f, 0.55f);
                    else Opening(b, c, sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.55f, 0.5f, 3, false);
                }
            Hip(b, -8f - jet, 8f + jet, -4.3f - jet, 4.3f + jet, top, 3.4f, 0.4f);
            if (era == 2) b.Box(new Vector3(-0.9f, top + 2.6f, -0.9f), new Vector3(0.9f, top + 4.2f, 0.9f), 4, -1);   // a little bell turret
            if (era == 2) Cone(b, Vector3.zero, 1.15f, top + 4.2f, 1.4f, 4, 1, Mathf.PI / 4f);
            // an outside stair up to the room, and stalls under the hall
            b.Box(new Vector3(8.5f, 0.12f, -3.2f), new Vector3(9.4f, fl, -1.6f), 4, 6);
            for (int i = 0; i < 5; i++) b.Box(new Vector3(-6f + i * 3f, 0.12f, -1.0f), new Vector3(-4.8f + i * 3f, 0.95f, 1.0f), 4, 7);
            return CivicFinish(era == 1 ? "Medieval market hall" : "Tudor market house", b, eaPlaster, eaTile, new Color(1.0f, 0.96f, 0.88f), new Color(0.74f, 0.73f, 0.74f), new Color(1.1f, 1.08f, 1.02f), new Color(1.35f, 1.28f, 1.2f), new Color(1.1f, 1.0f, 0.92f), new Color(0.62f, 0.22f, 0.16f));
        }

        {
            // Georgian market house: an open arcade below, an assembly room above, a hipped roof with a cupola
            float fl = 3.6f, top = 7.6f, W = 8.6f, D = 4.6f;
            const int bays = 5;
            float bw = 2f * W / bays;
            for (int i = 0; i <= bays; i++)
            {
                float x = -W + i * bw;
                foreach (float z in new[] { -D, D }) b.Box(new Vector3(x - 0.35f, 0.12f, z - 0.35f), new Vector3(x + 0.35f, fl, z + 0.35f), 2, 2);   // piers
            }
            foreach (float x in new[] { -W, W }) b.Box(new Vector3(x - 0.35f, 0.12f, -0.35f), new Vector3(x + 0.35f, fl, 0.35f), 2, 2);
            for (int i = 0; i < bays; i++)
            {
                float x0 = -W + i * bw + 0.35f, x1 = -W + (i + 1) * bw - 0.35f;
                ArcadeBay(b, x0, x1, D + 0.35f, 0.7f, 1.9f, fl, 5);
                // the back face of the back arcade (seen from behind)
                ArcadeBay(b, x0, x1, -D + 0.35f, 0.7f, 1.9f, fl, 5);
            }
            b.Box(new Vector3(-W - 0.35f, fl, -D - 0.35f), new Vector3(W + 0.35f, top, D + 0.35f), 5, -1);
            b.Box(new Vector3(-W - 0.45f, fl - 0.1f, -D - 0.45f), new Vector3(W + 0.45f, fl + 0.15f, D + 0.45f), 2, 2);   // band
            b.Box(new Vector3(-W - 0.5f, top - 0.3f, -D - 0.5f), new Vector3(W + 0.5f, top, D + 0.5f), 2, 2);             // cornice
            var r = new System.Random(17);
            for (int i = 0; i < bays; i++)
                foreach (var sz in new[] { 1f, -1f })
                    Sash(b, r, new Vector3(-W + (i + 0.5f) * bw, fl + 2.0f, sz * (D + 0.35f)), sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.5f, 1.15f, true, false);
            // a pediment with a clock over the middle bay
            Prism(b, new Vector3(0f, top, D + 0.35f), F, Rt, bw * 0.9f, 1.3f, -0.4f, 0.1f, 2);
            b.Cyl(new Vector3(0f, 0f, D + 0.5f), 0.45f, top + 0.15f, top + 0.16f, 12, 2, 2);
            Hip(b, -W - 0.35f, W + 0.35f, -D - 0.35f, D + 0.35f, top, 2.6f, 0.3f);
            b.Cyl(new Vector3(0f, 0f, 0f), 0.95f, top + 2.2f, top + 4.0f, 8, 4, 4);                                 // cupola
            Cone(b, Vector3.zero, 1.15f, top + 4.0f, 1.6f, 8, 7, Mathf.PI / 8f);
            b.Box(new Vector3(-0.04f, top + 5.6f, -0.04f), new Vector3(0.04f, top + 6.6f, 0.04f), 7, 7);            // weathervane
            for (int i = 0; i < 5; i++) b.Box(new Vector3(-6f + i * 3f, 0.12f, -1.0f), new Vector3(-4.8f + i * 3f, 0.95f, 1.0f), 4, 7);
            return CivicFinish("Georgian market house", b, geoBrick, ownSlate, new Color(1.4f, 1.3f, 1.24f), new Color(1.35f, 1.42f, 1.58f), new Color(1.02f, 1.04f, 1.08f), new Color(0.95f, 0.95f, 0.92f), new Color(0.1f, 0.18f, 0.13f), new Color(0.42f, 0.66f, 0.56f));
        }
    }

    // ---------------- the town hall ----------------

    static GameObject EarlyTownHall(int era)
    {
        EarlyInit();
        var b = new Builder();
        const float below = -1.5f;
        Vector3 F = Vector3.forward, Rt = Vector3.right, Bk = Vector3.back, Lt = Vector3.left;
        if (era == 2)
        {
            // Tudor guildhall: two close-studded storeys, the upper jettied, a porch, oriel windows, a tiled roof with a cross gable
            float fl = 3.0f, top = 6.0f, W = 8.5f, D = 4.0f, jet = 0.45f;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, fl, D), 0, -1);
            b.Box(new Vector3(-W - 0.05f, below, -D - 0.05f), new Vector3(W + 0.05f, 0.4f, D + 0.05f), 2, 2);
            b.Box(new Vector3(-W, fl, -D), new Vector3(W, top, D + jet), 0, -1);
            b.Box(new Vector3(-W, fl - 0.02f, D + jet - 0.04f), new Vector3(W, fl + 0.2f, D + jet + 0.06f), 4, 4);
            Frame(b, new Vector3(0f, 0.4f, D), F, Rt, W, fl - 0.4f, 0.34f, false, false);
            Frame(b, new Vector3(0f, fl + 0.2f, D + jet), F, Rt, W, top - fl - 0.2f, 0.34f, false, false);
            Frame(b, new Vector3(0f, 0f, -D), Bk, Lt, W, top, 0.5f, true, true);
            foreach (int s in new[] { -1, 1 }) Frame(b, new Vector3(s * W, 0f, 0f), s > 0 ? Rt : Lt, s > 0 ? Bk : F, D, top, 0.5f, true, true);
            foreach (float x in new[] { -5.5f, 5.5f })
            {
                Leaded(b, new Vector3(x, 1.7f, D), F, Rt, 1.0f, 0.55f);
                b.Box(new Vector3(x - 1.1f, fl + 0.6f, D + jet), new Vector3(x + 1.1f, fl + 2.3f, D + jet + 0.45f), 0, 4);   // oriel
                Leaded(b, new Vector3(x, fl + 1.45f, D + jet + 0.45f), F, Rt, 0.95f, 0.6f);
            }
            Leaded(b, new Vector3(-1.9f, fl + 1.5f, D + jet), F, Rt, 0.7f, 0.55f);
            Leaded(b, new Vector3(1.9f, fl + 1.5f, D + jet), F, Rt, 0.7f, 0.55f);
            // the porch with a room over it
            b.Box(new Vector3(-1.3f, below, D), new Vector3(1.3f, top - 0.4f, D + 2.2f), 0, -1);
            Frame(b, new Vector3(0f, 0f, D + 2.2f), F, Rt, 1.3f, top - 0.4f, 0.34f, false, false);
            SlabBox(b, new Vector3(0f, 1.15f, D + 2.2f), F, Rt, 0.6f, 1.15f, 0.06f, 0.09f, 6);
            RoofZ(b, 1.4f, D, D + 2.3f, top - 0.4f, 1.8f, 0.2f, 0);
            TerraceRoof(b, W, -D, D + jet, top, 3.2f, 0.35f, 0);
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * W - 0.4f, top - 1f, -0.5f), new Vector3(s * W + 0.4f, top + 3.8f, 0.5f), 5, 5);   // brick end stacks
            BrickStack(b, 0f, -0.6f, top - 1f, top + 4.2f, 3);
            return CivicFinish("Guildhall", b, eaPlaster, eaTile, new Color(1.0f, 0.96f, 0.88f), new Color(0.74f, 0.73f, 0.74f), new Color(1.1f, 1.08f, 1.02f), new Color(1.35f, 1.28f, 1.2f), new Color(1.1f, 1.0f, 0.92f), new Color(0.6f, 0.62f, 0.65f));
        }

        {
            // Georgian town hall: a rusticated stone ground floor, a brick upper floor with tall sashes, a central
            // pediment with a clock, a hipped roof and a cupola; steps up to a fanlit door
            float fl = 3.6f, top = 8.4f, W = 8.6f, D = 5.0f;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, fl, D), 2, -1);
            for (float y = 0.5f; y < fl; y += 0.6f) b.Box(new Vector3(-W - 0.02f, y, -D - 0.02f), new Vector3(W + 0.02f, y + 0.05f, D + 0.02f), 8, 8);   // rustication joints
            b.Box(new Vector3(-W, fl, -D), new Vector3(W, top, D), 5, -1);
            b.Box(new Vector3(-W - 0.1f, fl - 0.1f, -D - 0.1f), new Vector3(W + 0.1f, fl + 0.15f, D + 0.1f), 2, 2);
            b.Box(new Vector3(-W - 0.3f, top - 0.3f, -D - 0.3f), new Vector3(W + 0.3f, top, D + 0.3f), 2, 2);
            Quoins(b, W, D, top);
            var r = new System.Random(23);
            for (int i = 0; i < 5; i++)
            {
                float x = -W + (i + 0.5f) * (2f * W / 5f);
                foreach (var sz in new[] { 1f, -1f })
                {
                    Vector3 n = sz > 0 ? F : Bk, t = sz > 0 ? Rt : Lt;
                    Sash(b, r, new Vector3(x, fl + 2.1f, sz * D), n, t, 0.55f, 1.3f, true, false);
                    if (!(sz > 0 && i == 2)) RoundWindow(b, new Vector3(x, 1.6f, sz * D), n, t, 0.45f, 0.6f);
                }
            }
            GDoor(b, new Vector3(0f, 0f, D), F, Rt, 0f, 3);
            Prism(b, new Vector3(0f, top, D + 0.3f), F, Rt, 3.4f, 1.5f, -0.5f, 0.05f, 2);
            b.Cyl(new Vector3(0f, 0f, D + 0.4f), 0.55f, top + 0.05f, top + 0.06f, 12, 2, 2);
            SlabBox(b, new Vector3(0f, top + 0.6f, D + 0.36f), F, Rt, 0.5f, 0.5f, 0f, 0.03f, 4);                    // clock face
            Hip(b, -W - 0.3f, W + 0.3f, -D - 0.3f, D + 0.3f, top, 2.8f, 0.2f);
            b.Box(new Vector3(-1.2f, top + 2.2f, -1.2f), new Vector3(1.2f, top + 3.0f, 1.2f), 2, 2);
            b.Cyl(Vector3.zero, 0.95f, top + 3.0f, top + 4.8f, 8, 4, 4);
            Cone(b, Vector3.zero, 1.15f, top + 4.8f, 1.8f, 8, 7, Mathf.PI / 8f);
            b.Box(new Vector3(-0.04f, top + 6.6f, -0.04f), new Vector3(0.04f, top + 7.6f, 0.04f), 7, 7);
            return CivicFinish("Georgian town hall", b, geoBrick, ownSlate, new Color(1.4f, 1.3f, 1.24f), new Color(1.35f, 1.42f, 1.58f), new Color(1.02f, 1.04f, 1.08f), new Color(0.95f, 0.95f, 0.92f), new Color(0.1f, 0.12f, 0.2f), new Color(0.42f, 0.66f, 0.56f));
        }
    }
}
