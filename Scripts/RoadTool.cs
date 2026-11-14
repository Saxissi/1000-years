using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Draw roads like Cities: Skylines.
/// Straight mode: click start, click end (roads chain until Esc).
/// Curve mode (press C): click start, click the bend point, click end.
/// Z = undo last road, Esc = stop drawing.
/// </summary>
public class RoadTool : MonoBehaviour
{
    const float RoadWidth = 8f;
    const float SnapRadius = 5f;
    const float MinLength = 4f;
    const float CostPerMeter = 2f;

    class Segment
    {
        public GameObject go;
        public Vector3 a, c, b;
        public float cost;
        public Bridges.Span bridge;     // set when this segment is a bridge
        public int story;               // chronicle entry to take back on undo
        public bool cobbled;            // laid before the industrial era
        public int surface;             // 1 dirt track, 2 cobbles, 3 tarmac (0 = decided by 'cobbled', older saves)
        public int era;                 // a bridge's style: the era it was built in
        public int year;                // the year it was laid (0 = unknown: older saves, other modes)
    }

    int yearNext;

    /// <summary>Why the planned bridge can't be built (or a hint), for the tool panel.</summary>
    public static string BridgeStatus = "";
    bool bridgeOk;

    readonly List<Segment> segments = new List<Segment>();
    readonly List<Vector3> nodes = new List<Vector3>();
    Material roadMat, lineMat, plainMat, previewMat;
    const float SidewalkWidth = 2.2f;

    static void Part(GameObject parent, string name, Mesh mesh, Material mat)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    GameObject previewRoot;
    MeshFilter previewRoad;

    int state;               // 0 idle, 1 start placed, 2 bend placed (curve mode)
    bool curveMode = false;   // straight roads by default, like a grid city; C switches to curves
    Vector3 start, bend, cursor;
    bool cursorValid;
    float money { get { return GameState.money; } set { GameState.money = value; } }
    float totalMeters { get { return GameState.roadMeters; } set { GameState.roadMeters = value; } }

    public static RoadTool Instance;
    void Awake() { Instance = this; }

    public SaveSystem.RoadSave[] ExportRoads()
    {
        var l = new List<SaveSystem.RoadSave>();
        for (int i = protectedCount; i < segments.Count; i++)
            l.Add(new SaveSystem.RoadSave { a = segments[i].a, c = segments[i].c, b = segments[i].b, bridge = segments[i].bridge != null, cobbled = segments[i].cobbled, surface = segments[i].surface, era = segments[i].era + 1, year = segments[i].year });
        return l.ToArray();
    }

    public void ImportRoads(SaveSystem.RoadSave[] roads)
    {
        while (segments.Count > protectedCount)
        {
            var s = segments[segments.Count - 1];
            segments.RemoveAt(segments.Count - 1);
            Destroy(s.go);
        }
        RebuildNodes();
        Cancel();
        float m = money, t = totalMeters;
        money = 1e9f;
        loadingRoads = true;
        if (roads != null) foreach (var r in roads) { cobbleNext = r.cobbled; surfaceNext = r.surface; eraNext = r.era - 1; yearNext = r.year; Commit(r.a, r.c, r.b, r.bridge); }
        eraNext = -1; yearNext = 0;
        surfaceNext = 0;
        loadingRoads = false;
        RefreshCaps();
        cobbleNext = null;
        money = m; totalMeters = t;
    }

    void Start()
    {
        roadMat = Mats.MakeTex(TexGen.Asphalt(true), 0.2f);     // asphalt with markings
        plainMat = Mats.MakeTex(TexGen.Asphalt(false), 0.2f);   // junction asphalt
        lineMat = Mats.MakeTex(TexGen.Sidewalk(), 0.1f);        // sidewalk concrete
        previewMat = Mats.Make(new Color(0.3f, 0.8f, 0.4f));

        previewRoot = new GameObject("RoadPreview");
        previewRoad = previewRoot.AddComponent<MeshFilter>();
        previewRoot.AddComponent<MeshRenderer>().sharedMaterial = previewMat;
        previewRoot.SetActive(false);

        // starting highway: enters through the western mountain pass and crosses the river on a stone bridge
        BuildFree(new Vector3(-595f, 0f, 24f), new Vector3(-304f, 0f, 24f));
        Vector3 h0 = new Vector3(-304f, 0f, 24f), h1 = new Vector3(-24f, 0f, 24f);
        if (Bridges.FindCrossing(h0, h1, out float c0, out float c1))
        {
            Vector3 ba = Snap8(Vector3.Lerp(h0, h1, c0)), bb = Snap8(Vector3.Lerp(h0, h1, c1));
            BuildFree(h0, ba);
            BuildFree(ba, bb, true);
            BuildFree(bb, h1);
        }
        else BuildFree(h0, h1);
        highwayCount = segments.Count;
        if (GameState.demo)
        {
            BuildFree(new Vector3(-24f, 0f, 24f), new Vector3(88f, 0f, 24f));
            BuildFree(new Vector3(88f, 0f, 24f), new Vector3(200f, 0f, 24f));
            BuildFree(new Vector3(64f, 0f, -112f), new Vector3(64f, 0f, 24f));
            BuildFree(new Vector3(64f, 0f, 24f), new Vector3(64f, 0f, 152f));
            BuildFree(new Vector3(152f, 0f, -88f), new Vector3(152f, 0f, 24f));
            BuildFree(new Vector3(152f, 0f, 24f), new Vector3(152f, 0f, 128f));
        }
        protectedCount = segments.Count;
        if (DevSettings.Has("bridge.txt")) StartCoroutine(DevRoads(DevSettings.Text("bridge.txt")));
    }

    /// <summary>
    /// Development shortcut (bridge.txt): lines "road x1 z1 x2 z2", "bridge x1 z1 x2 z2" or "undo", run a few seconds
    /// in through the same checks as the mouse tools; results go to the log.
    /// </summary>
    System.Collections.IEnumerator DevRoads(string script)
    {
        yield return new WaitForSecondsRealtime(4f);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var raw in script.Split(new[] { (char)10 }))
        {
            var w = raw.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (w.Length == 0) continue;
            if (w[0] == "undo") { int before = segments.Count; Undo(); Debug.Log("[bridge] undo: segments " + before + " -> " + segments.Count + " (protected " + protectedCount + "), bridges now " + Bridges.Count); continue; }
            if (w.Length < 5) continue;
            Vector3 a = new Vector3(float.Parse(w[1], inv), 0f, float.Parse(w[2], inv)), b = new Vector3(float.Parse(w[3], inv), 0f, float.Parse(w[4], inv));
            if (w[0] == "bridge")
            {
                string why = Bridges.Check(a, b, money, out string note);
                Debug.Log("[bridge] check " + raw.Trim() + " -> " + (why ?? ("ok" + (note != null ? " (" + note + ")" : ""))));
                if (why == null) { Commit(a, (a + b) * 0.5f, b, true); Debug.Log("[bridge] built, bridges now " + Bridges.Count + ", deck mid height " + Terra.RoadHeight((a.x + b.x) * 0.5f, (a.z + b.z) * 0.5f).ToString("F2")); }
            }
            else Commit(a, (a + b) * 0.5f, b);
            yield return null;
        }
    }

    int protectedCount, highwayCount;

    static Vector3 Snap8(Vector3 p) { return new Vector3(Mathf.Round(p.x / 8f) * 8f, 0f, Mathf.Round(p.z / 8f) * 8f); }

    void BuildFree(Vector3 a, Vector3 b, bool bridge = false)
    {
        float before = money, metersBefore = totalMeters;
        money = 1e9f;
        Commit(a, (a + b) * 0.5f, b, bridge);
        money = before;
        totalMeters = metersBefore;
        if (segments.Count > 0) segments[segments.Count - 1].cost = 0f;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        var cam = Camera.main;
        if (kb == null || mouse == null || cam == null) return;

        if (GameState.cancelRequest) { GameState.cancelRequest = false; Cancel(); }
        // bulldozer: click a road or bridge to remove it (the starting highway stays)
        if (GameState.tool == Tool.Bulldoze && mouse.leftButton.wasPressedThisFrame && !GameState.PointerOverUI(mouse.position.ReadValue()))
        {
            if (Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit bh, 2000f)) RemoveNear(bh.point);
        }
        if (GameState.tool != Tool.Road && GameState.tool != Tool.Bridge)
        {
            BridgeStatus = "";
            if (state != 0) Cancel();
            return;
        }
        bool overUI = GameState.PointerOverUI(mouse.position.ReadValue());

        if (kb.cKey.wasPressedThisFrame) { curveMode = !curveMode; Cancel(); Say(curveMode ? "Curved roads" : "Straight roads"); }
        if (kb.gKey.wasPressedThisFrame) { GameState.gridSnap = !GameState.gridSnap; Say(GameState.gridSnap ? "Grid snap on" : "Grid snap off"); }
        if (kb.zKey.wasPressedThisFrame) Undo();

        // where is the mouse on the ground?
        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        cursorValid = Physics.Raycast(ray, out RaycastHit hit, 2000f);
        if (cursorValid) cursor = Snap(new Vector3(hit.point.x, 0f, hit.point.z));

        if (cursorValid && !overUI && mouse.leftButton.wasPressedThisFrame) Click();

        UpdatePreview();
        GameState.roadDrawing = state != 0;
    }

    Vector3 Snap(Vector3 p)
    {
        float best = SnapRadius;
        Vector3 result = p;
        foreach (var n in nodes)
        {
            float d = Vector3.Distance(n, p);
            if (d < best) { best = d; result = n; }
        }
        // no junction nearby: snap to the zoning grid so blocks line up
        if (result == p && GameState.gridSnap)
            result = new Vector3(Mathf.Round(p.x / 8f) * 8f, p.y, Mathf.Round(p.z / 8f) * 8f);
        return result;
    }

    void Click()
    {
        if (!Land.IsOwned(cursor)) { Say("You don't own this land (Land: buy it)"); return; }
        if (GameState.tool == Tool.Bridge)
        {
            // bridges are straight: first click one bank, second click the other
            if (state == 0) { start = cursor; state = 1; return; }
            if (!bridgeOk) { Say(BridgeStatus); return; }
            Vector3 end = cursor;
            if (Commit(start, (start + end) * 0.5f, end, true))
            {
                Say("Bridge built");
                if (CountPlayerBridges() == 1)
                    segments[segments.Count - 1].story = Chronicle.Add(Chronicle.Kind.Civic, "A stone bridge opened across the river. " + Town.Name + " now reaches both banks.");
            }
            state = 0;
            return;
        }
        if (state == 0)
        {
            start = cursor;
            state = 1;
        }
        else if (state == 1)
        {
            if (Vector3.Distance(start, cursor) < MinLength) return;
            if (curveMode)
            {
                bend = cursor;
                state = 2;
            }
            else
            {
                Commit(start, (start + cursor) * 0.5f, cursor);
                start = cursor;
            }
        }
        else // state 2
        {
            if (Vector3.Distance(bend, cursor) < MinLength) return;
            Commit(start, bend, cursor);
            start = cursor;
            state = 1;
        }
    }

    void Cancel()
    {
        state = 0;
        GameState.roadDrawing = false;
        previewRoot.SetActive(false);
    }

    /// <summary>A new 1,000 Years game: the old highway becomes a cobbled road like any other early street.</summary>
    public void ReskinForEra(int eraOverride = -1)
    {
        int shownEra = eraOverride >= 0 ? eraOverride : Eras.On ? Eras.Current : Eras.Modern;
        bool cob = (Eras.On || eraOverride >= 0) && shownEra < Eras.Twentieth;      // tarmac and white lines came after 1900
        if (cob && cobbleMat == null)
        {
            cobbleMat = Setts();
        }
        for (int i = 0; i < protectedCount && i < segments.Count; i++)
        {
            var sg = segments[i];
            if (sg.bridge == null) continue;
            int now = shownEra;
            if (sg.era == now) continue;
            foreach (Transform ch in sg.go.transform)
                if (ch.name == "Stone" || ch.name == "Girders" || ch.name == "Iron" || ch.name == "Timber") Destroy(ch.gameObject);
            Bridges.BuildStructure(sg.go, sg.bridge, now);
            sg.era = now;
        }
        foreach (var s in segments) ShowPavements(s, shownEra);
        foreach (var s in segments)
        {
            if (s.surface == 1) continue;            // a dirt lane stays a dirt lane whatever the era shown
            s.cobbled = cob;
            foreach (var r in s.go.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name == "Asphalt") r.sharedMaterial = cob ? cobbleMat : roadMat;
                else if (r.name.StartsWith("Junction")) r.sharedMaterial = cob ? cobbleMat : plainMat;
            }
        }
        RefreshCaps();
    }

    int CountPlayerBridges()
    {
        int n = 0;
        for (int i = protectedCount; i < segments.Count; i++) if (segments[i].bridge != null) n++;
        return n;
    }

    bool? cobbleNext;
    int surfaceNext;
    int eraNext = -1;
    Material dirtMat;

    Material SurfaceMat(int surface)
    {
        if (surface == 1)
        {
            if (dirtMat == null)
            {
                // an unmade lane laid along the road: wheel ruts, puddles, stones, grass at the edges (8 m across, 16 m a tile)
                dirtMat = Resources.Load<Texture2D>("PBR/Lane_BaseColor") != null
                    ? BuildingFactory.Photo("Lane", new Vector2(1f, 0.5f), new Color(0.95f, 0.93f, 0.9f)) : Mud();
            }
            return dirtMat;
        }
        return SurfaceMatRest(surface);
    }

    Material mudMat;
    /// <summary>Plain trodden mud with no direction to it (junction patches of dirt lanes, and the fallback).</summary>
    Material Mud()
    {
        {
            Material dirtMat = mudMat;
            if (dirtMat == null)
            {
                // a trodden earth track: a photographed ground texture, tinted to mud, instead of a flat colour
                var ground = Resources.Load<Texture2D>("PBR/T_Sand_BaseColor");
                dirtMat = ground != null ? Mats.MakeTex(ground, 0.05f) : Mats.MakeTex(TexGen.Concrete(), 0.05f);
                if (ground != null) { ground.anisoLevel = 8; dirtMat.mainTextureScale = new Vector2(1.5f, 1.5f); }
                var gn = Resources.Load<Texture2D>("PBR/T_Sand_Normal");
                if (gn != null && dirtMat.HasProperty("_BumpMap")) { dirtMat.SetTexture("_BumpMap", gn); dirtMat.SetTextureScale("_BumpMap", new Vector2(1.5f, 1.5f)); dirtMat.SetFloat("_BumpScale", 1.2f); dirtMat.EnableKeyword("_NORMALMAP"); }
                if (dirtMat.HasProperty("_BaseColor")) dirtMat.SetColor("_BaseColor", ground != null ? new Color(0.8f, 0.7f, 0.55f) : new Color(0.56f, 0.45f, 0.32f));
            }
            mudMat = dirtMat;
            return dirtMat;
        }
    }

    Material SurfaceMatRest(int surface)
    {
        if (surface == 2)
        {
            if (cobbleMat == null)
            {
                cobbleMat = Setts();
            }
            return cobbleMat;
        }
        return null;
    }

    void SetSurface(Segment s, int surface)
    {
        s.surface = surface; s.cobbled = surface == 2;
        foreach (var r in s.go.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name == "Asphalt") r.sharedMaterial = surface == 3 ? roadMat : SurfaceMat(surface);
            else if (r.name.StartsWith("Junction")) r.sharedMaterial = surface == 3 ? plainMat : surface == 1 ? Mud() : SurfaceMat(surface);
        }
        ShowPavements(s, Eras.On ? Eras.Current : Eras.Modern);
        RefreshCaps();
    }

    /// <summary>
    /// Streets wear in with use (1,000 Years): a dirt track becomes cobbled once enough houses line it, and in the 20th
    /// century the busiest cobbled streets are tarmacked, unless the Conservation law protects them. Called once a day
    /// with a count of buildings near a point.
    /// </summary>
    public void Wear(System.Func<Vector3, int> buildingsNear)
    {
        if (!Eras.On) return;
        for (int i = protectedCount; i < segments.Count; i++)
        {
            var s = segments[i];
            if (s.bridge != null) continue;
            int surf = s.surface == 0 ? (s.cobbled ? 2 : 3) : s.surface;
            int n = buildingsNear(s.c);
            if (surf == 1 && n >= (Eras.Current >= 2 ? 3 : 6))
            {
                SetSurface(s, 2);
                if (!firstCobbled) { firstCobbled = true; Chronicle.Add(Chronicle.Kind.Civic, "So many feet and carts used one track that it was paved with cobbles: " + Town.Name + "'s first proper street."); }
            }
            else if (surf == 2 && Eras.Current >= Eras.Twentieth && n >= 8 && !Laws.KeepOldLook) SetSurface(s, 3);
        }
    }
    public static bool firstCobbled;
    bool loadingRoads;
    Material cobbleMat;

    /// <summary>Granite setts (a photograph: worn stones, moss in the joints), the paving of English streets before
    /// tarmac; one stone is about 12 cm, so the 8 m road takes the photo four times across.</summary>
    static Material flagsMat;
    /// <summary>York stone flags, the pavement of Georgian and Victorian towns (concrete slabs came later).</summary>
    static Material Flags()
    {
        if (flagsMat == null)
        {
            flagsMat = BuildingFactory.Photo("Ashlar", new Vector2(1.3f, 1.3f), new Color(0.82f, 0.78f, 0.7f));
            if (flagsMat.HasProperty("_Smoothness")) flagsMat.SetFloat("_Smoothness", 0.25f);
        }
        return flagsMat;
    }

    static Material Setts()
    {
        var m = BuildingFactory.Photo("Setts", new Vector2(4f, 4f), new Color(0.86f, 0.84f, 0.8f));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
        return m;
    }

    bool Commit(Vector3 a, Vector3 c, Vector3 b, bool bridge = false)
    {
        bool cobbled = cobbleNext ?? (Eras.On && Eras.Current < Eras.Twentieth);
        // new streets in the early eras start as dirt tracks and are paved as the town fills in around them
        int surface = surfaceNext != 0 ? surfaceNext : cobbleNext != null ? 0 : !Eras.On ? 3 : Eras.Current < Eras.Victorian ? 1 : Eras.Current < Eras.Twentieth ? 2 : 3;
        if (bridge && surface == 1) surface = 2;            // a bridge deck is paved, never a dirt track (nor tarmac before its time)
        if (surface == 1 || surface == 2) cobbled = surface == 2;
        if (cobbled && cobbleMat == null)
        {
            cobbleMat = Setts();
        }
        var pts = Sample(a, c, b);
        if (cobbleNext == null && !loadingRoads && !Land.AllOn(pts)) { Say("The road would leave your land (Land: buy more)"); return false; }
        float length = Length(pts);
        float cost = length * (bridge ? Bridges.CostPerMeter : CostPerMeter);
        if (cost > money) { Say("Not enough money"); return false; }
        money -= cost;
        totalMeters += length;

        // a bridge's deck heights must be known before its road surface is shaped
        Bridges.Span span = null;
        if (bridge) { span = Bridges.Make(a, b); Bridges.Register(span); }

        var go = new GameObject(bridge ? "Bridge" : "Road");
        int era = eraNext >= 0 ? eraNext : Eras.On ? Eras.Current : Eras.Modern;
        if (span != null) Bridges.BuildStructure(go, span, era);
        go.transform.SetParent(transform, false);
        // asphalt with lane markings
        Part(go, "Asphalt", RoadMesh.Strip(pts, 0f, RoadWidth, 0.3f), cobbled ? cobbleMat : roadMat);
        // raised sidewalks on both sides
        float sw = RoadWidth * 0.5f + SidewalkWidth * 0.5f;
        Part(go, "SidewalkL", RoadMesh.Strip(pts, -sw, SidewalkWidth, 0.48f), lineMat);
        Part(go, "SidewalkR", RoadMesh.Strip(pts, sw, SidewalkWidth, 0.48f), lineMat);
        // plain asphalt patches where roads meet / end
        Part(go, "JunctionA", RoadMesh.Disc(a, RoadWidth * 0.5f + 0.3f, 0.32f), cobbled ? cobbleMat : plainMat);
        Part(go, "JunctionB", RoadMesh.Disc(b, RoadWidth * 0.5f + 0.3f, 0.32f), cobbled ? cobbleMat : plainMat);

        var seg = new Segment { go = go, a = a, c = c, b = b, cost = cost, bridge = span, cobbled = cobbled, surface = surface, era = era, year = loadingRoads ? yearNext : Eras.On ? BuildingRecord.Now : 0 };
        segments.Add(seg);
        if (surface == 1 && span == null) SetSurface(seg, 1);
        ShowPavements(seg, Eras.On ? Eras.Current : Eras.Modern);
        if (!loadingRoads) RefreshCaps();
        GameState.roadPts.AddRange(pts);
        GameState.roadPaths.Add(pts.ToArray());
        if (TreeSystem.Instance != null) TreeSystem.Instance.ClearAlong(pts, RoadWidth * 0.5f + SidewalkWidth + 2f);
        AddNode(a);
        AddNode(b);
        return true;
    }

    void AddNode(Vector3 p)
    {
        foreach (var n in nodes) if (Vector3.Distance(n, p) < 0.5f) return;
        nodes.Add(p);
    }

    /// <summary>Removes the player's road or bridge nearest to a point (within the road's width). Half the cost back.</summary>
    public bool RemoveNear(Vector3 p)
    {
        int best = -1; float bd = 6f * 6f;
        for (int i = protectedCount; i < segments.Count; i++)
        {
            var pts = Sample(segments[i].a, segments[i].c, segments[i].b);
            foreach (var q in pts)
            {
                float dx = q.x - p.x, dz = q.z - p.z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = i; }
            }
        }
        if (best < 0) return false;
        var s = segments[best];
        segments.RemoveAt(best);
        money += s.cost * 0.5f;
        totalMeters -= s.cost / (s.bridge != null ? Bridges.CostPerMeter : CostPerMeter);
        Fx.AddDust((s.a + s.b) * 0.5f + Vector3.up * Terra.RoadHeight((s.a.x + s.b.x) * 0.5f, (s.a.z + s.b.z) * 0.5f), 4f, 1.2f);
        Destroy(s.go);
        RebuildNodes();
        Cancel();
        Say((s.bridge != null ? "Bridge" : "Road") + " removed (half the cost refunded)");
        return true;
    }

    void Undo()
    {
        if (segments.Count <= protectedCount) return;
        var s = segments[segments.Count - 1];
        segments.RemoveAt(segments.Count - 1);
        money += s.cost;
        totalMeters -= s.cost / (s.bridge != null ? Bridges.CostPerMeter : CostPerMeter);
        Chronicle.Remove(s.story);
        Destroy(s.go);
        RebuildNodes();
        Cancel();
    }

    // ------------------------------------------------------------------------------------------------ the time-lapse

    /// <summary>Road paths hidden by the time-lapse (not laid yet in the year shown); lamps and hedges follow.</summary>
    public static readonly HashSet<Vector3[]> HiddenPaths = new HashSet<Vector3[]>();
    public static int HiddenVersion;
    readonly Dictionary<Segment, int> firstUse = new Dictionary<Segment, int>();

    /// <summary>When a road was first needed: the year it was laid or, if earlier, the year of the oldest building
    /// along it (a street laid out later often follows an older lane; older saves have no road years at all).</summary>
    int FirstUse(Segment s)
    {
        if (firstUse.TryGetValue(s, out int y)) return y;
        y = s.year > 0 ? s.year : int.MaxValue;
        if (ZoneSystem.Instance != null)
            foreach (var p in Sample(s.a, s.c, s.b)) y = Mathf.Min(y, ZoneSystem.Instance.EarliestNear(p, 12f));
        if (y == int.MaxValue) y = 0;                 // nothing known: always shown
        firstUse[s] = y;
        return y;
    }

    /// <summary>Hides the roads not laid by year y (0 = the present: everything back).</summary>
    public void ShowYear(int y)
    {
        HiddenPaths.Clear();
        if (y <= 0) firstUse.Clear();
        for (int i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            bool show = y <= 0 || i < highwayCount || FirstUse(s) <= y;   // the old highway through the valley was always there
            if (s.go != null && s.go.activeSelf != show) s.go.SetActive(show);
            if (!show && i < GameState.roadPaths.Count) HiddenPaths.Add(GameState.roadPaths[i]);
        }
        HiddenVersion++;
    }

    // ------------------------------------------------------------------------------------------------ junction caps

    Transform capRoot;

    /// <summary>
    /// Where roads meet at an angle (a bend, a T or a crossroads), a round patch of the road's own surface is laid
    /// over the meeting point, so pavements end at the corner instead of running across the other road.
    /// </summary>
    public void RefreshCaps()
    {
        if (capRoot == null) { capRoot = new GameObject("JunctionCaps").transform; capRoot.SetParent(transform, false); }
        foreach (Transform ch in capRoot) { var mf = ch.GetComponent<MeshFilter>(); if (mf != null) Destroy(mf.sharedMesh); Destroy(ch.gameObject); }
        if (loadingRoads) return;
        var ends = new Dictionary<Vector2Int, List<(Vector3 at, Vector3 dir, Segment seg)>>();
        foreach (var sg in segments)
        {
            if (sg.go != null && !sg.go.activeSelf) continue;       // hidden by the time-lapse
            foreach (bool startEnd in new[] { true, false })
            {
                Vector3 at = startEnd ? sg.a : sg.b;
                Vector3 dir = (startEnd ? sg.c - sg.a : sg.c - sg.b); dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = startEnd ? sg.b - sg.a : sg.a - sg.b;
                dir.y = 0f; dir.Normalize();
                var key = new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.z));
                if (!ends.TryGetValue(key, out var l)) ends[key] = l = new List<(Vector3, Vector3, Segment)>();
                l.Add((at, dir, sg));
            }
        }
        foreach (var kv in ends)
        {
            var l = kv.Value;
            if (l.Count < 2) continue;
            // two roads in a straight line need no cap
            if (l.Count == 2 && Vector3.Dot(l[0].dir, l[1].dir) < -0.94f) continue;
            if (l.Exists(e => e.seg.bridge != null)) continue;
            // the cap takes the surface the road is showing (tarmac shows as plain asphalt, without lane markings)
            Material m = null;
            foreach (var r in l[0].seg.go.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Asphalt") { m = r.sharedMaterial; break; }
            if (m == null || m == roadMat) m = plainMat;
            if (m == dirtMat && dirtMat != null) m = Mud();        // ruts belong to the lane, not to the meeting point
            var g = new GameObject("Cap");
            g.transform.SetParent(capRoot, false);
            bool lane = m == mudMat && mudMat != null;          // dirt lanes have no pavements: a smaller patch
            g.AddComponent<MeshFilter>().sharedMesh = CapMesh(l[0].at, lane ? RoadWidth * 0.5f + 0.2f : RoadWidth * 0.5f + SidewalkWidth + 0.35f, lane ? 0.31f : 0.5f);
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>A flat disc with its texture laid in world space, at the same scale as the road (one road width a tile).</summary>
    static Mesh CapMesh(Vector3 centre, float radius, float y)
    {
        const int n = 28;
        var v = new Vector3[n + 1]; var uv = new Vector2[n + 1]; var t = new int[n * 3];
        float h = Terra.RoadHeight(centre.x, centre.z) + y;
        v[0] = new Vector3(centre.x, h, centre.z); uv[0] = new Vector2(centre.x / RoadWidth, centre.z / RoadWidth);
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            float x = centre.x + Mathf.Cos(a) * radius, z = centre.z + Mathf.Sin(a) * radius;
            v[i + 1] = new Vector3(x, Mathf.Max(h, Terra.RoadHeight(x, z) + y), z);
            uv[i + 1] = new Vector2(x / RoadWidth, z / RoadWidth);
            t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % n + 1; t[i * 3 + 2] = i + 1;
        }
        var m = new Mesh { name = "gen" };
        m.vertices = v; m.uv = uv; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
        if (m.normals.Length > 0 && m.normals[0].y < 0f) { System.Array.Reverse(t); m.triangles = t; m.RecalculateNormals(); }
        return m;
    }

    /// <summary>Raised pavements came with the Georgian paving acts (Westminster, 1762, then towns across England);
    /// earlier streets have none, nor does a dirt track.</summary>
    static bool PavementsIn(int era) { return era >= Eras.Georgian; }

    void ShowPavements(Segment sg, int era)
    {
        if (sg.go == null) return;
        bool on = sg.surface != 1 && (sg.bridge != null || PavementsIn(era));
        var mat = era < Eras.Twentieth ? Flags() : lineMat;
        foreach (var r in sg.go.GetComponentsInChildren<MeshRenderer>())
            if (r.name.StartsWith("Sidewalk")) { r.enabled = on; if (mat != null) r.sharedMaterial = mat; }
    }

    void RebuildNodes()
    {
        nodes.Clear();
        Bridges.Clear();
        foreach (var s in segments) if (s.bridge != null) Bridges.Register(s.bridge);
        GameState.roadPts.Clear();
        GameState.roadPaths.Clear();
        foreach (var s in segments)
        {
            AddNode(s.a); AddNode(s.b);
            var sp = Sample(s.a, s.c, s.b);
            GameState.roadPts.AddRange(sp);
            GameState.roadPaths.Add(sp.ToArray());
        }
        RefreshCaps();
    }

    void UpdatePreview()
    {
        if (GameState.tool == Tool.Bridge)
        {
            if (state == 0 || !cursorValid || Vector3.Distance(start, cursor) < 0.5f)
            {
                BridgeStatus = state == 0 ? "" : BridgeStatus;
                previewRoot.SetActive(false);
                return;
            }
            string why = Bridges.Check(start, cursor, money, out string note);
            bridgeOk = why == null;
            BridgeStatus = why ?? note ?? "";
            previewMat.SetColor("_BaseColor", bridgeOk ? new Color(0.3f, 0.8f, 0.4f) : new Color(0.9f, 0.25f, 0.2f));
            previewRoad.sharedMesh = Bridges.PreviewMesh(Bridges.Make(start, cursor));
            previewRoot.SetActive(true);
            return;
        }
        if (previewMat.HasProperty("_BaseColor")) previewMat.SetColor("_BaseColor", new Color(0.3f, 0.8f, 0.4f));
        if (state == 0 || !cursorValid || Vector3.Distance(start, cursor) < 0.5f)
        {
            previewRoot.SetActive(false);
            return;
        }
        Vector3 a = start, c, b = cursor;
        if (state == 2) { c = bend; }
        else c = (a + b) * 0.5f;
        if (state == 1 && curveMode) c = (a + b) * 0.5f; // straight guide until the bend is placed

        previewRoad.sharedMesh = RoadMesh.Ribbon(Sample(a, c, b), RoadWidth, 0.45f);
        previewRoot.SetActive(true);
    }

    // ---- curve helpers ----
    static List<Vector3> Sample(Vector3 a, Vector3 c, Vector3 b)
    {
        float approx = Vector3.Distance(a, c) + Vector3.Distance(c, b);
        int n = Mathf.Clamp(Mathf.CeilToInt(approx / 2f), 6, 80);
        var pts = new List<Vector3>(n + 1);
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, u = 1f - t;
            pts.Add(u * u * a + 2f * u * t * c + t * t * b);
        }
        return pts;
    }

    static float Length(List<Vector3> pts)
    {
        float l = 0f;
        for (int i = 1; i < pts.Count; i++) l += Vector3.Distance(pts[i - 1], pts[i]);
        return l;
    }

    void Say(string m) { GameState.Toast(m); }

    public bool CurveMode { get { return curveMode; } }
}
