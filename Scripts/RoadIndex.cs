using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds the road sample nearest to a point without looking at every sample: the samples are sorted into a grid of
/// 16 m squares, and only the squares around the point are searched. The answer is exactly the one a search of the
/// whole list gives (the nearest sample, and of two equally near the earlier one); far from any road, or with only a
/// few samples, the whole list is searched as before.
/// The grid is rebuilt whenever the roads change (GameState.RoadsChanged) or the number of samples differs from the
/// number it was built for, so it cannot be used stale.
/// Only plain maths here (no scene objects), so it can be tested outside Unity.
/// </summary>
public static class RoadIndex
{
    const float BaseCell = 16f;
    const int MaxRings = 8;          // squares searched each way before giving up and searching everything
    const int Small = 96;            // fewer samples than this: searching them all is as quick
    const int MaxCells = 262144;

    static int[] first = new int[1];     // first[k] .. first[k + 1]: the samples in square k
    static int[] items = new int[0], next = new int[0];
    static int nx, nz;
    static float x0, z0, cell = BaseCell;
    static bool usable;
    static int builtCount = -1, builtVersion = int.MinValue;
    static List<Vector3> builtFor;

    /// <summary>How many times the grid has been rebuilt (for tests and profiling).</summary>
    public static int Rebuilds;

    /// <summary>
    /// The index in pts of the sample nearest to p on the ground plane (-1 if there are none); sqr gets the squared
    /// distance (float.MaxValue if there are none). version is a number that changes whenever pts does.
    /// </summary>
    public static int Nearest(List<Vector3> pts, int version, Vector3 p, out float sqr)
    {
        int count = pts.Count;
        if (count < Small || float.IsNaN(p.x) || float.IsNaN(p.z)) return Whole(pts, p, out sqr);
        if (builtVersion != version || builtCount != count || !ReferenceEquals(builtFor, pts)) Build(pts, version);
        if (!usable) return Whole(pts, p, out sqr);
        float fx = (p.x - x0) / cell, fz = (p.z - z0) / cell;
        if (!(fx > -1e6f && fx < 1e6f && fz > -1e6f && fz < 1e6f)) return Whole(pts, p, out sqr);
        int cx = Mathf.FloorToInt(fx), cz = Mathf.FloorToInt(fz);
        float best = float.MaxValue; int bestI = -1;
        for (int r = 0; r <= MaxRings; r++)
        {
            int ix0 = cx - r, ix1 = cx + r, iz0 = cz - r, iz1 = cz + r;
            for (int iz = Mathf.Max(iz0, 0); iz <= iz1 && iz < nz; iz++)
            {
                if (iz == iz0 || iz == iz1)
                {
                    for (int ix = Mathf.Max(ix0, 0); ix <= ix1 && ix < nx; ix++) Scan(pts, ix, iz, p, ref best, ref bestI);
                }
                else
                {
                    if (ix0 >= 0 && ix0 < nx) Scan(pts, ix0, iz, p, ref best, ref bestI);
                    if (ix1 >= 0 && ix1 < nx) Scan(pts, ix1, iz, p, ref best, ref bestI);
                }
            }
            // every sample not yet looked at lies more than r squares away (less a hair, for rounding)
            float reach = r * cell - 0.01f;
            if (bestI >= 0 && reach > 0f && best < reach * reach) { sqr = best; return bestI; }
        }
        return Whole(pts, p, out sqr);
    }

    static void Scan(List<Vector3> pts, int ix, int iz, Vector3 p, ref float best, ref int bestI)
    {
        int k = iz * nx + ix;
        for (int j = first[k]; j < first[k + 1]; j++)
        {
            int i = items[j];
            float dx = pts[i].x - p.x, dz = pts[i].z - p.z;
            float d = dx * dx + dz * dz;
            if (d < best || (d == best && i < bestI)) { best = d; bestI = i; }
        }
    }

    /// <summary>The plain search of every sample (what the game did before the grid).</summary>
    public static int Whole(List<Vector3> pts, Vector3 p, out float sqr)
    {
        float best = float.MaxValue; int bestI = -1;
        for (int i = 0; i < pts.Count; i++)
        {
            float dx = pts[i].x - p.x, dz = pts[i].z - p.z;
            float d = dx * dx + dz * dz;
            if (d < best) { best = d; bestI = i; }
        }
        sqr = best;
        return bestI;
    }

    static void Build(List<Vector3> pts, int version)
    {
        builtVersion = version; builtCount = pts.Count; builtFor = pts;
        usable = false;
        Rebuilds++;
        int count = pts.Count;
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        for (int i = 0; i < count; i++)
        {
            Vector3 q = pts[i];
            if (float.IsNaN(q.x) || float.IsNaN(q.z) || float.IsInfinity(q.x) || float.IsInfinity(q.z)) return;   // a broken sample: search the plain way
            if (q.x < minX) minX = q.x; if (q.x > maxX) maxX = q.x;
            if (q.z < minZ) minZ = q.z; if (q.z > maxZ) maxZ = q.z;
        }
        float spanX = maxX - minX, spanZ = maxZ - minZ;
        if (!(spanX < 1e7f && spanZ < 1e7f)) return;
        cell = BaseCell;
        while ((double)(Mathf.FloorToInt(spanX / cell) + 1) * (Mathf.FloorToInt(spanZ / cell) + 1) > MaxCells) cell *= 2f;
        x0 = minX; z0 = minZ;
        nx = Mathf.FloorToInt(spanX / cell) + 1; nz = Mathf.FloorToInt(spanZ / cell) + 1;
        int cells = nx * nz;
        if (first.Length < cells + 1) first = new int[cells + 1];
        if (items.Length < count) items = new int[Mathf.Max(count, items.Length * 2)];
        for (int k = 0; k <= cells; k++) first[k] = 0;
        // count the samples in each square, turn the counts into where each square starts, then drop the samples in
        for (int i = 0; i < count; i++) first[Square(pts[i]) + 1]++;
        for (int k = 0; k < cells; k++) first[k + 1] += first[k];
        if (next.Length < cells) next = new int[cells];
        for (int k = 0; k < cells; k++) next[k] = first[k];
        for (int i = 0; i < count; i++) items[next[Square(pts[i])]++] = i;
        usable = true;
    }

    static int Square(Vector3 q)
    {
        int ix = Mathf.Clamp(Mathf.FloorToInt((q.x - x0) / cell), 0, nx - 1);
        int iz = Mathf.Clamp(Mathf.FloorToInt((q.z - z0) / cell), 0, nz - 1);
        return iz * nx + ix;
    }
}
