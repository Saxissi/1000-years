using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses road junctions (three or more roads meeting): zebra crossings on every arm,
/// plus traffic lights from the Kenney City Kit (Roads) when it is installed.
/// </summary>
public class Junctions : MonoBehaviour
{
    const float RoadWidth = 8f;

    /// <summary>Centres of all junctions with signals.</summary>
    public static readonly List<Vector3> Nodes = new List<Vector3>();

    /// <summary>Lights alternate every few seconds: east-west traffic, then north-south.</summary>
    public static bool GreenFor(Vector3 heading)
    {
        int phase = ((int)(Time.time / 7f)) % 2;
        int axis = Mathf.Abs(heading.x) > Mathf.Abs(heading.z) ? 0 : 1;
        return axis == phase;
    }

    readonly HashSet<Vector2Int> done = new HashSet<Vector2Int>();
    float timer;
    bool hiddenPast;
    Transform root;
    /// <summary>Everything this script puts up (it sits on the town object, so it keeps its own parent).</summary>
    Transform Root { get { if (root == null) { root = new GameObject("JunctionDressing").transform; root.SetParent(transform, false); } return root; } }
    Material stripeMat;

    void Update()
    {
        // the time-lapse: no zebra crossings or signals before the 1930s (Belisha beacons came in 1934)
        bool past = TimeLapse.Active && TimeLapse.ShownYear < 1934;
        if (past != hiddenPast) { hiddenPast = past; Root.gameObject.SetActive(!past); }
        if (past) return;
        timer += Time.deltaTime;
        if (timer < 1.5f) return;
        if (Eras.On && Eras.Current < Eras.Twentieth) return;   // traffic lights and zebra crossings come with cars
        timer = 0f;

        var arms = new Dictionary<Vector2Int, List<Vector3>>();
        var where = new Dictionary<Vector2Int, Vector3>();
        foreach (var p in GameState.roadPaths)
        {
            if (p.Length < 4) continue;
            Add(arms, where, p[0], p[Mathf.Min(5, p.Length - 1)]);
            Add(arms, where, p[p.Length - 1], p[Mathf.Max(p.Length - 6, 0)]);
        }
        foreach (var kv in arms)
        {
            if (done.Contains(kv.Key)) continue;
            // a road that runs straight past this point also forms a junction (T-junction or crossing)
            Vector3 node = where[kv.Key];
            foreach (var p in GameState.roadPaths)
                for (int k = 1; k < p.Length - 1; k++)
                {
                    Vector3 off = p[k] - node; off.y = 0f;
                    if (off.sqrMagnitude > 9f) continue;
                    Vector3 fwd = p[k + 1] - p[k]; fwd.y = 0f;
                    Vector3 back = p[k - 1] - p[k]; back.y = 0f;
                    if (fwd.sqrMagnitude > 0.01f) kv.Value.Add(fwd.normalized);
                    if (back.sqrMagnitude > 0.01f) kv.Value.Add(back.normalized);
                    break;
                }
            if (kv.Value.Count < 3) continue;
            done.Add(kv.Key);
            Build(where[kv.Key], kv.Value);
        }
    }

    static void Add(Dictionary<Vector2Int, List<Vector3>> arms, Dictionary<Vector2Int, Vector3> where, Vector3 node, Vector3 next)
    {
        var key = new Vector2Int(Mathf.RoundToInt(node.x / 4f), Mathf.RoundToInt(node.z / 4f));
        Vector3 d = next - node; d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        if (!arms.TryGetValue(key, out var list)) { list = new List<Vector3>(); arms[key] = list; }
        list.Add(d.normalized);
        where[key] = node;
    }

    void Build(Vector3 centre, List<Vector3> armDirs)
    {
        Nodes.Add(centre);
        BuildCrossings(centre, armDirs);

        float r = 8.2f;
        for (int i = 0; i < 4; i++)
        {
            float a = 45f + i * 90f;
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            Vector3 pos = centre + dir * r;
            pos.y = Terra.RoadHeight(pos.x, pos.z) + 0.45f;
            var g = AssetLib.Spawn("Roads/traffic-light", 1.4f, 5.6f, 0f);
            if (g == null) return;
            g.transform.SetParent(Root, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-dir, Vector3.up));
        }
    }

    void BuildCrossings(Vector3 centre, List<Vector3> armDirs)
    {
        if (stripeMat == null) stripeMat = Mats.Make(new Color(0.96f, 0.96f, 0.94f));
        var verts = new List<Vector3>(); var tris = new List<int>();
        foreach (var dir in armDirs)
        {
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            Vector3 at = centre + dir * (RoadWidth * 0.5f + 3.2f);
            // stripes run along the road, spaced across its width
            for (int i = -3; i <= 3; i++)
                Quad(verts, tris, at + right * (i * 1.05f), dir * 1.7f, right * 0.34f);
            // stop line
            Quad(verts, tris, centre + dir * (RoadWidth * 0.5f + 6.2f) + right * 2f, dir * 0.2f, right * 1.9f);
        }
        var m = new Mesh();
        m.SetVertices(verts); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        var go = new GameObject("Crossings");
        go.transform.SetParent(Root, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = stripeMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Quad(List<Vector3> v, List<int> t, Vector3 c, Vector3 halfAlong, Vector3 halfAcross)
    {
        Vector3[] p =
        {
            c - halfAlong - halfAcross, c + halfAlong - halfAcross, c + halfAlong + halfAcross, c - halfAlong + halfAcross
        };
        int s = v.Count;
        for (int i = 0; i < 4; i++) { p[i].y = Terra.RoadHeight(p[i].x, p[i].z) + 0.37f; v.Add(p[i]); }
        // wound so the face points up whatever the direction
        Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
        if (n.y >= 0f) { t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3); }
        else { t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2); }
    }
}
