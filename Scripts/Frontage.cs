using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Streets that are not square to the grid get proper building lines. Plots are still 8 m cells (saves, records and
/// services all use them), but where the nearest road runs at an angle or bends, a cell's building no longer sits at
/// the cell's centre: it stands on a line parallel to the street (the frontage, or a row behind it), turned square to
/// the street, and stretched along it until it meets its neighbours. So an angled or curved street gets a
/// continuous built frontage, like a real English street, instead of a saw-tooth of separate houses.
/// At a corner the building on one street (the "owner", decided the same way from both sides) runs on to the cross
/// street's building line, showing its side to it; the cross street's houses stop behind it.
/// Everything here is worked out from the roads and the zoned cells, never from the buildings themselves, so it does
/// not change when houses are built or knocked down, and nothing new needs saving.
/// </summary>
public static class Frontage
{
    public struct Pose
    {
        public Vector3 pos;      // where the building's centre goes (ground height looked up)
        public float yaw;        // facing the street
        public float width;      // frontage along the street, metres
        public int row;          // 0 = on the street, 1, 2 = rows behind
    }

    const float Cell = 8f;
    /// <summary>Road centre-line to the centre of a front-row building (road 4 m, pavement 2.2 m, a small forecourt,
    /// then half a house): the same distance a cell beside a grid-square road has.</summary>
    public const float Line = 10.2f;
    const float RowGap = 8f;             // one row behind another
    const float HalfDepth = 3.5f;        // half the depth of a typical house
    const float DesignWidth = 7.92f;     // the width the town houses are built for (a full 8 m plot)
    const float MinGap = 4.6f;           // two plots closer than this along the street would overlap: one goes back a row
    const float MaxWidth = 11.5f, MinWidth = 4.6f;
    const float CornerReach = 13f;       // how far a corner house may run on to meet a cross street

    // ---------------------------------------------------------------- roads

    struct Hit { public Vector3 at, tangent; public float dist; public int path; }

    // segments bucketed on a 24 m grid, rebuilt whenever the road network changes
    const float Bucket = 24f;
    static readonly Dictionary<Vector2Int, List<Vector2Int>> buckets = new Dictionary<Vector2Int, List<Vector2Int>>();
    static int signature = int.MinValue;

    static int Signature()
    {
        unchecked
        {
            var paths = GameState.roadPaths;
            int h = paths.Count * 7919;
            foreach (var pts in paths)
                if (pts != null && pts.Length > 0)
                    h = h * 31 + pts.Length * 17 + Mathf.RoundToInt(pts[0].x * 10f) * 3 + Mathf.RoundToInt(pts[pts.Length - 1].z * 10f);
            return h;
        }
    }

    static void Index()
    {
        int sig = Signature();
        if (sig == signature) return;
        signature = sig;
        buckets.Clear();
        var paths = GameState.roadPaths;
        for (int i = 0; i < paths.Count; i++)
        {
            var pts = paths[i];
            if (pts == null) continue;
            for (int k = 1; k < pts.Length; k++)
            {
                Vector3 a = pts[k - 1], b = pts[k];
                int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / Bucket), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x) / Bucket);
                int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z) / Bucket), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z) / Bucket);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        var key = new Vector2Int(x, z);
                        if (!buckets.TryGetValue(key, out var l)) buckets[key] = l = new List<Vector2Int>();
                        l.Add(new Vector2Int(i, k));
                    }
            }
        }
    }

    static bool Nearest(Vector3 p, out Hit hit, int skipLine = -1, Vector3 lineAt = default, Vector3 lineDir = default)
    {
        Index();
        hit = new Hit { dist = float.MaxValue, path = -1 };
        var paths = GameState.roadPaths;
        int bx = Mathf.FloorToInt(p.x / Bucket), bz = Mathf.FloorToInt(p.z / Bucket);
        // two buckets each way covers 48 m: every question asked here is about a road nearer than that
        for (int x = bx - 2; x <= bx + 2; x++)
            for (int z = bz - 2; z <= bz + 2; z++)
            {
                if (!buckets.TryGetValue(new Vector2Int(x, z), out var l)) continue;
                foreach (var ik in l)
                {
                    var pts = paths[ik.x];
                    Vector3 a = pts[ik.y - 1], b = pts[ik.y];
                    float abx = b.x - a.x, abz = b.z - a.z, len2 = abx * abx + abz * abz;
                    if (len2 < 1e-4f) continue;
                    float t = Mathf.Clamp01(((p.x - a.x) * abx + (p.z - a.z) * abz) / len2);
                    float qx = a.x + abx * t, qz = a.z + abz * t;
                    float dx = p.x - qx, dz = p.z - qz, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d >= hit.dist) continue;
                    Vector3 tan = new Vector3(abx, 0f, abz).normalized;
                    if (skipLine >= 0 && SameStreet(new Vector3(qx, 0f, qz), tan, lineAt, lineDir)) continue;
                    hit.dist = d; hit.at = new Vector3(qx, 0f, qz); hit.tangent = tan; hit.path = ik.x;
                }
            }
        return hit.path >= 0;
    }

    /// <summary>A point of road on (nearly) the same straight line, running the same way: the next stretch of the
    /// same street, not a cross street.</summary>
    static bool SameStreet(Vector3 at, Vector3 tan, Vector3 lineAt, Vector3 lineDir)
    {
        if (Mathf.Abs(Vector3.Dot(tan, lineDir)) < 0.93f) return false;
        Vector3 off = at - lineAt; off.y = 0f;
        Vector3 across = off - lineDir * Vector3.Dot(off, lineDir);
        return across.magnitude < 2.5f;
    }

    static bool GridSquare(Vector3 tan) { return Mathf.Abs(tan.x) > 0.996f || Mathf.Abs(tan.z) > 0.996f; }

    /// <summary>Which of two crossing streets owns the corner: the same answer from either side.</summary>
    static bool Owns(Vector3 mine, Vector3 other)
    {
        float a = Mathf.Repeat(Mathf.Atan2(mine.z, mine.x) * Mathf.Rad2Deg, 180f);
        float b = Mathf.Repeat(Mathf.Atan2(other.z, other.x) * Mathf.Rad2Deg, 180f);
        return a < b;
    }

    static Vector3 CellCenter(Vector2Int c) { return new Vector3((c.x + 0.5f) * Cell, 0f, (c.y + 0.5f) * Cell); }

    // ---------------------------------------------------------------- the pose of one plot

    struct Seat { public Vector2Int c; public float s, d; public int row; }

    /// <summary>
    /// The building line pose for the zoned cell c, or false where the plain cell placement is right (the nearest
    /// road is square to the grid, or the cell is too far back). zoned(c) says whether another cell is zoned for
    /// building (not farmland).
    /// </summary>
    public static bool For(Vector2Int c, System.Func<Vector2Int, bool> zoned, out Pose pose)
    {
        pose = default;
        Vector3 centre = CellCenter(c);
        if (!Nearest(centre, out Hit h)) return false;
        if (GridSquare(h.tangent)) return false;
        if (h.dist > Line + RowGap * 2f + Cell * 0.5f) return false;
        Vector3 T = h.tangent, N = centre - h.at; N.y = 0f;
        if (N.sqrMagnitude < 0.01f) return false;
        N.Normalize();

        // this cell and its zoned neighbours on the same side of the same street, placed in rows along it
        var seats = new List<Seat>();
        for (int dx = -2; dx <= 2; dx++)
            for (int dz = -2; dz <= 2; dz++)
            {
                var n = new Vector2Int(c.x + dx, c.y + dz);
                if (n != c && !zoned(n)) continue;
                Vector3 cn = CellCenter(n);
                if (n != c)
                {
                    if (!Nearest(cn, out Hit hn) || GridSquare(hn.tangent)) continue;
                    if (!SameStreet(hn.at, hn.tangent, h.at, T)) continue;
                }
                Vector3 off = cn - h.at; off.y = 0f;
                float d = Vector3.Dot(off, N);
                if (d <= 4f) continue;                                     // the other side of the street
                int row = Mathf.Clamp(Mathf.RoundToInt((d - Line) / RowGap), 0, 2);
                seats.Add(new Seat { c = n, s = Vector3.Dot(off, T), d = d, row = row });
            }
        // too close along the street to someone nearer the road (or equal and earlier): go back a row
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < seats.Count; i++)
                for (int j = 0; j < seats.Count; j++)
                {
                    if (i == j || seats[i].row != seats[j].row) continue;
                    if (Mathf.Abs(seats[i].s - seats[j].s) >= MinGap) continue;
                    bool iLoses = seats[i].d > seats[j].d + 0.3f || (Mathf.Abs(seats[i].d - seats[j].d) <= 0.3f &&
                                  (seats[i].c.x * 100003 + seats[i].c.y) > (seats[j].c.x * 100003 + seats[j].c.y));
                    if (iLoses && seats[i].row < 2) { var s = seats[i]; s.row++; seats[i] = s; }
                }
        Seat me = default; bool found = false;
        foreach (var s in seats) if (s.c == c) { me = s; found = true; break; }
        if (!found) return false;

        // the span along the street: half way to the next house on either side in the same row, or a whole plot's
        // width where the row ends
        float lo = -DesignWidth * 0.5f, hi = DesignWidth * 0.5f;
        float prev = float.NegativeInfinity, next = float.PositiveInfinity;
        foreach (var s in seats)
        {
            if (s.c == c || s.row != me.row) continue;
            float ds = s.s - me.s;
            if (ds < -0.01f && ds > prev) prev = ds;
            if (ds > 0.01f && ds < next) next = ds;
        }
        if (prev > -MaxWidth * 1.2f) lo = Mathf.Max(prev * 0.5f, -MaxWidth * 0.5f);
        if (next < MaxWidth * 1.2f) hi = Mathf.Min(next * 0.5f, MaxWidth * 0.5f);

        // corners: stop at a cross street (or, owning the corner, run on to its building line)
        float lineD = Line + RowGap * me.row;
        Vector3 basePt = h.at + T * me.s;
        // at the end of a row, look on towards a cross street: the corner house runs on to it (or stops behind the
        // corner house of the other street); with no cross street near, the row simply ends
        bool openHi = float.IsPositiveInfinity(next) || next >= MaxWidth * 1.2f, openLo = float.IsNegativeInfinity(prev) || prev <= -MaxWidth * 1.2f;
        float reachHi = openHi ? CornerReach : hi, reachLo = openLo ? CornerReach : -lo;
        float hiL = Limit(basePt, T, N, lineD, reachHi, +1f, h, T);
        float loL = Limit(basePt, T, N, lineD, reachLo, -1f, h, T);
        hi = openHi && hiL >= reachHi - 0.01f ? DesignWidth * 0.5f : Mathf.Min(hiL, openHi ? CornerReach : hi);
        lo = -(openLo && loL >= reachLo - 0.01f ? DesignWidth * 0.5f : Mathf.Min(loL, openLo ? CornerReach : -lo));
        if (hi - lo < MinWidth)
        {
            // squeezed out at a corner: a narrow house set back from both streets
            float mid = (hi + lo) * 0.5f;
            lo = mid - MinWidth * 0.5f; hi = mid + MinWidth * 0.5f;
        }

        Vector3 p = basePt + T * ((lo + hi) * 0.5f) + N * lineD;
        p.y = Terra.Height(p.x, p.z);
        Vector3 face = -N;
        pose = new Pose { pos = p, yaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, width = hi - lo, row = me.row };
        return true;
    }

    /// <summary>How far along the street (sign dir) the building may run before it meets a cross street.</summary>
    static float Limit(Vector3 basePt, Vector3 T, Vector3 N, float lineD, float reach, float dir, Hit own, Vector3 ownT)
    {
        for (float s = 0.5f; s <= reach + 0.01f; s += 0.5f)
        {
            float u = Mathf.Min(s, reach);
            foreach (float depth in new[] { -HalfDepth, HalfDepth })
            {
                Vector3 q = basePt + T * (dir * u) + N * (lineD + depth);
                if (!Nearest(q, out Hit o, own.path, own.at, ownT)) continue;
                float keep = Owns(ownT, o.tangent) ? Line - HalfDepth - 0.2f : Line + HalfDepth + 0.3f;
                if (o.dist < keep) return Mathf.Max(0f, u - 0.5f);
            }
        }
        return reach;
    }

    /// <summary>Stretches a building's own parts (not its garden) along the street to fill its frontage.</summary>
    static readonly Dictionary<int, float> fitted = new Dictionary<int, float>();

    /// <summary>Does this building already stand where the pose puts it, at its width? (Then it needn't be rebuilt.)</summary>
    public static bool Same(GameObject building, Pose pose)
    {
        if (building == null || !fitted.TryGetValue(building.GetInstanceID(), out float w)) return false;
        Vector3 d = building.transform.position - pose.pos; d.y = 0f;
        return d.sqrMagnitude < 0.04f && Mathf.Abs(w - pose.width) < 0.1f;
    }

    public static void Fit(GameObject building, float width)
    {
        if (building == null) return;
        fitted[building.GetInstanceID()] = width;
        if (fitted.Count > 20000) fitted.Clear();
        float k = Mathf.Clamp(width / DesignWidth, 0.58f, 1.75f);
        if (Mathf.Abs(k - 1f) < 0.01f) return;
        foreach (Transform ch in building.transform)
        {
            var s = ch.localScale; ch.localScale = new Vector3(s.x * k, s.y, s.z);
            var lp = ch.localPosition; ch.localPosition = new Vector3(lp.x * k, lp.y, lp.z);
        }
    }
}
