using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Road bridges. A bridge is an ordinary straight road segment marked as a bridge; this class keeps the list of
/// bridge spans and answers "how high is the road here?" for points on a bridge, so everything that already follows
/// Terra.RoadHeight (road meshes, cars, buses, pedestrians, lamps, junction markings, overlays) rides on the deck.
/// The deck ramps up from the bank to a fixed height above the river, high enough to stay dry in a flood.
/// </summary>
public static class Bridges
{
    public const float DeckAboveWater = 4.8f;     // flood peak is 1.5 m, so 3.3 m of clearance remains
    public const float Ramp = 22f;                // length of each approach ramp
    public const float HalfWidth = 7.2f;          // road + pavements + parapets
    public const float CostPerMeter = 12f;
    public const float MaxLength = 220f, MinLength = 16f;

    public class Span
    {
        public Vector3 a, b;
        public float len, hA, hB, top;
        public Vector2 minXZ, maxXZ;

        /// <summary>Deck height at a fraction t (0..1) along the bridge.</summary>
        public float HeightAt(float t)
        {
            float baseH = Mathf.Lerp(hA, hB, t);
            float rampT = Mathf.Max(0.001f, Mathf.Min(0.45f, Ramp / Mathf.Max(1f, len)));
            float s = Mathf.Min(t, 1f - t) / rampT;
            s = Mathf.Clamp01(s); s = s * s * (3f - 2f * s);
            float h = Mathf.Lerp(baseH, Mathf.Max(top, baseH), s);
            Vector3 p = Vector3.Lerp(a, b, t);
            return Mathf.Max(h, Terra.Height(p.x, p.z) + 0.25f);    // never inside a bank or hill
        }
    }

    static readonly List<Span> spans = new List<Span>();
    public static int Count { get { return spans.Count; } }

    static float GroundRoad(Vector3 p) { return Mathf.Max(Terra.Height(p.x, p.z), Terra.WaterLevel + 1.6f); }

    public static Span Make(Vector3 a, Vector3 b)
    {
        var s = new Span { a = a, b = b };
        s.len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        s.hA = GroundRoad(a); s.hB = GroundRoad(b);
        s.top = Terra.WaterLevel + DeckAboveWater;
        s.minXZ = new Vector2(Mathf.Min(a.x, b.x) - HalfWidth, Mathf.Min(a.z, b.z) - HalfWidth);
        s.maxXZ = new Vector2(Mathf.Max(a.x, b.x) + HalfWidth, Mathf.Max(a.z, b.z) + HalfWidth);
        return s;
    }

    public static void Register(Span s) { if (s != null && !spans.Contains(s)) spans.Add(s); }
    public static void Clear() { spans.Clear(); }

    /// <summary>Road height on a bridge deck, if (x, z) is on one.</summary>
    public static bool TryHeight(float x, float z, out float h)
    {
        h = 0f;
        bool found = false;
        for (int i = 0; i < spans.Count; i++)
        {
            var s = spans[i];
            if (x < s.minXZ.x || x > s.maxXZ.x || z < s.minXZ.y || z > s.maxXZ.y) continue;
            Vector2 A = new Vector2(s.a.x, s.a.z), B = new Vector2(s.b.x, s.b.z), P = new Vector2(x, z);
            Vector2 ab = B - A;
            float t = Vector2.Dot(P - A, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);
            if (t < -0.01f || t > 1.01f) continue;
            float d = Vector2.Distance(P, A + ab * Mathf.Clamp01(t));
            if (d > HalfWidth) continue;
            float hh = s.HeightAt(Mathf.Clamp01(t));
            if (!found || hh > h) { h = hh; found = true; }
        }
        return found;
    }

    /// <summary>Is the point on a bridge deck (for flood rules and labels)?</summary>
    public static bool On(Vector3 p) { return TryHeight(p.x, p.z, out _); }

    /// <summary>Checks a planned bridge. Returns null when it can be built; 'note' is a hint that doesn't block it.</summary>
    public static string Check(Vector3 a, Vector3 b, float money, out string note)
    {
        note = null;
        float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        if (len < MinLength) return "Too short for a bridge";
        if (len > MaxLength) return "Too long: a bridge can span up to " + (int)MaxLength + " m";
        if (Terra.Height(a.x, a.z) < Terra.WaterLevel + 0.8f || Terra.Height(b.x, b.z) < Terra.WaterLevel + 0.8f) return "Both ends must be on dry land";
        bool water = false;
        int n = Mathf.CeilToInt(len / 3f);
        for (int i = 1; i < n; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)n);
            if (Terra.Height(p.x, p.z) < Terra.WaterLevel + 0.3f) { water = true; break; }
        }
        if (!water) return "A bridge must cross the river: use a road on dry land";
        if (!Land.IsOwned(a) || !Land.IsOwned(b) || !Land.IsOwned((a + b) * 0.5f)) return "You don't own the land on both banks (Land: buy it)";
        // a bridge must not lift an existing road that runs underneath it
        var probe = Make(a, b);
        foreach (var path in GameState.roadPaths)
            for (int k = 0; k < path.Length; k++)
            {
                Vector3 q = path[k];
                Vector2 A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z), P = new Vector2(q.x, q.z);
                Vector2 ab = B - A;
                float t = Vector2.Dot(P - A, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude);
                if (t < 0.12f || t > 0.88f) continue;          // roads meeting the ends are fine
                if (Vector2.Distance(P, A + ab * t) < HalfWidth + 1f) return "Another road is in the way";
            }
        bool endA = NearRoad(a), endB = NearRoad(b);
        if (!endA && !endB) return "Connect one end to an existing road";
        if (len * CostPerMeter > money) return "Not enough money (" + Money.Format(len * CostPerMeter) + ")";
        if (!endA || !endB) note = "The far end isn't connected yet: continue the road from it";
        return null;
    }

    static bool NearRoad(Vector3 p) { return GameState.roadPts.Count > 0 && GameState.DistToRoad(p) < 6f; }

    /// <summary>Where a road from a to b crosses water, extended by the ramps (for splitting the starting highway).</summary>
    public static bool FindCrossing(Vector3 a, Vector3 b, out float t0, out float t1)
    {
        t0 = t1 = -1f;
        float len = Vector3.Distance(a, b);
        int n = Mathf.CeilToInt(len / 2f);
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, t);
            if (Terra.Height(p.x, p.z) < Terra.WaterLevel + 0.6f) { if (t0 < 0f) t0 = t; t1 = t; }
        }
        if (t0 < 0f) return false;
        float m = (Ramp + 6f) / len;
        t0 = Mathf.Clamp01(t0 - m); t1 = Mathf.Clamp01(t1 + m);
        return t0 > 0.01f && t1 < 0.99f;
    }

    // ---------- bridges of their time ----------
    // Norman: a timber trestle bridge. Medieval to Georgian: a masonry bridge of several arches with cutwaters and
    // stone parapets (coursed rubble-faced stone in the middle ages, dressed ashlar from the Georgian era, with a few
    // oil lamps). Victorian and later: the girder bridge with iron lamp standards.
    static Material bTimber, bRubble, bAshlar;

    static void BridgeMaterials()
    {
        if (bTimber != null) return;
        bTimber = BuildingFactory.Photo("OldOak", new Vector2(3f, 3f), new Color(1.3f, 1.22f, 1.12f));
        bRubble = BuildingFactory.Photo("Sandstone", new Vector2(1.6f, 3.2f), new Color(1.05f, 1.02f, 0.98f));
        bAshlar = BuildingFactory.Photo("Ashlar", new Vector2(2.2f, 2.2f), new Color(1.0f, 0.98f, 0.94f));
    }

    /// <summary>A box whose bottom and top heights can differ at each end (for arch spandrels).</summary>
    static void Slab(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, float botA, float botB, float topA, float topB, float thick, Vector3 across)
    {
        across.y = 0f; across = across.normalized * thick * 0.5f;
        Vector3[] c =
        {
            new Vector3(a.x, botA, a.z) - across, new Vector3(b.x, botB, b.z) - across, new Vector3(b.x, botB, b.z) + across, new Vector3(a.x, botA, a.z) + across,
            new Vector3(a.x, topA, a.z) - across, new Vector3(b.x, topB, b.z) - across, new Vector3(b.x, topB, b.z) + across, new Vector3(a.x, topA, a.z) + across
        };
        int[,] f = { { 0, 1, 5, 4 }, { 1, 2, 6, 5 }, { 2, 3, 7, 6 }, { 3, 0, 4, 7 }, { 4, 5, 6, 7 }, { 3, 2, 1, 0 } };
        for (int i = 0; i < 6; i++) Quad2(v, t, c[f[i, 0]], c[f[i, 1]], c[f[i, 2]], c[f[i, 3]]);
    }

    static void TimberBridge(GameObject parent, Span s, Vector3 dir, Vector3 right)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        const float edge = 5.6f;
        int n = Mathf.Max(4, Mathf.CeilToInt(s.len / 2f));
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1) / (float)n;
            Vector3 p0 = Vector3.Lerp(s.a, s.b, t0), p1 = Vector3.Lerp(s.a, s.b, t1);
            float h0 = s.HeightAt(t0), h1 = s.HeightAt(t1);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 o = right * side * edge;
                Slab(v, t, p0 + o, p1 + o, h0 - 0.75f, h1 - 0.75f, h0 + 0.3f, h1 + 0.3f, 0.35f, right);        // edge beam
                Slab(v, t, p0 + o, p1 + o, h0 + 1.05f, h1 + 1.05f, h0 + 1.2f, h1 + 1.2f, 0.16f, right);        // hand rail
            }
            Quad2(v, t, new Vector3(p0.x, h0 - 0.7f, p0.z) - right * edge, new Vector3(p0.x, h0 - 0.7f, p0.z) + right * edge,
                  new Vector3(p1.x, h1 - 0.7f, p1.z) + right * edge, new Vector3(p1.x, h1 - 0.7f, p1.z) - right * edge);   // planking underside
        }
        // rail posts every 2.5 m
        int posts = Mathf.Max(2, Mathf.RoundToInt(s.len / 2.5f));
        for (int i = 0; i <= posts; i++)
        {
            float u = i / (float)posts; Vector3 p = Vector3.Lerp(s.a, s.b, u); float h = s.HeightAt(u);
            foreach (float side in new[] { -1f, 1f }) Box(v, t, p + right * side * edge - dir * 0.1f, p + right * side * edge + dir * 0.1f, h + 0.25f, h + 0.25f, 0.95f, 0.2f, right);
        }
        // trestles every ~5 m where the deck is well above the ground or water: four piles and a cross beam
        int bents = Mathf.Max(1, Mathf.RoundToInt(s.len / 5f));
        for (int i = 1; i < bents; i++)
        {
            float u = i / (float)bents; Vector3 p = Vector3.Lerp(s.a, s.b, u);
            float deck = s.HeightAt(u) - 0.75f, bed = Mathf.Min(Terra.Height(p.x, p.z), Terra.WaterLevel) - 1.5f;
            if (deck - Terra.Height(p.x, p.z) < 1.0f) continue;
            foreach (float x in new[] { -4.6f, -1.6f, 1.6f, 4.6f })
                Box(v, t, p + right * x - dir * 0.16f, p + right * x + dir * 0.16f, bed, bed, deck - bed, 0.32f, right);
            Box(v, t, p - right * 5.4f, p + right * 5.4f, deck - 0.45f, deck - 0.45f, 0.4f, 0.36f, dir);
            Box(v, t, p - right * 4.8f, p + right * 4.8f, Terra.WaterLevel + 0.6f, Terra.WaterLevel + 0.6f, 0.25f, 0.3f, dir);   // low brace
        }
        Add(parent, "Timber", v, t, bTimber);
    }

    static void StoneBridge(GameObject parent, Span s, Vector3 dir, Vector3 right, bool georgian)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        var ironV = new List<Vector3>(); var ironT = new List<int>();
        const float edge = 6.0f, thick = 0.5f;
        // parapets with a coping
        int n = Mathf.Max(4, Mathf.CeilToInt(s.len / 2f));
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1) / (float)n;
            Vector3 p0 = Vector3.Lerp(s.a, s.b, t0), p1 = Vector3.Lerp(s.a, s.b, t1);
            float h0 = s.HeightAt(t0), h1 = s.HeightAt(t1);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 o = right * side * edge;
                Slab(v, t, p0 + o, p1 + o, h0 - 0.2f, h1 - 0.2f, h0 + 1.05f, h1 + 1.05f, thick, right);
                Slab(v, t, p0 + o, p1 + o, h0 + 1.05f, h1 + 1.05f, h0 + 1.2f, h1 + 1.2f, thick + 0.14f, right);   // coping
            }
        }
        // arches: piers about every 11 m (medieval, many narrow arches) or 16 m (Georgian, fewer and wider)
        float spacing = georgian ? 16f : 11f;
        int arches = Mathf.Max(1, Mathf.RoundToInt(s.len * 0.94f / spacing));
        float tStart = 0.03f, tEnd = 0.97f;
        float water = Terra.WaterLevel;
        for (int k = 0; k < arches; k++)
        {
            float ta = Mathf.Lerp(tStart, tEnd, k / (float)arches), tb = Mathf.Lerp(tStart, tEnd, (k + 1) / (float)arches);
            float pierHalf = 0.9f / s.len;             // half a pier's length, as a fraction of the bridge
            float sa = ta + (k == 0 ? 0f : pierHalf), sb = tb - (k == arches - 1 ? 0f : pierHalf);
            int m = 10;
            for (int j = 0; j < m; j++)
            {
                float u0 = j / (float)m, u1 = (j + 1) / (float)m;
                float tt0 = Mathf.Lerp(sa, sb, u0), tt1 = Mathf.Lerp(sa, sb, u1);
                Vector3 p0 = Vector3.Lerp(s.a, s.b, tt0), p1 = Vector3.Lerp(s.a, s.b, tt1);
                float deck0 = s.HeightAt(tt0) - 0.25f, deck1 = s.HeightAt(tt1) - 0.25f;
                float spring = Mathf.Min(water + (georgian ? 1.3f : 0.5f), deck0 - 1.5f);
                float crown = Mathf.Min(deck0, deck1) - 0.7f;
                // medieval arches are near-semicircular (a little pointed); Georgian ones flatter (segmental)
                float A0 = Mathf.Sin(Mathf.PI * u0), A1 = Mathf.Sin(Mathf.PI * u1);
                if (!georgian) { A0 = Mathf.Pow(A0, 0.7f); A1 = Mathf.Pow(A1, 0.7f); }
                float y0 = Mathf.Lerp(spring, crown, A0), y1 = Mathf.Lerp(spring, crown, A1);
                y0 = Mathf.Max(y0, Terra.Height(p0.x, p0.z)); y1 = Mathf.Max(y1, Terra.Height(p1.x, p1.z));
                foreach (float side in new[] { -1f, 1f })
                    Slab(v, t, p0 + right * side * edge, p1 + right * side * edge, y0, y1, deck0, deck1, thick, right);   // spandrel walls
                Quad2(v, t, new Vector3(p0.x, y0, p0.z) - right * edge, new Vector3(p0.x, y0, p0.z) + right * edge,
                      new Vector3(p1.x, y1, p1.z) + right * edge, new Vector3(p1.x, y1, p1.z) - right * edge);       // the arch soffit
                // voussoir ring: a slightly proud band following the arch on both faces
                foreach (float side in new[] { -1f, 1f })
                    Slab(v, t, p0 + right * side * (edge + 0.12f), p1 + right * side * (edge + 0.12f), y0 - 0.02f, y1 - 0.02f, y0 + 0.55f, y1 + 0.55f, 0.12f, right);
            }
            // pier with pointed cutwaters (and a refuge above each upstream cutwater on the medieval bridge)
            if (k < arches - 1)
            {
                Vector3 p = Vector3.Lerp(s.a, s.b, tb);
                float deck = s.HeightAt(tb) - 0.25f, bed = Mathf.Min(Terra.Height(p.x, p.z), water) - 2f;
                Box(v, t, p - right * edge, p + right * edge, bed, bed, deck - bed, 1.8f, dir);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 tip = p + right * side * (edge + 2.2f);
                    for (int q = 0; q < 4; q++)
                    {
                        float f0 = q / 4f;
                        Vector3 c0 = p + right * side * (edge + f0 * 2.2f);
                        Box(v, t, c0, c0 + right * side * 0.55f, bed, bed, Mathf.Lerp(deck - bed - 1.2f, 1.5f + water - bed, f0), 1.8f * (1f - f0) + 0.15f, dir);
                    }
                    if (!georgian) Slab(v, t, p + right * side * edge - dir * 0.9f, p + right * side * edge + dir * 0.9f, deck - 0.2f, deck - 0.2f, deck + 1.3f, deck + 1.3f, 1.6f, right);   // refuge
                }
            }
        }
        // abutments
        foreach (float tt in new[] { 0.03f, 0.97f })
        {
            Vector3 p = Vector3.Lerp(s.a, s.b, tt);
            float top = s.HeightAt(tt) - 0.25f, bottom = Terra.Height(p.x, p.z) - 2f;
            if (top - bottom > 0.5f) Box(v, t, p - right * (edge + 0.4f), p + right * (edge + 0.4f), bottom, bottom, top - bottom, 2.4f, dir);
        }
        // Georgian bridges: a few oil lamps on the parapets
        if (georgian)
        {
            int lamps = Mathf.Max(1, Mathf.RoundToInt(s.len / 30f));
            for (int i = 0; i <= lamps; i++)
            {
                float u = Mathf.Lerp(0.2f, 0.8f, i / (float)lamps); Vector3 p = Vector3.Lerp(s.a, s.b, u); float h = s.HeightAt(u) + 1.2f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c = p + right * side * edge;
                    Box(ironV, ironT, c - dir * 0.06f, c + dir * 0.06f, h, h, 1.6f, 0.12f, right);
                    Box(ironV, ironT, c - dir * 0.18f, c + dir * 0.18f, h + 1.6f, h + 1.6f, 0.4f, 0.36f, right);
                }
            }
        }
        Add(parent, "Stone", v, t, georgian ? bAshlar : bRubble);
        if (ironV.Count > 0) Add(parent, "Iron", ironV, ironT, iron != null ? iron : (iron = Mats.Make(new Color(0.16f, 0.18f, 0.19f))));
    }

    // ---------- the bridge's structure: girders, parapets, piers, abutments ----------
    static Material stone, iron, deckEdge;

    /// <summary>Builds the bridge in the style of the era it was built in (-1 or less: the current era).</summary>
    public static void BuildStructure(GameObject parent, Span s, int era = -1)
    {
        if (era < 0) era = Eras.On ? Eras.Current : Eras.Modern;
        if (era < Eras.Victorian)
        {
            BridgeMaterials();
            Vector3 d = s.b - s.a; d.y = 0f; d.Normalize();
            Vector3 rt = new Vector3(d.z, 0f, -d.x);
            if (era == 0) TimberBridge(parent, s, d, rt);
            else StoneBridge(parent, s, d, rt, era >= Eras.Georgian);
            return;
        }
        if (stone == null)
        {
            stone = Mats.MakeTex(TexGen.Concrete(), 0.12f);
            if (stone.HasProperty("_BaseColor")) stone.SetColor("_BaseColor", new Color(0.86f, 0.82f, 0.74f));
            iron = Mats.Make(new Color(0.16f, 0.18f, 0.19f));
            deckEdge = Mats.MakeTex(TexGen.Concrete(), 0.1f);
            if (deckEdge.HasProperty("_BaseColor")) deckEdge.SetColor("_BaseColor", new Color(0.62f, 0.60f, 0.56f));
        }
        var stoneV = new List<Vector3>(); var stoneT = new List<int>();
        var ironV = new List<Vector3>(); var ironT = new List<int>();
        var edgeV = new List<Vector3>(); var edgeT = new List<int>();

        Vector3 dir = s.b - s.a; dir.y = 0f; dir.Normalize();
        Vector3 right = new Vector3(dir.z, 0f, -dir.x);
        int n = Mathf.Max(4, Mathf.CeilToInt(s.len / 2f));
        float edge = 6.2f;          // outer edge of the pavements
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1) / (float)n;
            Vector3 p0 = Vector3.Lerp(s.a, s.b, t0), p1 = Vector3.Lerp(s.a, s.b, t1);
            float h0 = s.HeightAt(t0), h1 = s.HeightAt(t1);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 o = right * side * edge;
                // stone parapet wall, 0.4 m thick, 1 m tall
                Box(stoneV, stoneT, p0 + o, p1 + o, h0 + 0.35f, h1 + 0.35f, 1.0f, 0.4f, right * side);
                // girder face below the deck
                Box(edgeV, edgeT, p0 + o, p1 + o, h0 - 1.1f, h1 - 1.1f, 1.45f, 0.5f, right * side);
            }
        }
        // deck underside
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1) / (float)n;
            Vector3 p0 = Vector3.Lerp(s.a, s.b, t0), p1 = Vector3.Lerp(s.a, s.b, t1);
            float h0 = s.HeightAt(t0) - 1.1f, h1 = s.HeightAt(t1) - 1.1f;
            Quad2(edgeV, edgeT, new Vector3(p0.x, h0, p0.z) - right * edge, new Vector3(p0.x, h0, p0.z) + right * edge,
                  new Vector3(p1.x, h1, p1.z) + right * edge, new Vector3(p1.x, h1, p1.z) - right * edge);
        }
        // piers where the deck is well above the ground or water, every ~18 m, with pointed cutwaters
        int piers = Mathf.Max(1, Mathf.RoundToInt(s.len / 18f));
        for (int i = 1; i < piers; i++)
        {
            float t = i / (float)piers;
            Vector3 p = Vector3.Lerp(s.a, s.b, t);
            float deck = s.HeightAt(t) - 1.1f;
            float ground = Mathf.Min(Terra.Height(p.x, p.z), Terra.WaterLevel) - 2f;
            if (deck - Terra.Height(p.x, p.z) < 2.0f) continue;
            Box(stoneV, stoneT, p - right * 5.2f, p + right * 5.2f, ground, ground, deck - ground, 1.6f, dir);
            // cutwaters facing up and down stream
            Box(stoneV, stoneT, p - right * 6.2f, p - right * 5.2f, ground, ground, deck - ground - 0.6f, 1.1f, dir);
            Box(stoneV, stoneT, p + right * 5.2f, p + right * 6.2f, ground, ground, deck - ground - 0.6f, 1.1f, dir);
        }
        // abutments at both ends
        foreach (float t in new[] { 0.03f, 0.97f })
        {
            Vector3 p = Vector3.Lerp(s.a, s.b, t);
            float top = s.HeightAt(t) - 1.1f, bottom = Terra.Height(p.x, p.z) - 2f;
            if (top - bottom > 0.5f) Box(stoneV, stoneT, p - right * 6.4f, p + right * 6.4f, bottom, bottom, top - bottom, 2.0f, dir);
        }
        // iron lamp-standards on the parapets every ~24 m
        int lamps = Mathf.Max(1, Mathf.RoundToInt(s.len / 24f));
        for (int i = 0; i <= lamps; i++)
        {
            float t = Mathf.Lerp(0.15f, 0.85f, i / (float)lamps);
            Vector3 p = Vector3.Lerp(s.a, s.b, t);
            float h = s.HeightAt(t) + 1.35f;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 c = p + right * side * edge;
                Box(ironV, ironT, c - dir * 0.12f, c + dir * 0.12f, h, h, 2.6f, 0.24f, right);
                Box(ironV, ironT, c - dir * 0.3f, c + dir * 0.3f, h + 2.6f, h + 2.6f, 0.35f, 0.6f, right);
            }
        }
        Add(parent, "Stone", stoneV, stoneT, stone);
        Add(parent, "Girders", edgeV, edgeT, deckEdge);
        Add(parent, "Iron", ironV, ironT, iron);
    }

    /// <summary>A quad seen from both sides. Each side gets its own vertices: sharing them would cancel the normals.</summary>
    static void Quad2(List<Vector3> v, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        int s = v.Count;
        v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
        t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3);
        s = v.Count;
        v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
        t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2);
    }

    /// <summary>A box running from a to b (on the ground plane), bottom at y0/y1, given height and thickness across 'across'.</summary>
    static void Box(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, float y0, float y1, float height, float thick, Vector3 across)
    {
        across.y = 0f; across = across.normalized * thick * 0.5f;
        Vector3 A0 = new Vector3(a.x, y0, a.z), B0 = new Vector3(b.x, y1, b.z);
        Vector3 up = Vector3.up * height;
        Vector3[] c =
        {
            A0 - across, B0 - across, B0 + across, A0 + across,
            A0 - across + up, B0 - across + up, B0 + across + up, A0 + across + up
        };
        int[,] f = { { 0, 1, 5, 4 }, { 1, 2, 6, 5 }, { 2, 3, 7, 6 }, { 3, 0, 4, 7 }, { 4, 5, 6, 7 }, { 3, 2, 1, 0 } };
        for (int i = 0; i < 6; i++) Quad2(v, t, c[f[i, 0]], c[f[i, 1]], c[f[i, 2]], c[f[i, 3]]);
    }

    static void Add(GameObject parent, string name, List<Vector3> v, List<int> t, Material m)
    {
        if (v.Count == 0) return;
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetTriangles(t, 0);
        // planar UVs so the stone texture shows
        var uv = new List<Vector2>(v.Count);
        foreach (var p in v) uv.Add(new Vector2((p.x + p.z) * 0.25f, p.y * 0.25f));
        mesh.SetUVs(0, uv);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    /// <summary>The placement preview: a deck-shaped ribbon at the planned heights.</summary>
    public static Mesh PreviewMesh(Span s)
    {
        int n = Mathf.Max(4, Mathf.CeilToInt(s.len / 3f));
        Vector3 dir = s.b - s.a; dir.y = 0f; dir.Normalize();
        Vector3 right = new Vector3(dir.z, 0f, -dir.x) * 6.4f;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n;
            Vector3 p = Vector3.Lerp(s.a, s.b, u); p.y = s.HeightAt(u) + 0.5f;
            if (i < n)
            {
                Vector3 q = Vector3.Lerp(s.a, s.b, (i + 1) / (float)n); q.y = s.HeightAt((i + 1) / (float)n) + 0.5f;
                Quad2(v, t, p - right, p + right, q + right, q - right);
            }
        }
        var m = new Mesh();
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
}
