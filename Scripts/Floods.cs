using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The flood and the roads. A road that crosses the river without a bridge is a low crossing just above the water;
/// at the height of a flood the river covers it and it closes: barriers go up at both ends and traffic turns back
/// or waits, while bridges stay open. Depth-gauge posts mark every low crossing so the player can see where the
/// water will come. Only real closures are written into the Town Chronicle.
/// </summary>
public class Floods : MonoBehaviour
{
    public const float LowRoad = 0.9f;          // a low crossing's road level above the normal river
    public const float CloseAt = 1.1f;          // water rise at which a low crossing is under water

    public static bool Closed { get; private set; }

    /// <summary>Is the road at this point under flood water right now?</summary>
    public static bool RoadUnderWater(Vector3 p)
    {
        if (!Closed) return false;
        if (Terra.Height(p.x, p.z) >= Terra.WaterLevel + LowRoad - 0.05f) return false;
        return !Bridges.On(p);
    }

    struct Stretch { public Vector3 a, b, dirA, dirB; }
    readonly List<Stretch> stretches = new List<Stretch>();
    readonly List<GameObject> markers = new List<GameObject>(), barriers = new List<GameObject>();
    int builtFor = -1, builtBridges = -1;
    float timer;
    Material white, red;

    void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.5f;
        if (GameState.roadPts.Count != builtFor || Bridges.Count != builtBridges) Rebuild();

        bool now = FloodSystem.Rise >= CloseAt && stretches.Count > 0;
        if (now == Closed) return;
        Closed = now;
        foreach (var g in barriers) if (g != null) Destroy(g);
        barriers.Clear();
        if (Closed)
        {
            foreach (var s in stretches) { barriers.Add(Barrier(s.a, s.dirA)); barriers.Add(Barrier(s.b, s.dirB)); }
            bool bridge = Bridges.Count > 0;
            GameState.Toast(bridge ? "Flood: the low crossing is closed. Traffic uses the bridge." : "Flood: the low crossing is closed until the water falls.");
            GameState.Log("Flood closed " + stretches.Count + (stretches.Count == 1 ? " low crossing" : " low crossings"));
            Chronicle.AddFirst(Chronicle.FirstCrossingClosed, Chronicle.Kind.Flood, bridge
                ? "The river rose over the low crossing and closed it, but traffic kept moving over the bridge."
                : "The river rose over the low crossing and cut the town in two until the water fell.");
        }
        else GameState.Toast("The low crossing is open again");
    }

    /// <summary>Finds every stretch of road that runs across the water without a bridge, and marks its ends.</summary>
    void Rebuild()
    {
        builtFor = GameState.roadPts.Count; builtBridges = Bridges.Count;
        foreach (var g in markers) if (g != null) Destroy(g);
        markers.Clear();
        stretches.Clear();
        foreach (var path in GameState.roadPaths)
        {
            int start = -1;
            for (int k = 0; k <= path.Length; k++)
            {
                bool low = k < path.Length && Terra.Height(path[k].x, path[k].z) < Terra.WaterLevel + LowRoad - 0.05f && !Bridges.On(path[k]);
                if (low && start < 0) start = k;
                if (!low && start >= 0)
                {
                    int a = Mathf.Max(0, start - 1), b = Mathf.Min(path.Length - 1, k);
                    if (b > a)
                    {
                        Vector3 da = path[a] - path[Mathf.Min(a + 1, b)]; da.y = 0f;
                        Vector3 db = path[b] - path[Mathf.Max(b - 1, a)]; db.y = 0f;
                        stretches.Add(new Stretch { a = path[a], b = path[b], dirA = da.normalized, dirB = db.normalized });
                    }
                    start = -1;
                }
            }
        }
        foreach (var s in stretches) { markers.Add(Gauge(s.a, s.dirA)); markers.Add(Gauge(s.b, s.dirB)); }
        if (Closed) { Closed = false; timer = 0f; }   // redraw barriers for the new roads on the next check
    }

    void Mats2()
    {
        if (white != null) return;
        white = Mats.Make(new Color(0.95f, 0.95f, 0.93f));
        red = Mats.Make(new Color(0.80f, 0.12f, 0.10f));
    }

    static GameObject Cube(Transform parent, Vector3 localPos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    /// <summary>A depth-gauge post at the side of the road, painted in metre bands.</summary>
    GameObject Gauge(Vector3 at, Vector3 outward)
    {
        Mats2();
        Vector3 side = new Vector3(outward.z, 0f, -outward.x);
        Vector3 p = at + side * 6.9f;
        var root = new GameObject("FloodGauge");
        root.transform.SetParent(transform, false);
        root.transform.position = new Vector3(p.x, Terra.WaterLevel - 0.5f, p.z);
        for (int i = 0; i < 6; i++)
            Cube(root.transform, new Vector3(0f, 0.25f + i * 0.5f, 0f), new Vector3(0.22f, 0.5f, 0.22f), i % 2 == 0 ? red : white);
        return root;
    }

    /// <summary>Red and white barrier boards across the road where the water begins.</summary>
    GameObject Barrier(Vector3 at, Vector3 outward)
    {
        Mats2();
        Vector3 p = at + outward * 2.5f;
        var root = new GameObject("FloodBarrier");
        root.transform.SetParent(transform, false);
        root.transform.position = new Vector3(p.x, Terra.RoadHeight(p.x, p.z) + 0.3f, p.z);
        root.transform.rotation = Quaternion.LookRotation(outward, Vector3.up);
        for (int i = -3; i <= 3; i++)
            Cube(root.transform, new Vector3(i * 1.1f, 0.9f, 0f), new Vector3(1.0f, 0.3f, 0.08f), i % 2 == 0 ? red : white);
        foreach (float x in new[] { -3.6f, 3.6f }) Cube(root.transform, new Vector3(x, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f), white);
        return root;
    }
}
