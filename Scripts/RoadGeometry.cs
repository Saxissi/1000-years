using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The geometry of roads, worked out from their curves alone. A road is a quadratic Bezier on the ground plane:
/// its start a, its bend point c and its end b (a straight road has c half way between the two).
///
/// Junctions: where one road ends on the side of another, or two roads cross, the roads are cut at that point, so the
/// meeting point is the end of every road that meets there (a node, as in Cities: Skylines). Cars, pedestrians, the
/// round junction patches and the zebra crossings all work from road ends, so a cut is all it takes to make a real
/// junction. A cut keeps the road's shape exactly (de Casteljau), is never made closer than MinPiece to a road's
/// end, and nothing about it is saved: it is worked out again from the roads themselves, so old saves get proper
/// junctions too.
///
/// Only plain maths here (no scene objects), so it can be tested outside Unity.
/// </summary>
public static class RoadGeometry
{
    /// <summary>A road end this close to another road's centre-line stands on it: a T-junction.</summary>
    public const float WeldTol = 0.5f;
    /// <summary>No piece of road shorter than this is cut off; a meeting point nearer than this to a road's own end
    /// already is that end.</summary>
    public const float MinPiece = 5f;
    /// <summary>Roads crossing at less than about 20 degrees run along each other: they are left as they are.</summary>
    public const float MinCrossSin = 0.34f;

    /// <summary>Where a road is to be cut: t along its curve (0..1), and the junction's exact position.</summary>
    public struct Cut { public float t; public Vector3 at; }

    // ------------------------------------------------------------------------------------------------ the curve

    public static Vector3 Point(Vector3 a, Vector3 c, Vector3 b, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * c + t * t * b;
    }

    /// <summary>The direction of travel at t (on the ground plane, length one).</summary>
    public static Vector3 Tangent(Vector3 a, Vector3 c, Vector3 b, float t)
    {
        Vector3 d = (1f - t) * (c - a) + t * (b - c);
        d.y = 0f;
        if (d.sqrMagnitude < 1e-8f) { d = b - a; d.y = 0f; }
        if (d.sqrMagnitude < 1e-12f) return Vector3.forward;
        return d / d.magnitude;
    }

    /// <summary>Cuts the curve at t: the first part is (a, c1, p), the second (p, c2, b).</summary>
    public static void Split(Vector3 a, Vector3 c, Vector3 b, float t, out Vector3 c1, out Vector3 p, out Vector3 c2)
    {
        c1 = a + (c - a) * t;
        c2 = c + (b - c) * t;
        p = c1 + (c2 - c1) * t;
    }

    /// <summary>The bend point of the part of a curve between t0 and t1 (its ends are Point(t0) and Point(t1)).</summary>
    public static Vector3 SubControl(Vector3 a, Vector3 c, Vector3 b, float t0, float t1)
    {
        return (1f - t0) * (1f - t1) * a + ((1f - t0) * t1 + t0 * (1f - t1)) * c + t0 * t1 * b;
    }

    /// <summary>How many straight steps to search a curve in (about one every two metres).</summary>
    static int Steps(Vector3 a, Vector3 c, Vector3 b)
    {
        float approx = Flat(c - a) + Flat(b - c);
        return Mathf.Clamp(Mathf.CeilToInt(approx / 2f), 8, 96);
    }

    static float Flat(Vector3 v) { return Mathf.Sqrt(v.x * v.x + v.z * v.z); }
    static float FlatSqr(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return dx * dx + dz * dz; }

    /// <summary>
    /// The point of the curve nearest to p on the ground plane: returns its t, and the distance in dist.
    /// </summary>
    public static float Closest(Vector3 a, Vector3 c, Vector3 b, Vector3 p, out float dist)
    {
        // B(t) = a + 2t(c - a) + t²(a - 2c + b), in double precision so a point on the curve comes out as zero
        double ax = a.x, az = a.z, px = p.x, pz = p.z;
        double ux = 2.0 * ((double)c.x - ax), uz = 2.0 * ((double)c.z - az);          // B'(0)
        double wx = ax - 2.0 * c.x + b.x, wz = az - 2.0 * c.z + b.z;                // B'' / 2
        int n = Steps(a, c, b);
        double bestT = 0.0, bestD = double.MaxValue;
        for (int i = 0; i <= n; i++)
        {
            double t = i / (double)n;
            double x = ax + ux * t + wx * t * t - px, z = az + uz * t + wz * t * t - pz;
            double d = x * x + z * z;
            if (d < bestD) { bestD = d; bestT = t; }
        }
        // Newton's method on (B - p)·B' = 0, starting from the best step and kept inside its neighbours
        double lo = System.Math.Max(0.0, bestT - 1.0 / n), hi = System.Math.Min(1.0, bestT + 1.0 / n), tt = bestT;
        for (int k = 0; k < 12; k++)
        {
            double x = ax + ux * tt + wx * tt * tt - px, z = az + uz * tt + wz * tt * tt - pz;
            double dx = ux + 2.0 * wx * tt, dz = uz + 2.0 * wz * tt;
            double g = x * dx + z * dz;
            double gd = dx * dx + dz * dz + 2.0 * (x * wx + z * wz);
            if (System.Math.Abs(gd) < 1e-12) break;
            double next = tt - g / gd;
            if (next < lo) next = lo; else if (next > hi) next = hi;
            if (System.Math.Abs(next - tt) < 1e-9) { tt = next; break; }
            tt = next;
        }
        {
            double x = ax + ux * tt + wx * tt * tt - px, z = az + uz * tt + wz * tt * tt - pz;
            double d = x * x + z * z;
            if (d <= bestD) { bestD = d; bestT = tt; }
        }
        dist = (float)System.Math.Sqrt(bestD);
        return (float)bestT;
    }

    // ------------------------------------------------------------------------------------------------ crossings

    static readonly double[] sx = new double[100], sz = new double[100];

    /// <summary>
    /// Where two curves cross on the ground plane: each entry is (t on the first, t on the second). Curves that only
    /// touch end to end, or run along each other, may or may not be reported; FindCuts sorts those out.
    /// </summary>
    public static void Crossings(Vector3 a1, Vector3 c1, Vector3 b1, Vector3 a2, Vector3 c2, Vector3 b2, List<Vector2> found)
    {
        found.Clear();
        if (!HullsTouch(a1, c1, b1, a2, c2, b2, 0.01f)) return;
        int n1 = Steps(a1, c1, b1), n2 = Steps(a2, c2, b2);
        double a1x = a1.x, a1z = a1.z, u1x = 2.0 * ((double)c1.x - a1x), u1z = 2.0 * ((double)c1.z - a1z);
        double w1x = a1x - 2.0 * c1.x + b1.x, w1z = a1z - 2.0 * c1.z + b1.z;
        double a2x = a2.x, a2z = a2.z, u2x = 2.0 * ((double)c2.x - a2x), u2z = 2.0 * ((double)c2.z - a2z);
        double w2x = a2x - 2.0 * c2.x + b2.x, w2z = a2z - 2.0 * c2.z + b2.z;
        double x20 = double.MaxValue, x21 = double.MinValue, z20 = double.MaxValue, z21 = double.MinValue;
        for (int j = 0; j <= n2; j++)
        {
            double t = j / (double)n2;
            sx[j] = a2x + u2x * t + w2x * t * t; sz[j] = a2z + u2z * t + w2z * t * t;
            if (sx[j] < x20) x20 = sx[j]; if (sx[j] > x21) x21 = sx[j];
            if (sz[j] < z20) z20 = sz[j]; if (sz[j] > z21) z21 = sz[j];
        }
        double px = a1x, pz = a1z;
        for (int i = 0; i < n1; i++)
        {
            double t = (i + 1) / (double)n1;
            double qx = a1x + u1x * t + w1x * t * t, qz = a1z + u1z * t + w1z * t * t;
            double rx = qx - px, rz = qz - pz;
            bool near = !(System.Math.Max(px, qx) < x20 - 0.01 || System.Math.Min(px, qx) > x21 + 0.01 || System.Math.Max(pz, qz) < z20 - 0.01 || System.Math.Min(pz, qz) > z21 + 0.01);
            for (int j = 0; near && j < n2; j++)
            {
                double ex = sx[j + 1] - sx[j], ez = sz[j + 1] - sz[j];
                double denom = rx * ez - rz * ex;
                if (System.Math.Abs(denom) < 1e-9) continue;                   // parallel steps
                double ox = sx[j] - px, oz = sz[j] - pz;
                double u = (ox * ez - oz * ex) / denom, v = (ox * rz - oz * rx) / denom;
                if (u < -1e-9 || u > 1.0 + 1e-9 || v < -1e-9 || v > 1.0 + 1e-9) continue;
                double t1 = (i + u) / n1, t2 = (j + v) / n2;
                // polish on the true curves: solve B1(t1) = B2(t2)
                double s1 = t1, s2 = t2; bool ok = false;
                for (int k = 0; k < 10; k++)
                {
                    double fx = (a1x + u1x * s1 + w1x * s1 * s1) - (a2x + u2x * s2 + w2x * s2 * s2);
                    double fz = (a1z + u1z * s1 + w1z * s1 * s1) - (a2z + u2z * s2 + w2z * s2 * s2);
                    if (fx * fx + fz * fz < 1e-14) { ok = true; break; }
                    double d1x = u1x + 2.0 * w1x * s1, d1z = u1z + 2.0 * w1z * s1, d2x = u2x + 2.0 * w2x * s2, d2z = u2z + 2.0 * w2z * s2;
                    double det = d2x * d1z - d1x * d2z;
                    if (System.Math.Abs(det) < 1e-12) break;
                    s1 += (fx * d2z - d2x * fz) / det;
                    s2 += (fx * d1z - d1x * fz) / det;
                    if (s1 < -0.05 || s1 > 1.05 || s2 < -0.05 || s2 > 1.05) break;
                }
                if (ok && s1 >= 0.0 && s1 <= 1.0 && s2 >= 0.0 && s2 <= 1.0) { t1 = s1; t2 = s2; }
                t1 = t1 < 0.0 ? 0.0 : t1 > 1.0 ? 1.0 : t1; t2 = t2 < 0.0 ? 0.0 : t2 > 1.0 ? 1.0 : t2;
                // the same crossing found from two neighbouring steps counts once
                double cx = a1x + u1x * t1 + w1x * t1 * t1, cz = a1z + u1z * t1 + w1z * t1 * t1;
                bool dup = false;
                foreach (var f in found)
                {
                    double gx = a1x + u1x * f.x + w1x * f.x * f.x - cx, gz = a1z + u1z * f.x + w1z * f.x * f.x - cz;
                    if (gx * gx + gz * gz < 1.0) { dup = true; break; }
                }
                if (!dup) found.Add(new Vector2((float)t1, (float)t2));
            }
            px = qx; pz = qz;
        }
    }

    /// <summary>Could two curves come within pad of each other? (Their bend points bound them.)</summary>
    public static bool HullsTouch(Vector3 a1, Vector3 c1, Vector3 b1, Vector3 a2, Vector3 c2, Vector3 b2, float pad)
    {
        float x10 = Mathf.Min(a1.x, Mathf.Min(c1.x, b1.x)), x11 = Mathf.Max(a1.x, Mathf.Max(c1.x, b1.x));
        float x20 = Mathf.Min(a2.x, Mathf.Min(c2.x, b2.x)), x21 = Mathf.Max(a2.x, Mathf.Max(c2.x, b2.x));
        if (x11 < x20 - pad || x21 < x10 - pad) return false;
        float z10 = Mathf.Min(a1.z, Mathf.Min(c1.z, b1.z)), z11 = Mathf.Max(a1.z, Mathf.Max(c1.z, b1.z));
        float z20 = Mathf.Min(a2.z, Mathf.Min(c2.z, b2.z)), z21 = Mathf.Max(a2.z, Mathf.Max(c2.z, b2.z));
        return !(z11 < z20 - pad || z21 < z10 - pad);
    }

    // ------------------------------------------------------------------------------------------------ junctions

    static readonly List<Vector2> crossings = new List<Vector2>();

    /// <summary>
    /// Where two roads must be cut to meet at junctions: cuts1 for the first road, cuts2 for the second. A road
    /// marked fixed (a bridge) is never cut, though a road it ends on is.
    /// </summary>
    public static void FindCuts(Vector3 a1, Vector3 c1, Vector3 b1, bool fixed1, Vector3 a2, Vector3 c2, Vector3 b2, bool fixed2, List<Cut> cuts1, List<Cut> cuts2)
    {
        cuts1.Clear(); cuts2.Clear();
        if (!HullsTouch(a1, c1, b1, a2, c2, b2, WeldTol)) return;
        // an end of one standing on the other: a T-junction
        if (!fixed1) { EndOn(a2, a1, c1, b1, cuts1); EndOn(b2, a1, c1, b1, cuts1); }
        if (!fixed2) { EndOn(a1, a2, c2, b2, cuts2); EndOn(b1, a2, c2, b2, cuts2); }
        if (fixed1 || fixed2) return;
        // the two crossing: a crossroads
        Crossings(a1, c1, b1, a2, c2, b2, crossings);
        foreach (var x in crossings)
        {
            Vector3 at = Point(a1, c1, b1, x.x); at.y = 0f;
            Vector3 t1 = Tangent(a1, c1, b1, x.x), t2 = Tangent(a2, c2, b2, x.y);
            if (Mathf.Abs(t1.x * t2.z - t1.z * t2.x) < MinCrossSin) continue;
            if (NearEnd(at, a1, b1) || NearEnd(at, a2, b2)) continue;
            cuts1.Add(new Cut { t = x.x, at = at });
            cuts2.Add(new Cut { t = x.y, at = at });
        }
    }

    static bool NearEnd(Vector3 p, Vector3 a, Vector3 b)
    {
        return FlatSqr(p, a) < MinPiece * MinPiece || FlatSqr(p, b) < MinPiece * MinPiece;
    }

    static void EndOn(Vector3 e, Vector3 a, Vector3 c, Vector3 b, List<Cut> cuts)
    {
        if (NearEnd(e, a, b)) return;
        float t = Closest(a, c, b, e, out float d);
        if (d > WeldTol) return;
        cuts.Add(new Cut { t = t, at = new Vector3(e.x, 0f, e.z) });
    }

    /// <summary>
    /// The pieces a road is left in once it is cut: every three entries of pieces are one piece's a, c and b; ts gets
    /// the t each piece starts and ends at (one more entry than there are pieces). Cuts too close to the road's ends
    /// or to each other are dropped. Returns the number of pieces (1 = nothing to cut).
    /// </summary>
    public static int Pieces(Vector3 a, Vector3 c, Vector3 b, List<Cut> cuts, List<Vector3> pieces, List<float> ts)
    {
        pieces.Clear(); ts.Clear();
        cuts.Sort((p, q) => p.t.CompareTo(q.t));
        Vector3 A = a, C = c, B = b;
        float t0 = 0f;
        int n = 0;
        ts.Add(0f);
        foreach (var cut in cuts)
        {
            if (cut.t <= t0 + 1e-4f || cut.t >= 1f - 1e-4f) continue;
            if (FlatSqr(cut.at, A) < MinPiece * MinPiece || FlatSqr(cut.at, b) < MinPiece * MinPiece) continue;
            float u = (cut.t - t0) / (1f - t0);
            Split(A, C, B, u, out Vector3 c1, out Vector3 p, out Vector3 c2);
            // the junction's own position is kept exactly (it may be another road's end, a hair off this curve)
            Vector3 at = new Vector3(cut.at.x, p.y, cut.at.z);
            Vector3 half = (at - p) * 0.5f;
            pieces.Add(A); pieces.Add(c1 + half); pieces.Add(at);
            ts.Add(cut.t);
            A = at; C = c2 + half; t0 = cut.t;
            n++;
        }
        pieces.Add(A); pieces.Add(C); pieces.Add(B);
        ts.Add(1f);
        return n + 1;
    }

    // ------------------------------------------------------------------------------------------------ the network

    /// <summary>What the junction maths needs to know about a road. The road tool's own roads derive from this.</summary>
    public class Road
    {
        public Vector3 a, c, b;         // start, bend point, end
        public bool isFixed;            // a bridge: never cut
        public bool gone;               // cut into pieces, or removed
        public float x0, x1, z0, z1;    // the square of ground it lies within (see Bound)
        public int origin;              // pieces cut from one road share this number (0 = never cut)
        public Vector3 oa, oc, ob;      // that road as it was drawn
        public float t0, t1 = 1f;       // the part of it this piece is

        /// <summary>Works out the ground the road lies within (call when a, c or b change).</summary>
        public void Bound()
        {
            x0 = Mathf.Min(a.x, Mathf.Min(c.x, b.x)) - WeldTol; x1 = Mathf.Max(a.x, Mathf.Max(c.x, b.x)) + WeldTol;
            z0 = Mathf.Min(a.z, Mathf.Min(c.z, b.z)) - WeldTol; z1 = Mathf.Max(a.z, Mathf.Max(c.z, b.z)) + WeldTol;
        }
    }

    /// <summary>
    /// Asked to cut a road: replace it, in the list given to Resolve and at the same place in it, by its pieces in
    /// order (RoadGeometry.Pieces works them out), mark it gone, add the pieces to 'pieces' and return how many
    /// there are. Return 1 or less, changing nothing, if the road is not to be cut after all.
    /// </summary>
    public delegate int CutUp(Road road, List<Cut> cuts, List<Road> pieces);

    static readonly List<Cut> cutsA = new List<Cut>(), cutsB = new List<Cut>();
    static int nextOrigin = 1;

    /// <summary>
    /// Makes every meeting of two roads a junction: each road in todo is compared with every road in all, and both
    /// are cut where they meet; the pieces are then looked at in their turn. Returns how many cuts were made (0 when
    /// the roads already met only at their ends, which is the case for a network this has been run on before).
    /// </summary>
    public static int Resolve(IReadOnlyList<Road> all, List<Road> todo, CutUp cutUp)
    {
        int made = 0, guard = all.Count * 8 + 4000;
        while (todo.Count > 0 && guard-- > 0)
        {
            Road s = todo[todo.Count - 1];
            todo.RemoveAt(todo.Count - 1);
            if (s.gone) continue;
            for (int i = 0; i < all.Count; i++)
            {
                Road o = all[i];
                if (ReferenceEquals(o, s) || o.gone || (s.isFixed && o.isFixed)) continue;
                // two pieces of one road: a road never makes a junction with itself (a curve drawn doubling back
                // over itself would otherwise be cut where it passes its own start, and leave a loop behind)
                if (s.origin != 0 && s.origin == o.origin) continue;
                if (s.x1 < o.x0 || o.x1 < s.x0 || s.z1 < o.z0 || o.z1 < s.z0) continue;
                FindCuts(s.a, s.c, s.b, s.isFixed, o.a, o.c, o.b, o.isFixed, cutsA, cutsB);
                if (cutsA.Count == 0 && cutsB.Count == 0) continue;
                if (cutsB.Count > 0)
                {
                    int k = cutUp(o, cutsB, todo);
                    if (k > 1) { made += k - 1; i += k - 1; }       // its pieces took its place: carry on after them
                }
                if (cutsA.Count > 0)
                {
                    int k = cutUp(s, cutsA, todo);
                    if (k > 1) { made += k - 1; break; }            // s is gone: its pieces are in todo
                }
            }
        }
        return made;
    }

    /// <summary>A piece cut from a road remembers the road and which part of it it is (ta..tb along 'from').</summary>
    public static void Inherit(Road from, Road piece, float ta, float tb)
    {
        if (from.origin == 0)
        {
            from.origin = nextOrigin++;
            if (nextOrigin == int.MaxValue) nextOrigin = 1;
            from.oa = from.a; from.oc = from.c; from.ob = from.b; from.t0 = 0f; from.t1 = 1f;
        }
        piece.origin = from.origin;
        piece.oa = from.oa; piece.oc = from.oc; piece.ob = from.ob;
        piece.t0 = from.t0 + (from.t1 - from.t0) * ta;
        piece.t1 = tb >= 1f ? from.t1 : from.t0 + (from.t1 - from.t0) * tb;
        if (ta <= 0f) piece.t0 = from.t0;
    }

    /// <summary>Are x and y two pieces of one road, y carrying straight on where x stops?</summary>
    public static bool Follows(Road x, Road y)
    {
        if (x.origin == 0 || x.origin != y.origin || x.isFixed || y.isFixed || x.gone || y.gone) return false;
        if (Mathf.Abs(x.t1 - y.t0) > 1e-5f || y.t1 <= x.t0) return false;
        return FlatSqr(x.b, y.a) < 1e-6f;
    }

    /// <summary>The one road two such pieces make. whole: it is the road as drawn again, nothing cut from it.</summary>
    public static void Rejoin(Road x, Road y, out Vector3 a, out Vector3 c, out Vector3 b, out bool whole)
    {
        whole = x.t0 <= 0f && y.t1 >= 1f;
        if (whole) { a = x.oa; c = x.oc; b = x.ob; return; }
        a = x.a; b = y.b;
        c = SubControl(x.oa, x.oc, x.ob, x.t0, y.t1);
    }

    // ------------------------------------------------------------------------------------------------ guides

    /// <summary>
    /// A new road leaving a point on an existing road snaps square to it, or straight on from it, when the mouse is
    /// within a few degrees of that line. along is the existing road's direction at the start; returns the end to use.
    /// </summary>
    public static Vector3 Guide(Vector3 start, Vector3 along, Vector3 end, float degrees)
    {
        Vector3 d = end - start; d.y = 0f;
        float len = d.magnitude;
        along.y = 0f;
        if (len < 0.5f || along.sqrMagnitude < 1e-6f) return end;
        along.Normalize();
        Vector3 across = new Vector3(along.z, 0f, -along.x);
        float tol = Mathf.Sin(degrees * Mathf.Deg2Rad);
        float da = Vector3.Dot(d, along), dc = Vector3.Dot(d, across);
        if (Mathf.Abs(da) <= tol * len) return new Vector3(start.x, end.y, start.z) + across * dc;      // square to the road
        if (Mathf.Abs(dc) <= tol * len) return new Vector3(start.x, end.y, start.z) + along * da;       // straight on
        return end;
    }
}
