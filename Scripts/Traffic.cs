using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cars driving on the right-hand lane along every road. At the end of a road they turn onto a
/// connected road when there is one, otherwise they U-turn. Car count grows with the road length.
/// </summary>
public class Traffic : MonoBehaviour
{
    // Kenney Car Kit first, the older low-poly cars as a fallback
    static readonly string[] KenneyCars =
    {
        "Car/sedan", "Car/sedan", "Car/sedan-sports", "Car/hatchback-sports", "Car/suv", "Car/suv-luxury", "Car/taxi",
        "Car/van", "Car/delivery", "Car/delivery-flat", "Car/truck", "Car/garbage-truck", "Car/police", "Car/ambulance", "Car/firetruck",
        "Car/hatchback-sports", "Car/sedan", "Car/suv", "Car/tractor"
    };
    static readonly string[] CarNames =
    {
        "Hatchback Car_15", "Classic Car_9", "N Van_10", "Pick Up_11", "Sport Car_39", "N_Muscle Car_10", "Police Car N_4"
    };
    const float LaneOffset = 2.1f;

    class Car
    {
        public Transform t;
        public Vector3[] path;
        public int idx;           // index of the point we're driving toward
        public bool forward;
        public float speed;
        public float lateral;     // smoothed lane offset
        public bool bus;
        public float wait;        // seconds left standing at a bus stop
        public Vector3 lastStop;
    }

    readonly List<Car> cars = new List<Car>();
    readonly List<Car> buses = new List<Car>();
    float busTimer;

    /// <summary>Buses run when there are at least two stops: one bus for every two stops, up to twelve.</summary>
    void UpdateBuses(float dt)
    {
        int stops = 0;
        foreach (var s in GameState.services) if (s.kind == Tool.BusStop) stops++;
        int want = stops >= 2 ? Mathf.Min(12, stops / 2 + 1) : 0;
        busTimer += dt;
        if (buses.Count < want && busTimer > 1.5f && GameState.roadPaths.Count > 0)
        {
            busTimer = 0f;
            var path = GameState.roadPaths[Random.Range(0, GameState.roadPaths.Count)];
            if (path.Length >= 3)
            {
                var go = BuildingFactory.CreateBus(Random.Range(0, 1000));
                BuildingFactory.Bake(go);
                go.transform.SetParent(transform, false);
                var c = new Car { t = go.transform, path = path, forward = Random.value < 0.5f, speed = Random.Range(7f, 9f), bus = true, lateral = LaneOffset };
                c.idx = c.forward ? 1 : path.Length - 2;
                c.t.position = OnRoad(path[c.forward ? 0 : path.Length - 1], Dir(c), c.lateral);
                buses.Add(c);
            }
        }
        if (buses.Count > want) { var last = buses[buses.Count - 1]; if (last.t != null) Destroy(last.t.gameObject); buses.RemoveAt(buses.Count - 1); }
        for (int i = buses.Count - 1; i >= 0; i--)
        {
            var c = buses[i];
            if (c.t == null) { buses.RemoveAt(i); continue; }
            if (!PathStillExists(c.path)) { Destroy(c.t.gameObject); buses.RemoveAt(i); continue; }
            if (c.wait > 0f) { c.wait -= dt; continue; }
            foreach (var s in GameState.services)
            {
                if (s.kind != Tool.BusStop) continue;
                Vector3 d = s.pos - c.t.position; d.y = 0f;
                if (d.sqrMagnitude < 10f * 10f && (s.pos - c.lastStop).sqrMagnitude > 1f) { c.wait = 3.5f; c.lastStop = s.pos; break; }
            }
            if (c.wait > 0f) continue;
            Drive(c, dt);
        }
    }
    float spawnTimer;
    bool warned;

    bool historyHidden;

    void Update()
    {
        // the time-lapse shows the past: no traffic or people in it
        bool hide = ZoneSystem.HistoryYear > 0;
        if (hide != historyHidden)
        {
            historyHidden = hide;
            foreach (var x in cars) if (x.t != null) x.t.gameObject.SetActive(!hide);
            foreach (var x in buses) if (x.t != null) x.t.gameObject.SetActive(!hide);
        }
        if (hide) return;
        // keep roughly one car per 45 m of road, up to a cap
        float total = 0f;
        foreach (var rp in GameState.roadPaths) total += (rp[rp.Length - 1] - rp[0]).magnitude * 1.05f;
        // people who live near a bus stop leave the car at home
        int want = Mathf.RoundToInt(Mathf.Min(90, total / 32f) * GameState.Bustle() * (1f - 0.35f * GameState.busCoverage));
        if (Eras.On && Eras.Current < Eras.Twentieth) want = 0;
        want = Mathf.RoundToInt(want * Laws.CarMult * Future.CarMult);          // horses and carts, not cars, before 1900
        UpdateBuses(Time.deltaTime);
        // after the rush, cars leave the streets a few at a time
        if (cars.Count > want + 3 && spawnTimer > 0.4f)
        {
            spawnTimer = 0f;
            var last = cars[cars.Count - 1];
            if (last.t != null) Destroy(last.t.gameObject);
            cars.RemoveAt(cars.Count - 1);
        }
        spawnTimer += Time.deltaTime;
        if (cars.Count < want && spawnTimer > 0.4f && GameState.roadPaths.Count > 0) { spawnTimer = 0f; Spawn(); }

        float dt = Time.deltaTime;
        for (int i = cars.Count - 1; i >= 0; i--)
        {
            var c = cars[i];
            if (c.t == null) { cars.RemoveAt(i); continue; }
            if (!PathStillExists(c.path) || Floods.RoadUnderWater(c.t.position)) { Destroy(c.t.gameObject); cars.RemoveAt(i); continue; }
            Drive(c, dt);
        }
    }

    static bool PathStillExists(Vector3[] p)
    {
        var all = GameState.roadPaths;
        for (int i = 0; i < all.Count; i++) if (all[i] == p || (all[i].Length == p.Length && all[i][0] == p[0] && all[i][all[i].Length - 1] == p[p.Length - 1])) return true;
        return false;
    }

    void Spawn()
    {
        var path = GameState.roadPaths[Random.Range(0, GameState.roadPaths.Count)];
        if (path.Length < 3) return;
        string nm = KenneyCars[Random.Range(0, KenneyCars.Length)];
        var go = AssetLib.Spawn(nm, 4.6f, 2.2f, 0f);
        if (go == null) { nm = CarNames[Random.Range(0, CarNames.Length)]; go = AssetLib.Spawn(nm, 4.6f, 2.2f, 0f); }
        if (go == null) { if (!warned) { warned = true; Debug.LogWarning("Traffic: could not spawn car " + nm); } return; }
        go.transform.SetParent(transform, false);
        var c = new Car { t = go.transform, path = path, forward = Random.value < 0.5f, speed = Random.Range(8f, 14f) };
        c.idx = c.forward ? 1 : path.Length - 2;
        c.lateral = LaneOffset;
        Vector3 p = path[c.forward ? 0 : path.Length - 1];
        c.t.position = OnRoad(p, Dir(c), c.lateral);
        cars.Add(c);
    }

    static Vector3 Dir(Car c)
    {
        Vector3 a = c.path[Mathf.Clamp(c.idx - (c.forward ? 1 : -1), 0, c.path.Length - 1)];
        Vector3 b = c.path[c.idx];
        Vector3 d = b - a; d.y = 0f;
        return d.sqrMagnitude < 0.0001f ? Vector3.forward : d.normalized;
    }

    static Vector3 OnRoad(Vector3 p, Vector3 dir, float lateral)
    {
        Vector3 right = new Vector3(dir.z, 0f, -dir.x);
        Vector3 q = p + right * lateral;
        q.y = Terra.RoadHeight(q.x, q.z) + 0.34f;
        return q;
    }

    void Drive(Car c, float dt)
    {
        Vector3 dir = Dir(c);
        // wait at a red light, a few metres before the junction
        foreach (var node in Junctions.Nodes)
        {
            Vector3 toNode = node - c.t.position; toNode.y = 0f;
            float d = toNode.magnitude;
            if (d < 15f && d > 8f && Vector3.Dot(toNode, dir) > 0.75f * d && !Junctions.GreenFor(dir)) return;
        }
        Vector3 target = OnRoad(c.path[c.idx], dir, LaneOffset);
        if (Floods.RoadUnderWater(target))
        {
            // the road ahead is under water: turn round
            c.forward = !c.forward;
            c.idx = Mathf.Clamp(c.idx + (c.forward ? 1 : -1) * 2, 0, c.path.Length - 1);
            return;
        }
        Vector3 to = target - c.t.position; to.y = 0f;
        float step = c.speed * dt;
        if (to.magnitude <= step)
        {
            c.t.position = target;
            Advance(c);
            return;
        }
        Vector3 move = to.normalized * step;
        Vector3 np = c.t.position + move;
        np.y = Terra.RoadHeight(np.x, np.z) + 0.34f;
        c.t.position = np;
        c.t.rotation = Quaternion.Slerp(c.t.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 1f - Mathf.Exp(-10f * dt));
    }

    /// <summary>Finds another road passing within a few metres of this road's end and turns onto it.</summary>
    static bool JoinMidRoad(Car c, Vector3 end)
    {
        Vector3[] best = null; int bestK = -1; float bd = 5f * 5f;
        foreach (var other in GameState.roadPaths)
        {
            if (other == c.path || other.Length < 3) continue;
            for (int k = 1; k < other.Length - 1; k++)
            {
                float dx = other[k].x - end.x, dz = other[k].z - end.z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = other; bestK = k; }
            }
        }
        if (best == null) return false;
        c.path = best; c.forward = Random.value < 0.5f;
        c.idx = Mathf.Clamp(bestK + (c.forward ? 1 : -1), 0, best.Length - 1);
        return true;
    }

    void Advance(Car c)
    {
        c.idx += c.forward ? 1 : -1;
        if (c.idx >= 0 && c.idx < c.path.Length) return;

        Vector3 end = c.path[c.forward ? c.path.Length - 1 : 0];
        // look for another road that starts or ends here
        var options = new List<(Vector3[] p, bool fwd)>();
        foreach (var other in GameState.roadPaths)
        {
            if (other == c.path) continue;
            if ((other[0] - end).sqrMagnitude < 9f) options.Add((other, true));
            else if ((other[other.Length - 1] - end).sqrMagnitude < 9f) options.Add((other, false));
        }
        if (options.Count > 0)
        {
            var o = options[Random.Range(0, options.Count)];
            c.path = o.p; c.forward = o.fwd; c.idx = o.fwd ? 1 : o.p.Length - 2;
        }
        else if (JoinMidRoad(c, end))
        {
            // the road ends against the side of another road (a T-junction): turn onto it instead of U-turning
        }
        else
        {
            c.forward = !c.forward;
            c.idx = c.forward ? 1 : c.path.Length - 2;
        }
        c.idx = Mathf.Clamp(c.idx, 0, c.path.Length - 1);
    }
}
