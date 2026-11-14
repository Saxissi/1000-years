using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Planting by hand (after the Forest Brush and Tree Anarchy mods): hold and drag to plant trees with a brush, or
/// lay a hedge from one click to the next. Tab picks what to plant; Ctrl+drag takes back what you planted;
/// [ and ] size the brush. Everything planted is kept in saves.
/// </summary>
public class PlantTool : MonoBehaviour
{
    public static PlantTool Instance;
    public const float TreeCost = 15f, HedgeCostPerMetre = 2f;

    // what the brush plants: an oak or ash, a pine, a shrub, or an orchard (small fruit trees in rows)
    static readonly string[] Kinds = { "Broadleaf trees", "Conifers", "Shrubs", "Orchard" };
    static int kind;
    public static string KindName { get { return Kinds[kind]; } }

    public class Plant { public int kind, variant; public Vector3 a, b; public float h; public GameObject go; }
    public static readonly List<Plant> plants = new List<Plant>();
    const int HedgeKind = 10;

    float radius = 6f, timer;
    bool hedgeStarted;
    Vector3 hedgeStart;
    LineRenderer ring, line;
    Transform root;

    void Awake() { Instance = this; }

    void Start()
    {
        if (DevSettings.Has("handtest.txt")) StartCoroutine(DevTest());
        StartLines();
    }

    System.Collections.IEnumerator DevTest()
    {
        yield return new WaitForSecondsRealtime(30f);
        var rc = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null;
        Vector3 f = rc != null ? rc.focus : Vector3.zero;
        GameState.money += 100000f;
        int before = plants.Count;
        for (int k = 0; k < 4; k++)
        {
            kind = k == 0 ? 0 : k == 1 ? 3 : k == 2 ? 2 : 1;
            radius = 14f;
            Vector3 c = f + new Vector3(k % 2 == 0 ? -30f : 30f, 0f, k < 2 ? -30f : 30f);
            for (int i = 0; i < 40; i++) PlantInBrush(c);
        }
        LayHedge(f + new Vector3(-20f, 0f, 12f), f + new Vector3(20f, 0f, 12f));
        Debug.Log("[handtest] planted " + (plants.Count - before));
        // place a large house on the nearest free plot found by trying points around the focus
        var zs = ZoneSystem.Instance;
        bool placed = false;
        for (int r = 8; r < 90 && !placed; r += 8)
            for (int a = 0; a < 16 && !placed; a++)
            {
                Vector3 p = f + Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * r;
                if (zs.PlaceProblem(p, Tool.Residential).Length == 0 && zs.Place(p, Tool.Residential, 3, out Vector2Int c)) { placed = true; Debug.Log("[handtest] placed at " + p); }
            }
        // nudge a building
        for (int r = 4; r < 60; r += 4)
            if (zs.BuiltAt(f + Vector3.right * r, out Vector2Int c2, out _)) { zs.Nudge(c2, 1.5f, -1f, 12f); Debug.Log("[handtest] nudged " + c2); break; }
    }

    void StartLines()
    {
        root = new GameObject("Planted").transform;
        ring = MakeLine("PlantBrush", 48, true);
        line = MakeLine("HedgeLine", 2, false);
    }

    LineRenderer MakeLine(string name, int n, bool loop)
    {
        var g = new GameObject(name);
        var lr = g.AddComponent<LineRenderer>();
        lr.positionCount = n; lr.loop = loop; lr.widthMultiplier = 0.25f; lr.useWorldSpace = true;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = lr.endColor = new Color(0.55f, 0.95f, 0.45f, 0.9f);
        lr.enabled = false;
        return lr;
    }

    void Update()
    {
        var t = GameState.tool;
        bool on = (t == Tool.Trees || t == Tool.Hedge) && !GameState.photoMode && !GameState.menuOpen;
        if (!on) { ring.enabled = false; line.enabled = false; hedgeStarted = false; return; }
        var kb = Keyboard.current; var mouse = Mouse.current; var cam = Camera.main;
        if (kb == null || mouse == null || cam == null) return;
        Vector2 mp = mouse.position.ReadValue();
        bool overUI = GameState.PointerOverUI(mp);
        bool hit = Physics.Raycast(cam.ScreenPointToRay(mp), out RaycastHit h, 3000f);
        Vector3 p = hit ? h.point : Vector3.zero;

        if (t == Tool.Trees)
        {
            if (kb.tabKey.wasPressedThisFrame) { kind = (kind + 1) % Kinds.Length; GameState.Toast("Planting: " + KindName); }
            if (kb.leftBracketKey.wasPressedThisFrame) radius = Mathf.Max(2f, radius - 2f);
            if (kb.rightBracketKey.wasPressedThisFrame) radius = Mathf.Min(30f, radius + 2f);
            ring.enabled = hit && !overUI;
            if (ring.enabled)
            {
                bool removing = kb.ctrlKey.isPressed;
                ring.startColor = ring.endColor = removing ? new Color(0.95f, 0.4f, 0.3f, 0.9f) : new Color(0.55f, 0.95f, 0.45f, 0.9f);
                for (int i = 0; i < 48; i++)
                {
                    float a = i * Mathf.PI * 2f / 48f;
                    float x = p.x + Mathf.Cos(a) * radius, z = p.z + Mathf.Sin(a) * radius;
                    ring.SetPosition(i, new Vector3(x, Terra.Height(x, z) + 0.4f, z));
                }
                if (mouse.leftButton.isPressed)
                {
                    timer -= Time.unscaledDeltaTime;
                    if (removing) RemoveNear(p, radius);
                    else if (timer <= 0f) { timer = kind == 3 ? 0.12f : 0.07f; PlantInBrush(p); }
                }
            }
        }
        else
        {
            ring.enabled = false;
            if (mouse.rightButton.wasPressedThisFrame) hedgeStarted = false;
            if (hit && !overUI && mouse.leftButton.wasPressedThisFrame)
            {
                if (!hedgeStarted) { hedgeStarted = true; hedgeStart = p; }
                else { LayHedge(hedgeStart, p); hedgeStart = p; }      // chain: the next click carries on from here
            }
            line.enabled = hedgeStarted && hit;
            if (line.enabled)
            {
                line.SetPosition(0, hedgeStart + Vector3.up * 0.6f);
                line.SetPosition(1, p + Vector3.up * 0.6f);
            }
        }
    }

    // ---------- trees ----------

    static bool Clear(Vector3 p, float spacing)
    {
        if (Mathf.Abs(p.x) > Terra.BuildLimit || Mathf.Abs(p.z) > Terra.BuildLimit) return false;
        if (Terra.Height(p.x, p.z) < Terra.WaterLevel + 0.4f) return false;
        if (GameState.DistToRoad(p) < 6.5f) return false;
        if (ZoneSystem.Instance != null && ZoneSystem.Instance.BuiltAt(p, out _, out _)) return false;
        foreach (var s in GameState.services) if ((s.pos - p).sqrMagnitude < 12f * 12f) return false;
        foreach (var q in plants) if (q.kind != HedgeKind && (q.a - p).sqrMagnitude < spacing * spacing) return false;
        return true;
    }

    void PlantInBrush(Vector3 centre)
    {
        float spacing = kind == 2 ? 2.2f : kind == 3 ? 5f : 4f;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector2 o = Random.insideUnitCircle * radius;
            Vector3 p = new Vector3(centre.x + o.x, 0f, centre.z + o.y);
            if (kind == 3) { p.x = Mathf.Round(p.x / 5f) * 5f; p.z = Mathf.Round(p.z / 5f) * 5f; }     // orchard trees stand in rows
            p.y = Terra.Height(p.x, p.z);
            if (!Clear(p, spacing)) continue;
            if (GameState.money < TreeCost) { GameState.Toast("Not enough money"); return; }
            GameState.money -= TreeCost;
            float h = kind == 0 ? Random.Range(7f, 13f) : kind == 1 ? Random.Range(9f, 15f) : kind == 2 ? Random.Range(1.2f, 2.4f) : Random.Range(3.5f, 4.8f);
            Add(new Plant { kind = kind, variant = Random.Range(0, 4), a = p, h = h });
            return;
        }
    }

    void RemoveNear(Vector3 p, float r)
    {
        for (int i = plants.Count - 1; i >= 0; i--)
        {
            var q = plants[i];
            bool near = q.kind == HedgeKind ? DistToSegment(p, q.a, q.b) < r * 0.5f : Flat(q.a - p) < r;
            if (!near) continue;
            if (q.go != null) { BuildingFactory.FreeMeshes(q.go); Destroy(q.go); }
            plants.RemoveAt(i);
        }
    }

    static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

    static float DistToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a; ab.y = 0f; Vector3 ap = p - a; ap.y = 0f;
        float t = ab.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector3.Dot(ap, ab) / ab.sqrMagnitude) : 0f;
        return (ap - ab * t).magnitude;
    }

    // ---------- hedges ----------

    void LayHedge(Vector3 a, Vector3 b)
    {
        float len = Flat(b - a);
        if (len < 1.5f) return;
        if (len > 80f) { GameState.Toast("A hedge can run up to 80 m at a time"); return; }
        float cost = len * HedgeCostPerMetre;
        if (GameState.money < cost) { GameState.Toast("Not enough money"); return; }
        GameState.money -= cost;
        a.y = Terra.Height(a.x, a.z); b.y = Terra.Height(b.x, b.z);
        Add(new Plant { kind = HedgeKind, a = a, b = b, h = Random.Range(1.2f, 1.7f), variant = Random.Range(0, 2) });
    }

    // ---------- making, saving, loading ----------

    static void Add(Plant q)
    {
        Make(q);
        plants.Add(q);
    }

    static void Make(Plant q)
    {
        var parent = Instance != null ? Instance.root : null;
        if (q.kind == HedgeKind)
        {
            // a long hedge is laid in stretches, so it follows the ground
            float len = Flat(q.b - q.a);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
            var g = new GameObject("PlantedHedge");
            if (parent != null) g.transform.SetParent(parent, false);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Vector3.Lerp(q.a, q.b, i / (float)n), b = Vector3.Lerp(q.a, q.b, (i + 1) / (float)n);
                a.y = Terra.Height(a.x, a.z); b.y = Terra.Height(b.x, b.z);
                Roadside.HedgeLine(g.transform, a, b, q.h, 0.9f, q.variant == 1);
            }
            q.go = g;
            return;
        }
        GameObject go;
        if (q.kind == 3)
        {
            // an orchard tree: a short broadleaf with a light, open crown
            go = Nature.Spawn(Nature.Kind.Broadleaf, q.h, q.variant);
        }
        else go = Nature.Spawn(q.kind == 1 ? Nature.Kind.Conifer : q.kind == 2 ? Nature.Kind.Bush : Nature.Kind.Broadleaf, q.h, q.variant);
        go.name = "PlantedTree";
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = q.a;
        go.transform.rotation = Quaternion.Euler(0f, (q.a.x * 37f + q.a.z * 11f) % 360f, 0f);
        q.go = go;
    }

    /// <summary>The planted tree or hedge nearest a point (for the Move tool), or null.</summary>
    public static Plant Nearest(Vector3 p, float within)
    {
        Plant best = null; float bd = within;
        foreach (var q in plants)
        {
            float d = q.kind == HedgeKind ? DistToSegment(p, q.a, q.b) : Flat(q.a - p);
            if (d < bd) { bd = d; best = q; }
        }
        return best;
    }

    public static bool IsHedge(Plant q) { return q.kind == HedgeKind; }

    /// <summary>Moves a planted tree or hedge by an offset on the ground.</summary>
    public static void Shift(Plant q, Vector3 delta)
    {
        delta.y = 0f;
        q.a += delta; q.a.y = Terra.Height(q.a.x, q.a.z);
        if (q.kind == HedgeKind) { q.b += delta; q.b.y = Terra.Height(q.b.x, q.b.z); }
        if (q.go != null) { BuildingFactory.FreeMeshes(q.go); Destroy(q.go); }
        Make(q);
    }

    public static SaveSystem.PlantSave[] Export()
    {
        var l = new List<SaveSystem.PlantSave>();
        foreach (var q in plants) l.Add(new SaveSystem.PlantSave { kind = q.kind, variant = q.variant, a = q.a, b = q.b, h = q.h });
        return l.ToArray();
    }

    public static void Import(SaveSystem.PlantSave[] list)
    {
        foreach (var q in plants) if (q.go != null) { BuildingFactory.FreeMeshes(q.go); Destroy(q.go); }
        plants.Clear();
        if (list == null) return;
        foreach (var s in list)
        {
            if (s == null || plants.Count > 20000) continue;
            if (float.IsNaN(s.a.x) || float.IsNaN(s.b.x)) continue;
            Add(new Plant { kind = Mathf.Clamp(s.kind, 0, HedgeKind), variant = Mathf.Clamp(s.variant, 0, 3), a = s.a, b = s.b, h = Mathf.Clamp(s.h, 0.5f, 20f) });
        }
    }
}
