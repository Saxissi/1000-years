using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Vehicles with a purpose: a small, capped number of trips between real places. Deliveries go from industry to
/// shops; residents drive to work in the morning, home in the evening and to the shops in between. A trip leaves
/// a driveway, follows a route over the road paths (fewest roads, found with a breadth-first search over how the
/// roads connect), and turns into the destination's driveway. Hover over a trip vehicle to see where it is going.
/// The ordinary wandering traffic and the buses carry on as before.
/// </summary>
public class Trips : MonoBehaviour
{
    class Trip
    {
        public Transform t;
        public List<Vector3> pts;          // centre-line points to follow
        public List<Vector3[]> paths;      // the roads it uses (to notice when one is removed)
        public int idx;
        public float speed, wait;
        public string label;
        public bool delivery;
    }

    static readonly string[] Vans = { "Car/delivery", "Car/delivery-flat", "Car/truck", "Car/van" };
    static readonly string[] Cars = { "Car/sedan", "Car/hatchback-sports", "Car/suv", "Car/sedan-sports", "Car/suv-luxury" };
    const float Lane = 2.1f;

    readonly List<Trip> trips = new List<Trip>();
    float spawnTimer;
    public static int deliveries, commuters;

    // ---------- road graph ----------
    struct Link { public int to, exitIdx, entryIdx; }
    List<Link>[] links = new List<Link>[0];
    int graphFor = -1, graphPts = -1;

    void BuildGraph()
    {
        var paths = GameState.roadPaths;
        if (graphFor == paths.Count && graphPts == GameState.roadPts.Count) return;
        graphFor = paths.Count; graphPts = GameState.roadPts.Count;
        links = new List<Link>[paths.Count];
        for (int i = 0; i < paths.Count; i++) links[i] = new List<Link>();
        for (int p = 0; p < paths.Count; p++)
        {
            var a = paths[p];
            if (a.Length < 2) continue;
            foreach (int end in new[] { 0, a.Length - 1 })
            {
                Vector3 e = a[end];
                for (int q = 0; q < paths.Count; q++)
                {
                    if (q == p) continue;
                    var b = paths[q];
                    int best = -1; float bd = 5f * 5f;
                    for (int k = 0; k < b.Length; k++)
                    {
                        float dx = b[k].x - e.x, dz = b[k].z - e.z, d = dx * dx + dz * dz;
                        if (d < bd) { bd = d; best = k; }
                    }
                    if (best < 0) continue;
                    links[p].Add(new Link { to = q, exitIdx = end, entryIdx = best });
                    // the other road can turn onto this one at the same place
                    links[q].Add(new Link { to = p, exitIdx = best, entryIdx = end });
                }
            }
        }
    }

    /// <summary>Distance along a road between two of its points.</summary>
    static float Along(Vector3[] road, int from, int to)
    {
        float d = 0f;
        int step = to >= from ? 1 : -1;
        for (int k = from; k != to; k += step) d += Vector3.Distance(road[k], road[k + step]);
        return d;
    }

    static void Nearest(Vector3 pos, out int path, out int idx)
    {
        path = -1; idx = 0; float bd = float.MaxValue;
        var paths = GameState.roadPaths;
        for (int p = 0; p < paths.Count; p++)
            for (int k = 0; k < paths[p].Length; k++)
            {
                float dx = paths[p][k].x - pos.x, dz = paths[p][k].z - pos.z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; path = p; idx = k; }
            }
    }

    /// <summary>Centre-line points from one road position to another, or null when they aren't connected.</summary>
    List<Vector3> Route(Vector3 from, Vector3 to, List<Vector3[]> usedPaths)
    {
        BuildGraph();
        var paths = GameState.roadPaths;
        Nearest(from, out int ps, out int ks);
        Nearest(to, out int pt, out int kt);
        if (ps < 0 || pt < 0) return null;
        // shortest route by distance: each road is entered at one point and left at another, and the cost of using it
        // is the distance between them along the road (Dijkstra over roads; towns have few enough for a simple scan)
        int n = paths.Count;
        var prev = new int[n]; var prevLink = new Link[n]; var cost = new float[n]; var enter = new int[n]; var done = new bool[n];
        for (int i = 0; i < n; i++) { prev[i] = -1; cost[i] = float.MaxValue; }
        cost[ps] = 0f; enter[ps] = ks;
        while (true)
        {
            int p = -1; float best = float.MaxValue;
            for (int i = 0; i < n; i++) if (!done[i] && cost[i] < best) { best = cost[i]; p = i; }
            if (p < 0 || p == pt) break;
            done[p] = true;
            foreach (var l in links[p])
            {
                if (done[l.to]) continue;
                float c = cost[p] + Along(paths[p], enter[p], l.exitIdx);
                if (c < cost[l.to]) { cost[l.to] = c; prev[l.to] = p; prevLink[l.to] = l; enter[l.to] = l.entryIdx; }
            }
        }
        if (cost[pt] == float.MaxValue) return null;
        // walk back to list the roads and where to change between them
        var chain = new List<int>(); var entries = new List<int>(); var exits = new List<int>();
        int cur = pt;
        while (cur != ps) { chain.Add(cur); cur = prev[cur]; }
        chain.Add(ps);
        chain.Reverse();
        var pts = new List<Vector3>();
        int at = ks;
        for (int i = 0; i < chain.Count; i++)
        {
            int p = chain[i];
            int exit = i == chain.Count - 1 ? kt : prevLink[chain[i + 1]].exitIdx;
            var road = paths[p];
            usedPaths.Add(road);
            int step = exit >= at ? 1 : -1;
            for (int k = at; k != exit + step; k += step) pts.Add(road[k]);
            if (i < chain.Count - 1) at = prevLink[chain[i + 1]].entryIdx;
        }
        return pts.Count >= 2 ? pts : null;
    }

    // ---------- trips ----------
    bool historyHidden;

    void Update()
    {
        // the time-lapse shows the past: no traffic or people in it
        bool hide = ZoneSystem.HistoryYear > 0;
        if (hide != historyHidden)
        {
            historyHidden = hide;
            foreach (var x in trips) if (x.t != null) x.t.gameObject.SetActive(!hide);
        }
        if (hide) return;
        if (GameState.menuOpen || ZoneSystem.Instance == null) return;
        int cap = Mathf.Clamp(2 + GameState.population / 600, 0, 16);
        if (GameState.population < 50 || (Eras.On && Eras.Current < Eras.Twentieth)) cap = 0;
        spawnTimer -= Time.deltaTime;
        if (trips.Count < cap && spawnTimer <= 0f)
        {
            spawnTimer = Random.Range(1.5f, 3.5f) / Mathf.Max(0.2f, GameState.Bustle());
            TrySpawn();
        }
        float dt = Time.deltaTime;
        for (int i = trips.Count - 1; i >= 0; i--)
        {
            var tr = trips[i];
            if (tr.t == null || !RoadsStillThere(tr)) { Remove(i); continue; }
            if (Step(tr, dt)) Remove(i);
        }
    }

    void Remove(int i)
    {
        var tr = trips[i];
        if (tr.t != null) Destroy(tr.t.gameObject);
        if (tr.delivery) deliveries = Mathf.Max(0, deliveries - 1); else commuters = Mathf.Max(0, commuters - 1);
        trips.RemoveAt(i);
    }

    static bool RoadsStillThere(Trip tr)
    {
        foreach (var p in tr.paths)
        {
            bool found = false;
            foreach (var q in GameState.roadPaths) if (q == p) { found = true; break; }
            if (!found) return false;
        }
        return true;
    }

    void TrySpawn()
    {
        var zs = ZoneSystem.Instance;
        float h = DayNight.Hour;
        bool delivery = Random.value < 0.4f;
        Tool fromZone, toZone; string kind;
        if (delivery) { fromZone = Tool.Industrial; toZone = Tool.Commercial; kind = "Delivery"; }
        else if (h >= 6f && h < 10f) { fromZone = Tool.Residential; toZone = Random.value < 0.5f ? Tool.Industrial : Tool.Commercial; kind = "Going to work"; }
        else if (h >= 16f && h < 20f) { fromZone = Random.value < 0.5f ? Tool.Industrial : Tool.Commercial; toZone = Tool.Residential; kind = "Going home"; }
        else { fromZone = Tool.Residential; toZone = Tool.Commercial; kind = "Off to the shops"; }
        if (!zs.RandomLot(fromZone, out Vector3 aRoad, out Vector3 aLot) || !zs.RandomLot(toZone, out Vector3 bRoad, out Vector3 bLot)) return;
        if ((aRoad - bRoad).sqrMagnitude < 40f * 40f) return;          // too close to bother driving
        var used = new List<Vector3[]>();
        var route = Route(aRoad, bRoad, used);
        if (route == null) return;

        string nm = delivery ? Vans[Random.Range(0, Vans.Length)] : Cars[Random.Range(0, Cars.Length)];
        var go = AssetLib.Spawn(nm, 4.6f, 2.2f, 0f);
        if (go == null) return;
        go.name = "Trip";
        go.transform.SetParent(transform, false);
        // out of the driveway, along the route, into the other driveway
        var pts = new List<Vector3> { Front(aLot, aRoad) };
        pts.AddRange(route);
        pts.Add(Front(bLot, bRoad));
        string what = zs.Describe(aLot) ?? "home", where = zs.Describe(bLot) ?? "home";
        var trip = new Trip
        {
            t = go.transform, pts = pts, paths = used, idx = 1, speed = delivery ? 8f : 10f, delivery = delivery,
            label = kind + ": " + Lower(what) + " → " + Lower(where)
        };
        go.transform.position = Place(trip, 0);
        trips.Add(trip);
        if (delivery) deliveries++; else commuters++;
    }

    static string Lower(string s) { return string.IsNullOrEmpty(s) ? s : s.Substring(0, 1).ToLowerInvariant() + s.Substring(1); }

    static Vector3 Front(Vector3 lot, Vector3 road)
    {
        Vector3 d = road - lot; d.y = 0f;
        return lot + d.normalized * 4.2f;
    }

    /// <summary>World position for point i, shifted onto the right-hand lane.</summary>
    static Vector3 Place(Trip tr, int i)
    {
        var p = tr.pts;
        Vector3 a = p[Mathf.Max(0, i - 1)], b = p[Mathf.Min(p.Count - 1, i + 1)];
        Vector3 d = b - a; d.y = 0f;
        Vector3 q = p[i];
        bool onRoad = i > 0 && i < p.Count - 1;
        if (onRoad && d.sqrMagnitude > 0.0001f)
        {
            d.Normalize();
            q += new Vector3(d.z, 0f, -d.x) * Lane;
        }
        q.y = (onRoad ? Terra.RoadHeight(q.x, q.z) + 0.34f : Terra.Height(q.x, q.z) + 0.1f);
        return q;
    }

    /// <summary>Moves a trip along; true when it has arrived.</summary>
    bool Step(Trip tr, float dt)
    {
        if (tr.wait > 0f) { tr.wait -= dt; return tr.wait <= 0f && tr.idx >= tr.pts.Count; }
        if (tr.idx >= tr.pts.Count) { tr.wait = 1.0f; return false; }
        Vector3 target = Place(tr, tr.idx);
        Vector3 to = target - tr.t.position; to.y = 0f;
        // red lights and flooded crossings hold the vehicle up
        foreach (var node in Junctions.Nodes)
        {
            Vector3 tn = node - tr.t.position; tn.y = 0f;
            float d = tn.magnitude;
            if (d < 15f && d > 8f && to.sqrMagnitude > 0.01f && Vector3.Dot(tn, to.normalized) > 0.75f * d && !Junctions.GreenFor(to)) return false;
        }
        if (Floods.RoadUnderWater(target)) return false;
        float stepLen = (tr.idx == 1 || tr.idx == tr.pts.Count - 1 ? 3f : tr.speed) * dt;
        if (to.magnitude <= stepLen)
        {
            tr.t.position = target;
            tr.idx++;
            if (tr.idx >= tr.pts.Count) tr.wait = 1.2f;       // parks for a moment, then is gone
            return false;
        }
        Vector3 np = tr.t.position + to.normalized * stepLen;
        np.y = Mathf.Lerp(tr.t.position.y, target.y, Mathf.Clamp01(stepLen / Mathf.Max(0.01f, to.magnitude)));
        tr.t.position = np;
        tr.t.rotation = Quaternion.Slerp(tr.t.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 1f - Mathf.Exp(-10f * dt));
        return false;
    }

    // ---------- hover label ----------
    GUIStyle labelStyle;

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || GameState.photoMode || GameState.menuOpen || GameState.tool != Tool.None) return;
        var mouse = Mouse.current; var cam = Camera.main;
        if (mouse == null || cam == null || trips.Count == 0) return;
        Vector2 mp = mouse.position.ReadValue();
        Trip best = null; float bd = 28f * 28f * (Screen.height / 900f) * (Screen.height / 900f);
        foreach (var tr in trips)
        {
            if (tr.t == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(tr.t.position + Vector3.up);
            if (sp.z <= 0f) continue;
            float d = ((Vector2)sp - mp).sqrMagnitude;
            if (d < bd) { bd = d; best = tr; }
        }
        if (best == null) return;
        GUI.matrix = Matrix4x4.identity;
        if (labelStyle == null) { labelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter }; labelStyle.normal.textColor = Color.white; }
        float s = Screen.height / 900f * GameState.uiScale;
        labelStyle.fontSize = Mathf.RoundToInt(13 * s);
        var size = labelStyle.CalcSize(new GUIContent(best.label));
        GUI.Box(new Rect(mp.x + 14 * s, Screen.height - mp.y - 10 * s, size.x + 16 * s, size.y + 6 * s), best.label, labelStyle);
    }
}
