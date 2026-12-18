using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Zoning + building growth + simple economy.
/// Paint Residential / Commercial / Industrial next to roads; buildings grow on their own
/// depending on demand. Bulldoze removes zones.
/// </summary>
public class ZoneSystem : MonoBehaviour
{
    const float Cell = 8f;
    const float MinRoadDist = 10f;    // keep cells off the road and sidewalk
    const float MaxRoadDist = 28f;    // zones must be near a road
    const int BrushCells = 2;         // brush radius in cells
    const float PaintCost = 4f;

    class Plot
    {
        public Tool zone;
        public int level;             // 0 = empty, 1..3 = building size
        public GameObject pad;
        public GameObject building;
        public int seed;
        public int net = -1;          // which road network it is on (for power, water, sewage, rubbish)
        public Vector3 access;        // where its driveway meets the road (trips start and end here)
        public int style = Eras.Modern + 1;   // era the building was put up in, plus one (0 in an old save = modern)
        public bool hasAccess;
        public BuildingRecord record;  // the building's history (null while the lot is empty)
        public float ox, oz, rot;      // moved by hand: offset on the plot (metres, along the building) and extra turn
    }

    public static ZoneSystem Instance;
    Material lotGarden, lotPaving, lotYard;
    void Awake() { Instance = this; }

    readonly Dictionary<Vector2Int, Plot> plots = new Dictionary<Vector2Int, Plot>();
    readonly List<Vector2Int> keys = new List<Vector2Int>();
    Material resPad, comPad, indPad, farmPad, lotSoil;

    Material PadMat(Tool z) { return z == Tool.Residential ? resPad : z == Tool.Commercial ? comPad : z == Tool.Farm ? farmPad : indPad; }
    /// <summary>A photographed ground texture (grass or earth) for gardens and plots, tinted to the land around.</summary>
    static Material Ground(string set, Color tint, float tile)
    {
        var tex = Resources.Load<Texture2D>("PBR/" + set + "_BaseColor");
        if (tex == null) return null;
        tex.anisoLevel = 8;
        var m = Mats.MakeTex(tex, 0.03f);
        m.mainTextureScale = new Vector2(tile, tile);
        var n = Resources.Load<Texture2D>("PBR/" + set + "_Normal");
        if (n != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", n); m.SetTextureScale("_BumpMap", new Vector2(tile, tile)); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        return m;
    }
    Material LotMat(Tool z) { return z == Tool.Residential ? lotGarden : z == Tool.Commercial ? lotPaving : z == Tool.Farm ? lotSoil : lotYard; }

    /// <summary>Farmland can reach further from the road than buildings.</summary>
    static float MaxDist(Tool z) { return z == Tool.Farm ? 70f : MaxRoadDist; }
    float simTimer;
    Vector3 hoverPos;
    bool hoverValid;
    GameObject brush;

    static readonly int[] ResCap = { 0, 8, 20, 45 };
    static readonly int[] ComCap = { 0, 4, 10, 22 };
    static readonly int[] IndCap = { 0, 5, 12, 26 };

    void Start()
    {
        // zoned but empty lots keep their zone colour, muted so the town doesn't look painted
        resPad = Mats.Make(new Color(0.36f, 0.58f, 0.34f));
        comPad = Mats.Make(new Color(0.34f, 0.47f, 0.70f));
        indPad = Mats.Make(new Color(0.72f, 0.62f, 0.30f));
        farmPad = Mats.Make(new Color(0.50f, 0.41f, 0.26f));
        lotSoil = Ground("T_Sand", new Color(0.55f, 0.45f, 0.36f), 2.5f) ?? Mats.Make(new Color(0.34f, 0.27f, 0.19f));
        // the same photographed grass, scale and tint as the land around, so a garden reads as part of the field
        lotGarden = Ground("T_Grass", new Color(0.92f, 1.12f, 0.80f) * 0.97f, Cell / 13f) ?? Mats.Make(new Color(0.25f, 0.33f, 0.18f));
        // shop forecourts and works yards: photographed setts and worn stone, not flat grey
        lotPaving = Ground("Setts", new Color(0.92f, 0.9f, 0.86f), Cell / 2f) ?? Mats.MakeTex(TexGen.Sidewalk(), 0.1f);
        lotYard = Ground("Rubble", new Color(0.78f, 0.75f, 0.7f), Cell / 3f) ?? Mats.MakeTex(TexGen.Concrete(), 0.1f);

        brush = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        brush.name = "Brush";
        Destroy(brush.GetComponent<Collider>());
        brush.transform.localScale = new Vector3((BrushCells * 2 + 1) * Cell, 0.05f, (BrushCells * 2 + 1) * Cell);
        brush.GetComponent<Renderer>().sharedMaterial = Mats.Make(new Color(1f, 1f, 1f));
        brush.SetActive(false);
        if (GameState.demo) StartCoroutine(DemoFill());
    }

    System.Collections.IEnumerator DemoFill()
    {
        yield return null; yield return null;
        var cam = Camera.main.GetComponent<RtsCamera>();
        if (cam != null)
        {
            cam.focus = new Vector3(105f, 0f, 10f); cam.distance = 150f; cam.pitch = 42f; cam.yaw = 20f;
            // cam.txt = "x z distance pitch yaw" lets me test close-ups
            if (DevSettings.Has("cam.txt"))
            {
                var t = DevSettings.Text("cam.txt").Split(new[] { ' ', ',', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (t.Length >= 5)
                {
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    cam.focus = new Vector3(float.Parse(t[0], inv), 0f, float.Parse(t[1], inv));
                    cam.distance = float.Parse(t[2], inv); cam.pitch = float.Parse(t[3], inv); cam.yaw = float.Parse(t[4], inv);
                }
            }
        }
        for (int cx = -3; cx < 28; cx++)
            for (int cz = -16; cz < 20; cz++)
            {
                var c = new Vector2Int(cx, cz);
                Vector3 wc = CellCenter(c);
                if (wc.y < Terra.WaterLevel + 0.6f) continue;
                float d = GameState.DistToRoad(wc);
                if (d < MinRoadDist || d > MaxRoadDist) continue;
                if (NearService(wc)) continue;
                int k = Mathf.Abs(cx * 7 + cz * 13) % 10;
                Tool z = wc.x > 120f && wc.z < 20f ? Tool.Industrial : k < 6 ? Tool.Residential : k < 9 ? Tool.Commercial : Tool.Industrial;
                Add(c, z);
            }
        // test.txt containing "farm" plants a block of fields west of town, for screenshots
        if (DevSettings.TestHas("farm"))
        {
            GameState.money += 5000f;
            for (int cx = -14; cx <= -4; cx++)
                for (int cz = 5; cz <= 10; cz++)
                    TryZoneCell(new Vector2Int(cx, cz), Tool.Farm);
            EndStroke();
        }
        GameState.demandR = GameState.demandC = GameState.demandI = 1f;
        int demoMax = DevSettings.TryInt("maxlevel.txt", out int ml) ? Mathf.Clamp(ml, 1, 3) : 3;
        int made = 0, lastYield = 0;
        deferShapes = true;
        for (int i = 0; i < 6; i++)
            foreach (var c in new List<Vector2Int>(keys))
            {
                if (!plots.TryGetValue(c, out var p)) continue;
                if (p.level == 0) { Build(c, p); made++; }
                else if (p.level < Mathf.Min(demoMax, MaxLevel(p)) && Random.value < 0.5f) { p.level++; ShapeBuilding(c, p); made++; }
            }
        deferShapes = false;
        if (Eras.On && !DevSettings.TestHas("newtown")) AgeShowcase(false);
        int shaped = 0;
        foreach (var c in deferred)
        {
            if (!plots.TryGetValue(c, out var p) || p.level <= 0) continue;
            ShapeBuilding(c, p);
            if (++shaped % 25 == 0) yield return null;      // build the showcase town over many frames instead of freezing
        }
        deferred.Clear();
        if (DevSettings.TestHas("demolish")) StartCoroutine(DevDemolish());
    }

    System.Collections.IEnumerator DevDemolish()
    {
        yield return new WaitForSecondsRealtime(14f);
        int n = 0;
        foreach (var c in new List<Vector2Int>(keys))
        {
            if (!plots.TryGetValue(c, out var p) || p.level <= 0 || p.zone == Tool.Farm) continue;
            if (n % 2 == 0) Remove(c, "demolished"); else Burn(c, "burned down");
            if (++n >= 8) break;
        }
        Debug.Log("[demolish] " + n + " buildings pulled down or burned; site ledger now holds " + SiteLedger.Count);
    }

    /// <summary>The showcase town in the 1,000 Years game: its buildings went up over the centuries before today,
    /// more of them recently, each in the style of its own year.</summary>
    void AgeShowcase(bool shape = true)
    {
        int now = Eras.Year, first = Eras.List[0].start;
        if (now <= first) return;
        var rng = new System.Random(4321);
        foreach (var kv in plots)
        {
            var p = kv.Value;
            if (p.level <= 0 || p.zone == Tool.Farm) continue;
            int year = now - Mathf.RoundToInt((now - first) * Mathf.Pow((float)rng.NextDouble(), 1.8f));
            p.style = Eras.EraOf(year) + 1;
            NewRecord(p, year);
            if (shape) ShapeBuilding(kv.Key, p);
        }
    }

    void Update()
    {
        if (HistoryYear > 0) { BuildHistory(); return; }   // the time-lapse: nothing is built or zoned in the past
        var mouse = Mouse.current;
        var cam = Camera.main;
        if (mouse == null || cam == null) return;

        bool zoning = GameState.IsZoneTool(GameState.tool);
        UpdateGrid(zoning && GameState.tool != Tool.Bulldoze);
        if (mouse.leftButton.wasReleasedThisFrame) EndStroke();
        hoverValid = false;
        if (zoning && !GameState.PointerOverUI(mouse.position.ReadValue()))
        {
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, 2000f))
            {
                hoverValid = true;
                hoverPos = new Vector3(hit.point.x, 0f, hit.point.z);
                if (mouse.leftButton.isPressed)
                {
                    bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                    if (shift && GameState.tool != Tool.Bulldoze) { if (mouse.leftButton.wasPressedThisFrame) ZoneStreet(hoverPos); }
                    else Paint(hoverPos);
                }
            }
        }

        brush.SetActive(hoverValid);
        if (hoverValid)
        {
            Vector2Int c = ToCell(hoverPos);
            brush.transform.position = CellCenter(c) + Vector3.up * 0.12f;
            Color col = GameState.tool == Tool.Bulldoze ? new Color(0.9f, 0.2f, 0.2f)
                      : GameState.tool == Tool.Residential ? new Color(0.35f, 0.9f, 0.4f)
                      : GameState.tool == Tool.Commercial ? new Color(0.35f, 0.6f, 1f)
                      : new Color(1f, 0.85f, 0.3f);
            var m = brush.GetComponent<Renderer>().sharedMaterial;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        }

        simTimer += Time.deltaTime;
        if (simTimer >= 1.5f) { simTimer = 0f; Tick(); }
    }

    // ---------- painting ----------
    static Vector2Int ToCell(Vector3 p) { return new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell)); }
    static Vector3 CellCenter(Vector2Int c)
    {
        float x = (c.x + 0.5f) * Cell, z = (c.y + 0.5f) * Cell;
        return new Vector3(x, Terra.Height(x, z), z);
    }

    void Paint(Vector3 pos)
    {
        Vector2Int centre = ToCell(pos);
        for (int dx = -BrushCells; dx <= BrushCells; dx++)
            for (int dz = -BrushCells; dz <= BrushCells; dz++)
            {
                var c = new Vector2Int(centre.x + dx, centre.y + dz);
                if (GameState.tool == Tool.Bulldoze) { Remove(c); continue; }

                Vector3 wc = CellCenter(c);
                if (Mathf.Abs(wc.x) > Terra.BuildLimit || Mathf.Abs(wc.z) > Terra.BuildLimit) continue;
                if (wc.y < Terra.WaterLevel + 0.6f) continue;   // no building in the river
                float d = GameState.DistToRoad(wc);
                if (d < MinRoadDist || d > MaxDist(GameState.tool)) continue;
                if (NearService(wc)) continue;
                if (!Land.IsOwned(wc)) continue;
                if (plots.TryGetValue(c, out Plot existing))
                {
                    if (existing.zone == GameState.tool) continue;
                    Remove(c);
                }
                if (GameState.money < PaintCost) { GameState.Toast("Not enough money"); return; }
                GameState.money -= PaintCost;
                Add(c, GameState.tool);
                stroke.Add(c);
            }
    }

    // ---------- zoning grid (the squares you can zone, shown while a zone tool is selected) ----------
    GameObject gridGo;
    Mesh gridMesh;
    int gridKey = -1;

    void UpdateGrid(bool show)
    {
        if (!show) { if (gridGo != null) gridGo.SetActive(false); return; }
        if (gridGo == null)
        {
            gridGo = new GameObject("ZoningGrid");
            gridGo.transform.SetParent(transform, false);
            gridMesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            gridGo.AddComponent<MeshFilter>().sharedMesh = gridMesh;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var m = sh != null ? new Material(sh) : Mats.Make(Color.white);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.96f, 0.96f, 0.92f));
            var mr = gridGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        gridGo.SetActive(true);

        // rebuild only when roads, services or the kind of zone change
        int key = unchecked(GameState.roadVersion * 7919 + GameState.roadPts.Count * 31 + GameState.services.Count * 7 + (GameState.tool == Tool.Farm ? 1 : 0));
        if (key == gridKey) return;
        gridKey = key;

        float max = MaxDist(GameState.tool);
        int reach = Mathf.CeilToInt(max / Cell) + 1;
        var cells = new HashSet<Vector2Int>();
        var pts = GameState.roadPts;
        for (int i = 0; i < pts.Count; i += 3)
        {
            var rc = ToCell(pts[i]);
            for (int dx = -reach; dx <= reach; dx++)
                for (int dz = -reach; dz <= reach; dz++)
                    cells.Add(new Vector2Int(rc.x + dx, rc.y + dz));
        }

        var v = new List<Vector3>(); var t = new List<int>();
        const float w = 0.16f, inset = 0.12f;
        foreach (var c in cells)
        {
            Vector3 wc = CellCenter(c);
            if (Mathf.Abs(wc.x) > Terra.BuildLimit || Mathf.Abs(wc.z) > Terra.BuildLimit) continue;
            if (wc.y < Terra.WaterLevel + 0.6f) continue;
            float d = GameState.DistToRoad(wc);
            if (d < MinRoadDist || d > max || NearService(wc) || !Land.IsOwned(wc)) continue;
            float x0 = c.x * Cell + inset, x1 = (c.x + 1) * Cell - inset, z0 = c.y * Cell + inset, z1 = (c.y + 1) * Cell - inset;
            GridLine(v, t, x0, z0, x1, z0 + w);
            GridLine(v, t, x0, z1 - w, x1, z1);
            GridLine(v, t, x0, z0, x0 + w, z1);
            GridLine(v, t, x1 - w, z0, x1, z1);
        }
        gridMesh.Clear();
        gridMesh.SetVertices(v);
        gridMesh.SetTriangles(t, 0);
        gridMesh.RecalculateBounds();
    }

    static void GridLine(List<Vector3> v, List<int> t, float x0, float z0, float x1, float z1)
    {
        int s = v.Count;
        v.Add(new Vector3(x0, Terra.Height(x0, z0) + 0.32f, z0));
        v.Add(new Vector3(x0, Terra.Height(x0, z1) + 0.32f, z1));
        v.Add(new Vector3(x1, Terra.Height(x1, z1) + 0.32f, z1));
        v.Add(new Vector3(x1, Terra.Height(x1, z0) + 0.32f, z0));
        t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3);
    }

    // ---------- undo and street zoning ----------
    readonly List<Vector2Int> stroke = new List<Vector2Int>();

    void EndStroke()
    {
        if (stroke.Count == 0) return;
        var cells = new List<Vector2Int>(stroke);
        stroke.Clear();
        GameState.PushUndo(() =>
        {
            foreach (var c in cells) Remove(c);
            GameState.money += PaintCost * cells.Count;
            GameState.Toast("Zoning undone (" + cells.Count + " cells refunded)");
        });
    }

    bool TryZoneCell(Vector2Int c, Tool zone)
    {
        Vector3 wc = CellCenter(c);
        if (Mathf.Abs(wc.x) > Terra.BuildLimit || Mathf.Abs(wc.z) > Terra.BuildLimit) return false;
        if (wc.y < Terra.WaterLevel + 0.6f) return false;
        float d = GameState.DistToRoad(wc);
        if (d < MinRoadDist || d > MaxDist(zone) || NearService(wc) || !Land.IsOwned(wc)) return false;
        if (plots.TryGetValue(c, out Plot existing)) { if (existing.zone == zone) return false; Remove(c); }
        if (GameState.money < PaintCost) return false;
        GameState.money -= PaintCost;
        Add(c, zone);
        stroke.Add(c);
        return true;
    }

    /// <summary>Shift + click zones both sides of the nearest road for its whole length.</summary>
    void ZoneStreet(Vector3 pos)
    {
        Vector3[] best = null; float bd = 1e9f;
        foreach (var path in GameState.roadPaths)
            foreach (var pt in path)
            {
                float d = (pt.x - pos.x) * (pt.x - pos.x) + (pt.z - pos.z) * (pt.z - pos.z);
                if (d < bd) { bd = d; best = path; }
            }
        if (best == null || bd > 30f * 30f) { GameState.Toast("Shift+click close to a road to zone the whole street"); return; }
        var seen = new HashSet<Vector2Int>();
        int added = 0;
        // a street is cut into a road per block where side streets join it: zone them all, as far as it runs straight on
        foreach (var street in WholeStreet(best))
            for (int i = 0; i < street.Length; i++)
            {
                Vector3 dir = street[Mathf.Min(i + 1, street.Length - 1)] - street[Mathf.Max(i - 1, 0)]; dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) continue;
                dir.Normalize();
                Vector3 right = new Vector3(dir.z, 0f, -dir.x);
                foreach (float off in new[] { -14f, -20f, 14f, 20f })
                {
                    var c = ToCell(street[i] + right * off);
                    if (seen.Add(c) && TryZoneCell(c, GameState.tool)) added++;
                }
            }
        GameState.Toast(added > 0 ? "Zoned " + added + " cells along the street (U to undo)" : "Nothing new to zone there");
    }

    /// <summary>
    /// A road and the roads that carry straight on from its two ends (the next blocks of the same street), up to a
    /// bridge or a bend of more than about twenty degrees.
    /// </summary>
    static List<Vector3[]> WholeStreet(Vector3[] first)
    {
        var street = new List<Vector3[]> { first };
        if (first.Length < 2) return street;
        for (int side = 0; side < 2; side++)
        {
            // walking away from 'first' through its start (side 0) or its end (side 1)
            Vector3 at = side == 0 ? first[0] : first[first.Length - 1];
            Vector3 going = side == 0 ? first[0] - first[1] : first[first.Length - 1] - first[first.Length - 2];
            for (int step = 0; step < 60; step++)
            {
                going.y = 0f;
                if (going.sqrMagnitude < 1e-6f) break;
                going.Normalize();
                Vector3[] next = null; bool fromStart = true; float bestDot = 0.94f;
                foreach (var p in GameState.roadPaths)
                {
                    if (p == null || p.Length < 2 || street.Contains(p)) continue;
                    for (int end = 0; end < 2; end++)
                    {
                        Vector3 e = end == 0 ? p[0] : p[p.Length - 1];
                        if ((e.x - at.x) * (e.x - at.x) + (e.z - at.z) * (e.z - at.z) > 0.36f) continue;
                        Vector3 d = end == 0 ? p[1] - p[0] : p[p.Length - 2] - p[p.Length - 1]; d.y = 0f;
                        if (d.sqrMagnitude < 1e-6f) continue;
                        float dot = Vector3.Dot(d.normalized, going);
                        if (dot > bestDot) { bestDot = dot; next = p; fromStart = end == 0; }
                    }
                }
                if (next == null) break;
                Vector3 mid = next[next.Length / 2];
                if (Bridges.Count > 0 && Bridges.On(mid)) break;            // the street stops at the river
                street.Add(next);
                at = fromStart ? next[next.Length - 1] : next[0];
                going = fromStart ? next[next.Length - 1] - next[next.Length - 2] : next[0] - next[1];
            }
        }
        return street;
    }

    // ---------- roads and the plots in their way ----------
    readonly List<Vector2Int> underRoad = new List<Vector2Int>();

    /// <summary>The zoned squares a road along these samples would lie on: those whose centre is closer to it than a
    /// square may be zoned (a square two away from a sample's own is always further than that).</summary>
    void PlotsUnder(List<Vector3> pts)
    {
        underRoad.Clear();
        float rr = MinRoadDist * MinRoadDist;
        for (int i = 0; i < pts.Count; i++)
        {
            Vector2Int at = ToCell(pts[i]);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var c = new Vector2Int(at.x + dx, at.y + dz);
                    if (!plots.ContainsKey(c)) continue;
                    float x = (c.x + 0.5f) * Cell - pts[i].x, z = (c.y + 0.5f) * Cell - pts[i].z;
                    if (x * x + z * z < rr && !underRoad.Contains(c)) underRoad.Add(c);
                }
        }
    }

    /// <summary>Would a road along these samples run over a building? (Fields and empty lots are not buildings: the
    /// road simply takes them, see ClearForRoad.)</summary>
    public bool BuildingInWay(List<Vector3> pts)
    {
        if (plots.Count == 0) return false;
        PlotsUnder(pts);
        foreach (var c in underRoad)
            if (plots.TryGetValue(c, out Plot p) && p.level > 0 && p.zone != Tool.Farm) return true;
        return false;
    }

    /// <summary>A road has been laid along these samples: the empty lots and fields it lies on go back to open
    /// ground. Returns how many.</summary>
    public int ClearForRoad(List<Vector3> pts)
    {
        if (plots.Count == 0) return 0;
        PlotsUnder(pts);
        int n = 0;
        foreach (var c in underRoad)
        {
            if (!plots.TryGetValue(c, out Plot p) || (p.level > 0 && p.zone != Tool.Farm)) continue;
            Remove(c, "cleared to make way for a new road");
            n++;
        }
        return n;
    }

    void Add(Vector2Int c, Tool zone)
    {
        var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = "Zone";
        Destroy(pad.GetComponent<Collider>());
        pad.transform.SetParent(transform, false);
        pad.transform.position = CellCenter(c) + Vector3.up * 0.15f;
        if (TreeSystem.Instance != null) TreeSystem.Instance.Clear(CellCenter(c), Cell * 0.75f);
        pad.transform.localScale = new Vector3(Cell - 0.4f, 0.08f, Cell - 0.4f);
        SkinPad(pad, zone, false);
        var p = new Plot { zone = zone, pad = pad };
        plots[c] = p;
        keys.Add(c);
        Roadside.Dirty.Add(CellCenter(c));
        if (!loading && zone != Tool.Farm) FrontageChanged(c);
        if (zone == Tool.Farm) Build(c, p);   // a field is planted straight away
    }

    void Remove(Vector2Int c, string why = "demolished")
    {
        if (!plots.TryGetValue(c, out Plot p)) return;
        Roadside.Dirty.Add(CellCenter(c));
        if (p.level > 0 && !loading) SiteLedger.Add(c, p.record, why, (int)p.zone, p.level, p.seed);
        if (p.building != null && !loading && p.level > 0) Fx.AddDust(CellCenter(c), 3.5f, 1.2f);
        if (p.pad != null) Destroy(p.pad);
        if (p.building != null) { BuildingFactory.FreeMeshes(p.building); Destroy(p.building); }
        plots.Remove(c);
        keys.Remove(c);
        if (!loading && p.zone != Tool.Farm) FrontageChanged(c);
    }

    /// <summary>The flood reaches every lot lower than the water; pumps protect the ones they cover.</summary>
    public int FloodHit(float waterY, out int saved)
    {
        saved = 0; int damaged = 0;
        foreach (var c in new List<Vector2Int>(keys))
        {
            var p = plots[c];
            if (p.level <= 0) continue;
            Vector3 pos = CellCenter(c);
            if (pos.y > waterY || Terra.RiverDist(pos.x, pos.z) > 110f) continue;   // only low ground near the river floods
            if (GameState.Covered(Tool.Pump, pos) || RiverWorks.Protected(pos) || (Future.FloodResistant && Random.value < 0.5f)) { saved++; continue; }
            damaged++;
            p.level--;
            if (p.record != null) { p.record.condition = Mathf.Max(0, p.record.condition - 30); p.record.Add("damaged", "damaged by the flood"); }
            if (p.level <= 0) Burn(c, "washed away by the flood"); else ShapeBuilding(c, p);
        }
        return damaged;
    }

    public bool TryRandomBuilt(out Vector2Int cell, out Vector3 pos)
    {
        cell = default; pos = default;
        for (int i = 0; i < 30 && keys.Count > 0; i++)
        {
            var c = keys[Random.Range(0, keys.Count)];
            if (plots[c].level > 0) { cell = c; pos = CellCenter(c); return true; }
        }
        return false;
    }

    /// <summary>Nearest built lot to a point (used by the fire test).</summary>
    public bool TryNearestBuilt(Vector3 near, out Vector2Int cell, out Vector3 pos)
    {
        cell = default; pos = default;
        float best = float.MaxValue;
        foreach (var kv in plots)
        {
            if (kv.Value.level <= 0) continue;
            Vector3 c = CellCenter(kv.Key);
            float d = (c.x - near.x) * (c.x - near.x) + (c.z - near.z) * (c.z - near.z);
            if (d < best) { best = d; cell = kv.Key; pos = c; }
        }
        return best < float.MaxValue;
    }

    /// <summary>A building is destroyed (fire): the lot goes back to an empty zone.</summary>
    public void Burn(Vector2Int c, string why = "burned down")
    {
        if (!plots.TryGetValue(c, out Plot p)) return;
        if (p.level > 0 && !loading) SiteLedger.Add(c, p.record, why, (int)p.zone, p.level, p.seed);
        if (p.building != null) { BuildingFactory.FreeMeshes(p.building); Destroy(p.building); }
        p.building = null; p.level = 0; p.record = null;
        SkinPad(p.pad, p.zone, false);
    }

    void NewRecord(Plot p, int year = 0)
    {
        int era = p.style <= 0 ? Eras.Modern : p.style - 1;
        if (year <= 0) year = BuildingRecord.Now;
        string type = BuildingRecord.TypeOf(era, p.zone, p.level);
        string purpose = p.zone == Tool.Commercial ? Goods.PeriodShopName(Goods.ShopKind(p.seed), era) : p.zone == Tool.Industrial ? Goods.Makers[Goods.IndustryKind(p.seed)] : p.zone == Tool.Farm ? "Farm field" : "Home";
        p.record = new BuildingRecord
        {
            built = year, era = era, type = type, materials = BuildingRecord.MaterialsOf(era, p.zone),
            original = purpose, purpose = purpose, condition = 100, origin = era + 1
        };
        p.record.Add("built", "built as a " + type.ToLowerInvariant() + (p.record.materials.Length > 0 ? " of " + p.record.materials : ""), year);
        p.record.AddOwner(BuildingRecord.Families[Random.Range(0, BuildingRecord.Families.Length)], year);
        Households.Ensure(p.record, p.zone, p.level);
    }

    // ------------------------------------------------------------------------------------------------ the time-lapse

    /// <summary>The year shown by the time-lapse (0 = the present).</summary>
    public static int HistoryYear;
    readonly Dictionary<long, GameObject> ghosts = new Dictionary<long, GameObject>();
    readonly Dictionary<long, System.Action> ghostQueue = new Dictionary<long, System.Action>();
    readonly HashSet<long> wanted = new HashSet<long>();
    public int HistoryPending { get { return ghostQueue.Count; } }

    struct Look { public int era, core, level, year; }

    static int ParseStyle(string text, int fallback)
    {
        int best = int.MaxValue, era = fallback;
        string t = text.ToLowerInvariant();
        for (int i = 0; i < BuildingRecord.StyleNames.Length; i++)
        {
            int k = t.IndexOf(BuildingRecord.StyleNames[i].ToLowerInvariant());
            if (k >= 0 && k < best) { best = k; era = i; }
        }
        return era;
    }

    /// <summary>How a building looked in year y (false: not built yet).</summary>
    static bool LookAt(BuildingRecord r, int level, int y, out Look look)
    {
        look = default;
        if (r == null || r.built > y) return false;
        int era = r.OriginEra, core = -1, yr = r.built, lvl = level;
        foreach (var e in r.events)
        {
            if (e.year > y)
            {
                if (e.kind == "extended") lvl--;
                else if (e.kind == "decay" && e.text.Contains("ruin")) lvl++;
                continue;
            }
            if (e.kind == "rebuilt") { era = ParseStyle(e.text, era); core = -1; yr = e.year; }
            else if (e.kind == "renovated") { core = era; era = ParseStyle(e.text, era); yr = e.year; }
            else if (e.kind == "restored") { era = ParseStyle(e.text, era); core = -1; }
        }
        look = new Look { era = era, core = core, level = Mathf.Clamp(lvl, 1, 3), year = yr };
        return true;
    }

    static long GhostKey(Vector2Int c, Tool zone, Look l, int seed)
    {
        unchecked
        {
            long k = ((long)(c.x & 0xffff) << 48) | ((long)(c.y & 0xffff) << 32);
            int design = l.era * 1000 + (l.core + 1) * 100 + l.level * 10 + (int)zone;
            if (l.era >= Eras.Twentieth) design += (l.year - 1900) * 10000;    // 20th-century designs change with the year
            return k | (uint)(design ^ (seed & 0x7fff) << 16);
        }
    }

    /// <summary>A building as it stood: the same factory, without construction, smoke, driveways or a record.</summary>
    GameObject MakeModel(Vector2Int c, Tool zone, Look l, int seed, int condition)
    {
        Vector3 centre = CellCenter(c);
        Vector3 road = GameState.NearestRoadPoint(centre);
        Vector3 dir = road - centre; dir.y = 0f;
        float yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : 0f;
        BuildingFactory.CurrentAligned = Mathf.Repeat(yaw + 2.5f, 90f) < 5f;
        BuildingFactory.CurrentCore = l.core;
        BuildingFactory.CurrentCondition = condition;
        BuildingFactory.CurrentYear = l.year;
        BuildingFactory.CurrentDistrict = Town.District(centre);
        BuildingFactory.CurrentEra = l.era;
        var go = BuildingFactory.Create(zone, l.level, seed);
        if (go != null && BuildingFactory.CurrentAligned) yaw = Mathf.Round(yaw / 90f) * 90f;
        BuildingFactory.CurrentCore = -1; BuildingFactory.CurrentCondition = 100; BuildingFactory.CurrentAligned = false; BuildingFactory.CurrentYear = 0;
        if (go == null) return null;
        BuildingFactory.Bake(go);
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
        LotDecor.Apply(go, zone, l.level, seed);
        go.name = "History";
        return go;
    }

    void WantGhost(Vector2Int c, Tool zone, Look l, int seed, int condition)
    {
        long key = GhostKey(c, zone, l, seed);
        wanted.Add(key);
        if (ghosts.TryGetValue(key, out var g)) { if (g != null) g.SetActive(true); return; }
        if (!ghostQueue.ContainsKey(key)) ghostQueue[key] = () => { ghosts[key] = MakeModel(c, zone, l, seed, condition); };
    }

    /// <summary>Shows the town as it stood in year y (the time-lapse). EndHistory brings back the present.</summary>
    public void ShowYear(int y)
    {
        HistoryYear = y;
        wanted.Clear();
        var shown = new HashSet<Vector2Int>();
        foreach (var kv in plots)
        {
            var c = kv.Key; var p = kv.Value;
            bool any = false;
            if (p.level > 0 && p.record != null && LookAt(p.record, p.level, y, out Look l))
            {
                any = true;
                bool same = l.era == p.record.era && l.core == p.record.core - 1 && l.level == p.level;
                if (p.building != null) p.building.SetActive(same);
                if (!same) WantGhost(c, p.zone, l, p.seed, p.record.condition);
            }
            else if (p.building != null) p.building.SetActive(false);
            if (!any) any = PastGhost(c, y);
            if (p.pad != null) p.pad.SetActive(any);
            shown.Add(c);
        }
        foreach (var kv in SiteLedger.All) if (!shown.Contains(kv.Key)) PastGhost(kv.Key, y);
        foreach (var kv in ghosts) if (kv.Value != null && !wanted.Contains(kv.Key)) kv.Value.SetActive(false);
        var drop = new List<long>();
        foreach (var k in ghostQueue.Keys) if (!wanted.Contains(k)) drop.Add(k);
        foreach (var k in drop) ghostQueue.Remove(k);
        foreach (var s in GameState.services)
            if (s.go != null) s.go.SetActive(s.record == null || s.record.built <= y);
    }

    /// <summary>A building that has since gone, if one stood on the site in year y.</summary>
    bool PastGhost(Vector2Int c, int y)
    {
        foreach (var pb in SiteLedger.At(c))
        {
            if (pb.built <= 0 || pb.built > y || pb.gone <= y || pb.zone >= 99) continue;
            Tool zone = pb.zone > 0 ? (Tool)(pb.zone - 1) : GuessZone(pb.type);
            int seed = pb.seed != 0 ? pb.seed : c.x * 7919 + c.y * 104729;
            WantGhost(c, zone, new Look { era = pb.era, core = -1, level = Mathf.Clamp(pb.level, 1, 3), year = pb.built }, seed, 80);
            return true;
        }
        return false;
    }

    static Tool GuessZone(string type)
    {
        string t = type.ToLowerInvariant();
        if (t.Contains("shop") || t.Contains("inn") || t.Contains("alehouse") || t.Contains("stall") || t.Contains("pub")) return Tool.Commercial;
        if (t.Contains("workshop") || t.Contains("works") || t.Contains("mill") || t.Contains("factory")) return Tool.Industrial;
        if (t.Contains("field") || t.Contains("farm")) return Tool.Farm;
        return Tool.Residential;
    }

    /// <summary>Back to the present: the history models are thrown away and today's town shown again.</summary>
    public void EndHistory()
    {
        HistoryYear = 0;
        ghostQueue.Clear(); wanted.Clear();
        foreach (var g in ghosts.Values) if (g != null) { BuildingFactory.FreeMeshes(g); Destroy(g); }
        ghosts.Clear();
        foreach (var p in plots.Values)
        {
            if (p.building != null) p.building.SetActive(true);
            if (p.pad != null) p.pad.SetActive(true);
        }
        foreach (var s in GameState.services) if (s.go != null) s.go.SetActive(true);
    }

    void BuildHistory()
    {
        if (ghostQueue.Count == 0) return;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var keys = new List<long>(ghostQueue.Keys);
        foreach (var k in keys)
        {
            var a = ghostQueue[k]; ghostQueue.Remove(k);
            a();
            if (sw.ElapsedMilliseconds > 25) break;      // a few at a time, so the picture keeps moving
        }
    }

    /// <summary>The earliest year anything known was built within r metres (int.MaxValue when nothing is known).</summary>
    public int EarliestNear(Vector3 pos, float r)
    {
        int best = int.MaxValue;
        int cx = Mathf.FloorToInt(pos.x / Cell), cz = Mathf.FloorToInt(pos.z / Cell), n = Mathf.CeilToInt(r / Cell);
        for (int dx = -n; dx <= n; dx++)
            for (int dz = -n; dz <= n; dz++)
            {
                var c = new Vector2Int(cx + dx, cz + dz);
                if (plots.TryGetValue(c, out Plot p) && p.record != null && p.record.built > 0) best = Mathf.Min(best, p.record.built);
                foreach (var pb in SiteLedger.At(c)) if (pb.built > 0) best = Mathf.Min(best, pb.built);
            }
        foreach (var s in GameState.services)
            if (s.record != null && s.record.built > 0 && (s.pos - pos).sqrMagnitude < (r + 8f) * (r + 8f)) best = Mathf.Min(best, s.record.built);
        return best;
    }

    /// <summary>True when a zoned lot lies within r metres of a point (hedges keep clear of lots).</summary>
    public bool PlotNear(Vector3 pos, float r)
    {
        int cx = Mathf.FloorToInt(pos.x / Cell), cz = Mathf.FloorToInt(pos.z / Cell), n = Mathf.CeilToInt(r / Cell);
        for (int dx = -n; dx <= n; dx++)
            for (int dz = -n; dz <= n; dz++)
            {
                var c = new Vector2Int(cx + dx, cz + dz);
                if (!plots.ContainsKey(c)) continue;
                Vector3 cc = CellCenter(c);
                float ex = Mathf.Max(0f, Mathf.Abs(pos.x - cc.x) - Cell * 0.5f), ez = Mathf.Max(0f, Mathf.Abs(pos.z - cc.z) - Cell * 0.5f);
                if (ex * ex + ez * ez < r * r) return true;
            }
        return false;
    }

    /// <summary>Calls f for every standing building: its centre, zone, size and record.</summary>
    // ---------- moving and placing by hand (Move It, Plop the Growables) ----------
    public const float MoveRange = 2.5f;

    /// <summary>Every built plot with its building object (for map views).</summary>
    public void EachPlot(System.Action<GameObject, Tool, int, BuildingRecord, bool> f)
    {
        foreach (var kv in plots)
            if (kv.Value.level > 0 && kv.Value.building != null) f(kv.Value.building, kv.Value.zone, kv.Value.level, kv.Value.record, Polluted(kv.Key));
    }

    /// <summary>The built plot under a world point, if any.</summary>
    public bool BuiltAt(Vector3 world, out Vector2Int cell, out GameObject building)
    {
        cell = ToCell(world); building = null;
        if (!plots.TryGetValue(cell, out Plot p) || p.level <= 0 || p.building == null) return false;
        building = p.building;
        return true;
    }

    /// <summary>Shifts a building on its plot (metres, in the plot's own frame) and turns it; kept in saves.</summary>
    public void Nudge(Vector2Int c, float ox, float oz, float rot)
    {
        if (!plots.TryGetValue(c, out Plot p) || p.level <= 0) return;
        p.ox = Mathf.Clamp(ox, -MoveRange, MoveRange); p.oz = Mathf.Clamp(oz, -MoveRange, MoveRange); p.rot = Mathf.Repeat(rot + 180f, 360f) - 180f;
        if (p.building == null) return;
        Vector3 centre = CellCenter(c);
        Vector3 road = GameState.NearestRoadPoint(centre);
        Vector3 dir = road - centre; dir.y = 0f;
        float yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : 0f;
        if (Mathf.Repeat(yaw + 2.5f, 90f) < 5f) yaw = Mathf.Round(yaw / 90f) * 90f;
        p.building.transform.SetPositionAndRotation(centre + Quaternion.Euler(0f, yaw, 0f) * new Vector3(p.ox, 0f, p.oz), Quaternion.Euler(0f, yaw + p.rot, 0f));
    }

    public void GetNudge(Vector2Int c, out float ox, out float oz, out float rot, out float baseYaw)
    {
        ox = oz = rot = baseYaw = 0f;
        if (!plots.TryGetValue(c, out Plot p) || p.building == null) return;
        ox = p.ox; oz = p.oz; rot = p.rot;
        baseYaw = p.building.transform.eulerAngles.y - p.rot;
    }

    /// <summary>Why a building can't be placed by hand here ("" = it can).</summary>
    public string PlaceProblem(Vector3 world, Tool zone)
    {
        var c = ToCell(world);
        Vector3 wc = CellCenter(c);
        if (Mathf.Abs(wc.x) > Terra.BuildLimit || Mathf.Abs(wc.z) > Terra.BuildLimit) return "off the map";
        if (wc.y < Terra.WaterLevel + 0.6f) return "in the river";
        float d = GameState.DistToRoad(wc);
        if (d < MinRoadDist) return "too close to the road";
        if (d > MaxDist(zone)) return "too far from a road";
        if (NearService(wc)) return "a service building is in the way";
        if (!Land.IsOwned(wc)) return "you don't own this land";
        if (plots.TryGetValue(c, out Plot p) && p.level > 0) return "a building already stands here";
        return "";
    }

    /// <summary>Puts up a building of the chosen kind and size at once (it can still grow or decline afterwards).</summary>
    public bool Place(Vector3 world, Tool zone, int level, out Vector2Int c)
    {
        c = ToCell(world);
        if (PlaceProblem(world, zone).Length > 0) return false;
        if (plots.TryGetValue(c, out Plot old) && old.zone != zone) Remove(c, "cleared");
        if (!plots.ContainsKey(c)) Add(c, zone);
        var p = plots[c];
        if (p.level <= 0) Build(c, p);
        p.level = Mathf.Clamp(level, 1, 3);
        ShapeBuilding(c, p);
        Fx.AddDust(CellCenter(c), 3.5f, 1.2f);
        return true;
    }

    /// <summary>Another design for the same kind of building (a new seed that keeps the shop's trade or the works' goods).</summary>
    public void Redesign(Vector2Int c)
    {
        if (!plots.TryGetValue(c, out Plot p) || p.level <= 0) return;
        if (p.zone == Tool.Commercial) p.seed += 8 * (1 + Random.Range(0, 50));
        else if (p.zone == Tool.Industrial) p.seed += Goods.N * (1 + Random.Range(0, 50));
        else p.seed = Random.Range(0, 1000000);
        ShapeBuilding(c, p);
    }

    public void EachBuilding(System.Action<Vector3, Tool, int, BuildingRecord> f)
    {
        foreach (var kv in plots)
            if (kv.Value.level > 0 && kv.Value.record != null) f(CellCenter(kv.Key), kv.Value.zone, kv.Value.level, kv.Value.record);
    }

    /// <summary>Why a building can't be repaired ("" when it can).</summary>
    public string RepairProblem(Vector3 world)
    {
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0 || p.zone == Tool.Farm || p.record == null) return "Click a building";
        if (p.record.condition >= 90) return "In good repair";
        return "";
    }

    /// <summary>Repairs a building in its own style: a quarter of the materials of building it new.</summary>
    public bool Repair(Vector3 world)
    {
        string why = RepairProblem(world);
        if (why != "") { GameState.Toast(why); return false; }
        var c = ToCell(world); var p = plots[c];
        var need = (float[])Materials.Recipe(p.record.era, p.zone, p.level).Clone();
        for (int i = 0; i < need.Length; i++) need[i] *= 0.25f;
        if (!Materials.Use(need)) { GameState.Toast("Not enough money for the materials"); return false; }
        p.record.condition = 100;
        p.record.Add("repaired", "repaired in its " + BuildingRecord.StyleName(p.record.era).ToLowerInvariant() + " style");
        GameState.Toast("Repaired");
        return true;
    }

    /// <summary>Why a building can't be restored to its original style ("" when it can).</summary>
    public string RestoreProblem(Vector3 world)
    {
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0 || p.zone == Tool.Farm || p.record == null) return "Click a building";
        if (p.record.OriginEra == p.record.era && p.record.core == 0) return "It still has its original look";
        if (Eras.On && Eras.Current < Eras.Victorian) return "Restoring old buildings became a practice in Victorian times";
        return "";
    }

    /// <summary>Restores a building to the style it was first built in (expensive: craftsmen in the old ways).</summary>
    public bool Restore(Vector3 world)
    {
        string why = RestoreProblem(world);
        if (why != "") { GameState.Toast(why); return false; }
        var c = ToCell(world); var p = plots[c];
        var need = (float[])Materials.Recipe(p.record.OriginEra, p.zone, p.level).Clone();
        for (int i = 0; i < need.Length; i++) need[i] *= 1.5f;
        if (!Materials.Use(need)) { GameState.Toast("Not enough money for the materials"); return false; }
        string was = BuildingRecord.StyleName(p.record.era).ToLowerInvariant();
        p.record.era = p.record.OriginEra; p.record.core = 0;
        p.record.materials = BuildingRecord.MaterialsOf(p.record.era, p.zone);
        p.record.condition = 100;
        p.record.Add("restored", "restored to its original " + BuildingRecord.StyleName(p.record.era).ToLowerInvariant() + " appearance (it had a " + was + " look)");
        ShapeBuilding(c, p);
        GameState.Toast("Restored");
        return true;
    }

    /// <summary>Why a building can't change its use ("" when it can).</summary>
    public string ConvertProblem(Vector3 world)
    {
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0 || p.record == null) return "Click a building";
        if (p.zone != Tool.Residential && p.zone != Tool.Commercial) return "Only homes and shops can change use";
        return "";
    }

    /// <summary>A home becomes a shop or a shop a home; the building and its history stay.</summary>
    public bool Convert(Vector3 world)
    {
        string why = ConvertProblem(world);
        if (why != "") { GameState.Toast(why); return false; }
        var c = ToCell(world); var p = plots[c];
        string was = p.record.purpose;
        if (p.zone == Tool.Residential)
        {
            p.zone = Tool.Commercial;
            p.seed = Goods.SeedFor(Goods.PickShop(Town.District(CellCenter(c)), false), 8);
            p.record.purpose = Goods.PeriodShopName(Goods.ShopKind(p.seed), Eras.On ? Eras.Current : Eras.Modern);
        }
        else { p.zone = Tool.Residential; p.record.purpose = "Home"; }
        p.record.Add("converted", "converted from " + Article(was) + " into " + Article(p.record.purpose));
        SkinPad(p.pad, p.zone, true);
        ShapeBuilding(c, p);
        GameState.Toast("Converted into " + Article(p.record.purpose));
        return true;
    }

    static string Article(string use)
    {
        string u = use.ToLowerInvariant();
        return (u == "home" ? "a home" : ("aeiou".IndexOf(u[0]) >= 0 ? "an " : "a ") + u);
    }

    /// <summary>Pulls a building down; the lot stays zoned and a new building will rise in today's style.</summary>
    public bool Demolish(Vector3 world)
    {
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0) return false;
        if (p.record != null && p.record.listed > 0) { GameState.Toast("Listed " + BuildingRecord.Grades[p.record.listed] + ": consent to demolish refused"); return false; }
        if (Laws.KeepOldLook && p.record != null && p.record.Age >= 100) { GameState.Toast("Protected: it's in a conservation area"); return false; }
        Fx.AddDust(CellCenter(ToCell(world)), 3.5f, 1.2f);
        Burn(ToCell(world), "demolished");
        GameState.Toast("Demolished");
        return true;
    }

    /// <summary>Visitors to the listed buildings (and more in a conservation area).</summary>
    float Tourism()
    {
        float t = 0f;
        foreach (var p in plots.Values) if (p.record != null && p.level > 0) t += p.record.TourismIncome;
        // a museum brings its own visitors, and more in a town with much to see
        if (GameState.HasService(Tool.Museum)) t += 15f + Mathf.Min(40f, ListedCount * 0.25f);
        return t * (Laws.KeepOldLook ? 1.5f : 1f);
    }
    public int ListedCount { get { int n = 0; foreach (var p in plots.Values) if (p.record != null && p.level > 0 && p.record.listed > 0) n++; return n; } }

    /// <summary>An air raid: up to n buildings, factories first, are destroyed. Returns how many.</summary>
    public int AirRaid(int n)
    {
        var targets = new List<Vector2Int>();
        foreach (var kv in plots) if (kv.Value.level > 0 && kv.Value.zone == Tool.Industrial) targets.Add(kv.Key);
        foreach (var kv in plots) if (kv.Value.level > 0 && kv.Value.zone != Tool.Farm && kv.Value.zone != Tool.Industrial && Random.value < 0.05f) targets.Add(kv.Key);
        int hit = 0;
        for (int i = 0; i < targets.Count && hit < n; i++)
        {
            if (Random.value < 0.5f) continue;
            var c = targets[i];
            if (plots[c].record != null) plots[c].record.Add("damaged", "bombed in an air raid");
            Fx.AddDust(CellCenter(c), 4f, 1.5f);
            Burn(c, "destroyed in an air raid");
            hit++;
        }
        return hit;
    }

    /// <summary>The buildings that stood on this site before the present one.</summary>
    public List<PastBuilding> PastAt(Vector3 world) { return SiteLedger.At(ToCell(world)); }

    // ---------- renovation and the building inspector ----------
    /// <summary>Why a building can't be renovated ("" when it can).</summary>
    public bool Renovate(Vector3 world) { return Renovate(world, true); }

    public string RenovateProblem(Vector3 world)
    {
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0 || p.zone == Tool.Farm) return "Click a building";
        if (p.record != null && p.record.listed > 0) return "Listed " + BuildingRecord.Grades[p.record.listed] + ": consent refused";
        int now = Eras.On ? Eras.Current : Eras.Modern;
        if (p.record != null && p.record.era >= now) return "Already in today's style";
        if (Laws.KeepOldLook && p.record != null && p.record.Age >= 100) return "Protected: it's in a conservation area";
        return "";
    }

    /// <summary>Rebuilds a building in the style of the current era (a deliberate choice: it loses its old look).</summary>
    /// <summary>Renovates a building in the style of the current era. full: pulled down to the ground and rebuilt
    /// (it loses its old look for ever); otherwise refronted: a new front in today's style, the old house behind it
    /// survives (half the materials).</summary>
    public bool Renovate(Vector3 world, bool full)
    {
        string why = RenovateProblem(world);
        if (why != "") { GameState.Toast(why); return false; }
        var c = ToCell(world); var p = plots[c];
        var need = (float[])Materials.Recipe(Eras.Current, p.zone, p.level).Clone();
        if (!full) for (int i = 0; i < need.Length; i++) need[i] *= 0.5f;
        if (!Materials.Use(need)) { GameState.Toast("Not enough money for the materials"); return false; }
        if (p.record == null) NewRecord(p);
        int old = p.record.era;
        string oldName = BuildingRecord.StyleName(old).ToLowerInvariant();
        p.record.era = Eras.On ? Eras.Current : Eras.Modern;
        string now = BuildingRecord.StyleName(p.record.era).ToLowerInvariant();
        p.record.materials = BuildingRecord.MaterialsOf(p.record.era, p.zone);
        p.record.condition = 100;
        if (full)
        {
            p.record.core = 0;
            p.record.Add("rebuilt", "pulled down and rebuilt in the " + now + " style (it had been " + oldName + ")");
        }
        else
        {
            if (p.record.core == 0) p.record.core = old + 1;
            string coreName = BuildingRecord.StyleName(p.record.core - 1).ToLowerInvariant();
            p.record.materials += " (front); " + BuildingRecord.MaterialsOf(p.record.core - 1, p.zone) + " (behind)";
            p.record.Add("renovated", "given a new " + now + " front; the " + coreName + " house survives behind it");
        }
        ShapeBuilding(c, p);
        GameState.Toast((full ? "Rebuilt" : "Refronted") + " in the " + now + " style");
        return true;
    }

    /// <summary>The record of the building at a point, or null.</summary>
    public BuildingRecord RecordAt(Vector3 world, out int level, out Tool zone)
    {
        level = 0; zone = Tool.None;
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0) return null;
        level = p.level; zone = p.zone;
        if (p.record == null) NewRecord(p);     // older saves: start a record now
        return p.record;
    }

    /// <summary>The centre of the built lot nearest a point (development tools).</summary>
    public bool NearestBuilt(Vector3 near, out Vector3 at)
    {
        bool ok = TryNearestBuilt(near, out _, out at);
        return ok;
    }

    /// <summary>Buildings slowly weather; once a year in the 1,000 Years game.</summary>
    int lastWeatherYear = -1;
    void Weather()
    {
        if (!Eras.On) return;
        int y = Eras.Year;
        if (lastWeatherYear < 0) { lastWeatherYear = y; return; }
        int years = y - lastWeatherYear;
        if (years <= 0) return;
        lastWeatherYear = y;
        bool solvent = GameState.money >= 0f;
        int newlyListed = 0;
        bool longFamily = false; string longText = "";
        {
            var count = new int[7]; int all = 0;
            foreach (var pp in plots.Values) if (pp.record != null && pp.level > 0 && pp.zone != Tool.Farm) { count[Mathf.Clamp(pp.record.OriginEra, 0, 6)]++; all++; }
            for (int i = 0; i < 7; i++) BuildingRecord.OriginShare[i] = all > 0 ? count[i] / (float)all : 0f;
        }
        foreach (var kv in plots)
        {
            var p = kv.Value;
            if (p.record == null || p.level <= 0 || p.zone == Tool.Farm) continue;
            var rec = p.record;
            int before = rec.condition;
            // owners keep their buildings up while times are good: damage heals slowly, wear stops at "weathered"
            // (each building settles at its own level); in hard times (the town in debt) everything runs down
            int kept = 70 + (p.seed & 0x7fffffff) % 26;
            if (solvent) rec.condition = rec.condition < kept ? Mathf.Min(kept, rec.condition + 2 * years) : Mathf.Max(kept, rec.condition - years);
            else rec.condition = Mathf.Max(0, rec.condition - 2 * years);
            if (before >= 30 && rec.condition < 30) rec.Add("decay", "fell into disrepair");
            // statutory listing (the Town and Country Planning Act 1947): the most significant buildings are listed
            if (y >= 1947)
            {
                rec.Significance(out _);
                int grade = rec.lastScore >= 10 ? 3 : rec.lastScore >= 8 ? 2 : rec.lastScore >= 4 ? 1 : 0;   // most listings are Grade II; II* and I are rare
                if (grade > rec.listed)
                {
                    rec.listed = grade;
                    rec.Add("listed", "listed " + BuildingRecord.Grades[grade] + " as a building of special architectural or historic interest", Mathf.Max(1947, y - Random.Range(0, Mathf.Min(10, years))));
                    newlyListed++;
                }
            }
            if (rec.condition < 12 && p.level > 1 && Random.value < Mathf.Min(0.8f, years * 0.05f))
            {
                p.level--;
                rec.Add("decay", "abandoned; part of it fell into ruin");
                ShapeBuilding(kv.Key, p);
            }
            // a house changes hands about once a generation: sold, or inherited by the next generation
            int changes = years >= 20 ? Mathf.Min(8, Mathf.RoundToInt(years / 40f * Random.Range(0.5f, 1.5f))) : (Random.value < years / 40f ? 1 : 0);
            int prev = y - years;
            for (int k = 0; k < changes; k++)
            {
                int when = Mathf.Min(y, prev + 1 + Random.Range(0, Mathf.Max(1, (y - prev) / (changes - k))));
                prev = when;
                if (when <= rec.built) continue;
                Households.Ensure(rec, p.zone, p.level);
                if (Random.value < 0.45f && rec.OwnerNow.Length > 0)
                {
                    rec.AddOwner(rec.OwnerNow, when);
                    Households.Ensure(rec, p.zone, p.level);
                    var o = rec.owners[rec.owners.Count - 1];
                    var ls = Households.Lineages(rec); var lin = ls[ls.Count - 1];
                    rec.Add("owner", "passed to " + o.head + " " + o.name + ", " + o.trade + ", the " + Households.Ordinal(lin.gens) + " generation of the family here", when);
                    int prevFrom = rec.owners.Count >= 2 ? rec.owners[rec.owners.Count - 2].from : lin.from;
                    if (when - lin.from >= 200 && prevFrom - lin.from < 200 && !longFamily) { longFamily = true; longText = "The " + lin.name + " family have lived in the same " + rec.type.ToLowerInvariant() + " in " + Town.Name + " since " + lin.from + ": " + lin.gens + " generations under one roof."; }
                }
                else
                {
                    string fam = BuildingRecord.Families[Random.Range(0, BuildingRecord.Families.Length)];
                    if (fam == rec.OwnerNow) continue;
                    rec.AddOwner(fam, when);
                    Households.Ensure(rec, p.zone, p.level);
                    var o = rec.owners[rec.owners.Count - 1];
                    string how = o.tenure == 1 ? "let to " : o.tenure == 2 ? "let by the council to " : "sold to ";
                    rec.Add("owner", how + o.head + " " + o.name + ", " + o.trade + (p.zone == Tool.Residential ? ", and a household of " + o.size : ""), when);
                }
            }
        }
        if (longFamily) Chronicle.Add(Chronicle.Kind.Milestone, longText);
        if (newlyListed > 0)
            Chronicle.Add(Chronicle.Kind.Civic, newlyListed + (newlyListed == 1 ? " building" : " buildings") + " in " + Town.Name + " " + (newlyListed == 1 ? "was" : "were") + " listed as of special architectural or historic interest. " + ListedCount + " are now protected, and visitors come to see them.");
    }

    public SaveSystem.ZoneSave[] ExportZones()
    {
        var l = new List<SaveSystem.ZoneSave>();
        foreach (var kv in plots)
            l.Add(new SaveSystem.ZoneSave { x = kv.Key.x, y = kv.Key.y, zone = (int)kv.Value.zone, level = kv.Value.level, seed = kv.Value.seed, style = kv.Value.style, record = kv.Value.record, ox = kv.Value.ox, oz = kv.Value.oz, rot = kv.Value.rot });
        return l.ToArray();
    }

    bool loading;

    public void ImportZones(SaveSystem.ZoneSave[] zs)
    {
        // 'loading' is on only while the save is put back (it used to stay on for good after a load, so buildings
        // pulled down later were missing from the site ledger and new ones went up without rising from the ground)
        loading = true;
        try
        {
            lastWeatherYear = -1;
            foreach (var c in new List<Vector2Int>(keys)) Remove(c);
            if (zs == null) return;
            foreach (var z in zs)
            {
                var c = new Vector2Int(z.x, z.y);
                Add(c, (Tool)z.zone);
                var p = plots[c];
                if (z.level <= 0) continue;
                p.seed = z.seed; p.level = z.level; p.style = z.style;
                p.ox = Mathf.Clamp(z.ox, -MoveRange, MoveRange); p.oz = Mathf.Clamp(z.oz, -MoveRange, MoveRange); p.rot = z.rot;
                if (z.record != null) z.record.Migrate();
                p.record = z.record != null && z.record.Valid ? z.record : null;
                if (p.record != null) p.style = p.record.era + 1;
                SkinPad(p.pad, p.zone, true);
                ShapeBuilding(c, p);
            }
        }
        finally { loading = false; }
    }

    readonly HashSet<Vector2Int> industrial = new HashSet<Vector2Int>();

    /// <summary>Homes within about 25 m of a working factory sit in its smog: unhappy, and they stay small.</summary>
    bool Polluted(Vector2Int c)
    {
        if (Laws.SmogHarmless) return false;
        if (industrial.Count == 0) return false;
        for (int dx = -3; dx <= 3; dx++)
            for (int dz = -3; dz <= 3; dz++)
                if (dx * dx + dz * dz <= 9 && industrial.Contains(new Vector2Int(c.x + dx, c.y + dz))) return true;
        return false;
    }

    static bool NearService(Vector3 p)
    {
        foreach (var sv in GameState.services)
        {
            float dx = sv.pos.x - p.x, dz = sv.pos.z - p.z;
            float r = sv.kind == Tool.BusStop ? 4f : sv.kind == Tool.Sports || sv.kind == Tool.TownHall || sv.kind == Tool.HighSchool || sv.kind == Tool.Sewage || sv.kind == Tool.Recycling || sv.kind == Tool.SolarPower ? 16f : 13f;
            if (dx * dx + dz * dz < r * r) return true;
        }
        return false;
    }

    public void ClearNear(Vector3 p, float r)
    {
        for (int i = keys.Count - 1; i >= 0; i--)
        {
            Vector3 c = CellCenter(keys[i]);
            float dx = c.x - p.x, dz = c.z - p.z;
            if (dx * dx + dz * dz < r * r) Remove(keys[i], "cleared to make way for a new building");
        }
    }

    // ---------- simulation ----------
    void Tick()
    {
        Relay();
        // where the factories are, for smog
        industrial.Clear();
        foreach (var kv in plots) if (kv.Value.zone == Tool.Industrial && kv.Value.level > 0) industrial.Add(kv.Key);

        // purge zones whose road is gone (after undo)
        for (int i = keys.Count - 1; i >= 0; i--)
        {
            var c = keys[i];
            if (GameState.DistToRoad(CellCenter(c)) > MaxDist(plots[c].zone) + 6f) Remove(c);
        }

        ComputeStats(out int pop, out int comJobs, out int indJobs);
        int jobs = comJobs + indJobs;
        CountGoods();
        float shortage = 0f;
        for (int g = 0; g < Goods.N; g++) shortage += Mathf.Max(0f, Goods.needed[g] - Goods.produced[g]);
        // high taxes in a zone scare off newcomers there
        GameState.demandR = Mathf.Clamp((jobs * 1.2f - pop + 30f) / 100f - (GameState.taxR - 9f) * 0.04f + Laws.HousingDemand + Charters.HousingDemand + (GameState.HasService(Tool.Station) ? 0.2f : 0f), -1f, 1f);
        GameState.demandC = Mathf.Clamp((pop * 0.4f - comJobs + 15f) / 60f - (GameState.taxC - 9f) * 0.04f, -1f, 1f);
        GameState.demandI = Mathf.Clamp((pop * 0.35f - indJobs + 15f) / 60f + shortage / 150f - (GameState.taxI - 9f) * 0.04f, -1f, 1f);

        CountUtilities();
        Materials.Produce();
        Weather();
        if (RoadTool.Instance != null) RoadTool.Instance.Wear(BuiltNear);

        // growth: try a few random plots
        for (int n = 0; n < 4 && keys.Count > 0; n++)
        {
            var c = keys[Random.Range(0, keys.Count)];
            var p = plots[c];
            // an empty lot behind another empty lot of its kind gives it its turn: a street fills from the road back
            if (p.level == 0 && p.zone != Tool.Farm) { c = FrontLot(c, p); p = plots[c]; }
            float dem = DemandFor(p.zone);
            Vector3 cc = CellCenter(c);
            bool powered = Has(Utilities.U.Power, c, p), watered = Has(Utilities.U.Water, c, p);
            // sewage lets a lot grow past level 1, rubbish collection past level 2
            bool utilitiesForNext = p.level < 1 || (Has(Utilities.U.Sewage, c, p) && (p.level < 2 || Has(Utilities.U.Rubbish, c, p)));
            if (p.level == 0)
            {
                if (p.zone == Tool.Farm || (powered && watered && dem > -0.3f && Random.value < 0.5f + dem * 0.4f && Materials.Use(Materials.Recipe(Eras.Current, p.zone, 1)))) Build(c, p);
            }
            else if (p.zone != Tool.Farm && p.level < MaxLevel(p) && dem > 0.25f && powered && watered && utilitiesForNext && Random.value < 0.25f && CanUpgrade(cc, p.level + 1, p) && !(p.zone == Tool.Residential && Polluted(c))
                     && (p.zone != Tool.Residential || NeedsMet(c, p, null) >= (p.level + 1 >= 3 ? 0.999f : 0.5f))
                     && (p.record == null || p.record.condition >= 40)
                     && Materials.Use(Materials.Recipe(Eras.Current, p.zone, p.level + 1)))
            {
                p.level++;
                if (p.record != null)
                {
                    p.record.extensions++;
                    p.record.Add("extended", "enlarged, keeping its " + BuildingRecord.StyleName(p.record.era).ToLowerInvariant() + " style");
                }
                ShapeBuilding(c, p);
            }
        }

        // economy (one tick = one day)
        ComputeStats(out pop, out comJobs, out indJobs);
        jobs = comJobs + indJobs;
        CountGoods();
        Goods.Settle();
        int noSewage = 0, noRubbish = 0;
        int total = 0, noPower = 0, noWater = 0, safe = 0, clinic = 0, school = 0, parks = 0, homes = 0, smoggy = 0;
        int learn = 0, sport = 0, bus = 0, busShops = 0, landmarks = 0;
        GameState.zoneCount = plots.Count;
        foreach (var kv in plots)
        {
            if (kv.Value.zone == Tool.Farm) continue;   // fields need no power, water or services
            total++;
            Vector3 cp = CellCenter(kv.Key);
            if (!Has(Utilities.U.Power, kv.Key, kv.Value)) noPower++;
            if (!Has(Utilities.U.Water, kv.Key, kv.Value)) noWater++;
            if (!Has(Utilities.U.Sewage, kv.Key, kv.Value)) noSewage++;
            if (!Has(Utilities.U.Rubbish, kv.Key, kv.Value)) noRubbish++;
            if (GameState.Covered(Tool.Police, cp) || GameState.Covered(Tool.Fire, cp)) safe++;
            if (GameState.Covered(Tool.Health, cp)) clinic++;
            if (GameState.Covered(Tool.School, cp)) school++;
            if (GameState.Covered(Tool.Park, cp)) parks++;
            if (GameState.Covered(Tool.Library, cp) || GameState.Covered(Tool.HighSchool, cp)) learn++;
            if (GameState.Covered(Tool.Sports, cp)) sport++;
            if (GameState.Covered(Tool.MarketHall, cp) || GameState.Covered(Tool.Cathedral, cp) || GameState.Covered(Tool.ClockTower, cp)
                || GameState.Covered(Tool.Castle, cp) || GameState.Covered(Tool.Station, cp)) landmarks++;
            if (GameState.Covered(Tool.BusStop, cp)) { bus++; if (kv.Value.zone == Tool.Commercial && kv.Value.level > 0) busShops += ComCap[kv.Value.level]; }
            if (kv.Value.zone == Tool.Residential) { homes++; if (Polluted(kv.Key)) smoggy++; }
        }
        GameState.busCoverage = total == 0 ? 0f : (float)bus / total;
        if (Eras.On)
        {
            var counts = new int[NeedNames.Length]; float sum = 0f; int hs = 0;
            var miss = new List<int>();
            foreach (var kv in plots)
            {
                if (kv.Value.zone != Tool.Residential || kv.Value.level <= 0) continue;
                miss.Clear();
                sum += NeedsMet(kv.Key, kv.Value, miss); hs++;
                foreach (int m in miss) counts[m]++;
            }
            NeedsAverage = hs == 0 ? 1f : sum / hs;
            int worst = -1;
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0 && (worst < 0 || counts[i] > counts[worst])) worst = i;
            TopMissingNeed = worst < 0 ? "" : NeedNames[worst] + "|" + NeedHint(worst);
        }
        else { NeedsAverage = 1f; TopMissingNeed = ""; }
        GameState.sewagePct = total == 0 ? 100f : 100f * (total - noSewage) / total;
        GameState.rubbishPct = total == 0 ? 100f : 100f * (total - noRubbish) / total;

        // daily taxes: about €0.16 per resident, €0.20 per shop job, €0.18 per factory job, each at its own rate
        float payRate = (GameState.powerPct + GameState.waterPct) / 200f;      // buildings without power or water don't pay
        GameState.incomeRes = pop * 0.16f * GameState.taxR / 9f * payRate;
        int markets = 0;
        foreach (var s in GameState.services) if (s.kind == Tool.Market) markets++;
        GameState.incomeShops = ((comJobs + busShops * 0.15f) * 0.20f * GameState.taxC / 9f * payRate + markets * 45f) * Laws.ShopIncome * Charters.ShopIncome;   // bus stops bring shoppers; market stalls pay rent
        GameState.incomeInd = indJobs * 0.18f * GameState.taxI / 9f * payRate * Laws.IndustryIncome * Charters.IndustryIncome;
        GameState.incomeTrade = Goods.exportIncome * Charters.ExportMult + Charters.DailyIncome + Tourism();
        GameState.incomeTickets = GameState.HasService(Tool.Sports) && pop > 1500 ? 40f : 0f;
        GameState.costRoads = GameState.roadMeters * 0.15f * Laws.RoadUpkeep * Future.RoadUpkeep;
        GameState.costServices = GameState.ServiceUpkeep();
        GameState.costImports = Goods.importCost * Charters.ImportMult;
        GameState.costLoan = GameState.loan * 0.002f;
        GameState.costLand = Land.Upkeep() + Mathf.Max(0f, Laws.DailyCost);
        GameState.incomeTrade += Mathf.Max(0f, -Laws.DailyCost);       // tolls and fees
        float income = GameState.incomeRes + GameState.incomeShops + GameState.incomeInd + GameState.incomeTrade + GameState.incomeTickets;
        float upkeep = GameState.costRoads + GameState.costServices + GameState.costImports + GameState.costLoan + GameState.costLand;
        GameState.powerPct = total == 0 ? 100f : 100f * (total - noPower) / total;
        GameState.waterPct = total == 0 ? 100f : 100f * (total - noWater) / total;
        GameState.pollutedPct = homes == 0 ? 0f : 100f * smoggy / homes;
        float svc = total == 0 ? 0f : (safe + clinic + school) / (3f * total);
        GameState.servicePct = 100f * svc;
        GameState.approval = total == 0 ? 75f : Mathf.Clamp(22f + 0.15f * GameState.powerPct + 0.15f * GameState.waterPct + 38f * svc + 10f * (total == 0 ? 0f : (float)parks / total) - 18f * (homes == 0 ? 0f : (float)smoggy / homes) + (GameState.netPerDay >= 0f ? 0f : -10f)
            - (GameState.taxR - 9f) * 1.0f - (GameState.taxC - 9f) * 0.3f - (GameState.taxI - 9f) * 0.2f
            + (GameState.HasService(Tool.TownHall) ? 4f : 0f)
            + 5f * (float)learn / total + 6f * (float)sport / total + 4f * GameState.busCoverage
            + 5f * (float)landmarks / total + (Festivals.Running ? 5f : 0f)
            + (Goods.localShare - 0.5f) * 6f
            - (History.WindowTax ? 3f : 0f)
            + (Eras.On ? (NeedsAverage - 0.5f) * 14f : 0f)
            + Laws.ApprovalBonus + Charters.Approval
            - (pop > 200 ? (100f - GameState.sewagePct) * 0.06f + (100f - GameState.rubbishPct) * 0.08f : 0f), 0f, 100f);
        GameState.netPerDay = income - upkeep;
        GameState.incomeDay = income; GameState.upkeepDay = upkeep;
        GameState.money += GameState.netPerDay;
        int[] goals = { 500, 2000, 6000, 20000 };
        string[] names = { "village", "town", "city", "metropolis" };
        while (GameState.milestone < goals.Length && pop >= goals[GameState.milestone])
        {
            int bonus = 10000 * (GameState.milestone + 1);
            GameState.money += bonus;
            GameState.Toast("Your settlement is now a " + names[GameState.milestone] + "!  +" + Money.Format(bonus));
            GameState.banner = Town.Name + " is now a " + names[GameState.milestone] + "!";
            GameState.bannerUntil = Time.unscaledTime + 4f;
            Chronicle.Add(Chronicle.Kind.Milestone, Town.Name + " grew from a " + (GameState.milestone == 0 ? "hamlet" : names[GameState.milestone - 1]) + " into a " + names[GameState.milestone] + ", with " + pop.ToString("N0") + " residents.");
            GameState.milestone++;
        }
        GameState.population = pop;
        GameState.jobs = jobs;
        GameState.day++;
    }

    /// <summary>
    /// The lot to build on before this empty one: the empty lot of the same zone standing between it and the road, if
    /// there is one (and the one in front of that), else the lot itself. So a street's frontage is built first and
    /// the rows behind follow, as in Cities: Skylines, instead of a back lot going up alone behind a gap.
    /// </summary>
    Vector2Int FrontLot(Vector2Int c, Plot p)
    {
        for (int step = 0; step < 3; step++)
        {
            Vector3 centre = CellCenter(c);
            Vector3 d = GameState.NearestRoadPoint(centre) - centre; d.y = 0f;
            float dist = d.magnitude;
            if (dist < MinRoadDist + Cell * 0.75f) return c;            // on the street itself
            Vector2Int front = ToCell(centre + d / dist * Cell);
            if (front == c || !plots.TryGetValue(front, out Plot q) || q.zone != p.zone || q.level != 0) return c;
            // a front lot that cannot be built on yet (no power or water) does not hold up the lots behind it
            if (!Has(Utilities.U.Power, front, q) || !Has(Utilities.U.Water, front, q)) return c;
            c = front;
        }
        return c;
    }

    /// <summary>Level 2 needs police or fire cover, level 3 also needs a clinic and a school.</summary>
    static bool CanUpgrade(Vector3 p, int toLevel, Plot plot)
    {
        bool safe = GameState.Covered(Tool.Police, p) || GameState.Covered(Tool.Fire, p);
        if (toLevel == 2) return safe;
        // big offices need people with a secondary education nearby
        if (plot.zone == Tool.Commercial && Goods.ShopKind(plot.seed) == Goods.Office && !GameState.Covered(Tool.HighSchool, p)) return false;
        return safe && GameState.Covered(Tool.Health, p) && GameState.Covered(Tool.School, p);
    }

    /// <summary>Petrol stations stay small; pubs, cafés and bakeries stop at two storeys of flats above the shop.</summary>
    static int MaxLevel(Plot p)
    {
        if (p.zone != Tool.Commercial) return 3;
        int k = Goods.ShopKind(p.seed);
        return k == Goods.Petrol ? 1 : (k == Goods.Pub || k == Goods.Cafe || k == Goods.Bakery) ? 2 : 3;
    }

    /// <summary>What a lot is, for the info line when you hover over it.</summary>
    public string Describe(Vector3 world)
    {
        if (!plots.TryGetValue(ToCell(world), out Plot p) || p.level <= 0) return null;
        if (p.record != null && Eras.On) return p.record.type + (p.record.built > 0 ? " (" + p.record.built + ")" : "") + (p.record.condition < 30 ? ", derelict" : "");
        if (p.zone == Tool.Commercial) return Goods.ShopNames[Goods.ShopKind(p.seed)];
        if (p.zone == Tool.Industrial) return Goods.Makers[Goods.IndustryKind(p.seed)];
        if (p.zone == Tool.Farm) return "Farm field";
        return p.level == 1 ? "House" : "Apartments";
    }

    float DemandFor(Tool z)
    {
        return z == Tool.Residential ? GameState.demandR : z == Tool.Commercial ? GameState.demandC : GameState.demandI;
    }

    /// <summary>A random built lot of a zone with a driveway: its road access point and its centre. For vehicle trips.</summary>
    public bool RandomLot(Tool zone, out Vector3 access, out Vector3 centre)
    {
        access = centre = Vector3.zero;
        for (int i = 0; i < 24 && keys.Count > 0; i++)
        {
            var c = keys[Random.Range(0, keys.Count)];
            var p = plots[c];
            if (p.zone != zone || p.level <= 0 || !p.hasAccess || p.building == null) continue;
            access = p.access; centre = CellCenter(c);
            return true;
        }
        return false;
    }

    // ---------- needs (as in Anno): what each era's townsfolk want before their homes grow ----------
    // Each need arrives in an era and stays. A home grows to level 2 when at least half are met and to level 3 when all
    // are; homes with their needs met make people happier. Hover a home to see its needs.
    static readonly string[] NeedNames = { "Food", "A market", "Ale", "A church", "Schooling", "A town hall", "Clean water", "Fire brigade", "Books", "A doctor", "Sewers", "Gas or electric light", "Buses", "Sport", "Recycling" };
    static readonly int[] NeedEra = { 0, 0, 1, 1, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 6 };
    public static string NeedHint(int i)
    {
        string[] h = { "farmland or a watermill", "a riverside market or market hall nearby", "a pub or a brewery", "a cathedral within reach", "a school nearby", "a town hall",
                       "water by road", "a fire station nearby", "a library nearby", "a clinic nearby", "a sewage works by road", "power by road", "a bus stop nearby", "a sports ground nearby", "a recycling centre by road" };
        return h[i];
    }

    bool NeedMet(int i, Vector2Int c, Plot p, Vector3 at)
    {
        switch (i)
        {
            case 0: return Goods.produced[Goods.Food] > 0f;
            case 1: return GameState.Covered(Tool.Market, at) || GameState.Covered(Tool.MarketHall, at);
            case 2: return Goods.shopCount[Goods.Pub] > 0 || Goods.produced[Goods.Drinks] > 0f;
            case 3: return GameState.Covered(Tool.Cathedral, at);
            case 4: return GameState.Covered(Tool.School, at);
            case 5: return GameState.HasService(Tool.TownHall);
            case 6: return GameState.HasService(Tool.Water) || GameState.HasService(Tool.WaterPump) ? Has(Utilities.U.Water, c, p) : false;
            case 7: return GameState.Covered(Tool.Fire, at);
            case 8: return GameState.Covered(Tool.Library, at);
            case 9: return GameState.Covered(Tool.Health, at);
            case 10: return GameState.HasService(Tool.Sewage) && Has(Utilities.U.Sewage, c, p);
            case 11: return Utilities.AnySource(Utilities.U.Power) && Has(Utilities.U.Power, c, p);
            case 12: return GameState.Covered(Tool.BusStop, at);
            case 13: return GameState.Covered(Tool.Sports, at);
            default: return GameState.HasService(Tool.Recycling) && Has(Utilities.U.Rubbish, c, p);
        }
    }

    /// <summary>Share of this era's needs a home has (1 outside the 1,000 Years game). 'missing' lists the unmet ones.</summary>
    float NeedsMet(Vector2Int c, Plot p, List<int> missing)
    {
        if (!Eras.On) return 1f;
        Vector3 at = CellCenter(c);
        float floor = Charters.NeedsFloor;
        int n = 0, met = 0;
        for (int i = 0; i < NeedNames.Length; i++)
        {
            if (NeedEra[i] > Eras.Current) continue;
            n++;
            if (NeedMet(i, c, p, at) || Charters.FreeNeed(i)) met++; else if (missing != null) missing.Add(i);
        }
        return n == 0 ? 1f : Mathf.Max(floor, met / (float)n);
    }

    /// <summary>The need most homes lack, for the advisor ("" when none).</summary>
    public static string TopMissingNeed = "";
    public static float NeedsAverage = 1f;

    /// <summary>A home's needs for the hover label.</summary>
    public string DescribeNeeds(Vector3 world)
    {
        if (!Eras.On || !plots.TryGetValue(ToCell(world), out Plot p) || p.zone != Tool.Residential || p.level <= 0) return null;
        var miss = new List<int>();
        float f = NeedsMet(ToCell(world), p, miss);
        if (miss.Count == 0) return "All needs met";
        string s = "Wants: ";
        for (int i = 0; i < miss.Count && i < 3; i++) s += (i > 0 ? ", " : "") + NeedNames[miss[i]].ToLowerInvariant();
        return s + (miss.Count > 3 ? " …" : "");
    }

    /// <summary>Built lots within about 30 m of a point (how busy a street is).</summary>
    int BuiltNear(Vector3 p)
    {
        int n = 0;
        var c0 = ToCell(p);
        for (int dx = -4; dx <= 4; dx++)
            for (int dz = -4; dz <= 4; dz++)
                if (plots.TryGetValue(new Vector2Int(c0.x + dx, c0.y + dz), out Plot q) && q.level > 0 && q.zone != Tool.Farm) n++;
        return n;
    }

    /// <summary>A plague or cholera year: a share of built lots of a zone lose a level (an empty house goes back to an
    /// empty lot). With onlyWithoutSewers, lots that have sewage are spared. Returns how many were hit.</summary>
    public int Strike(Tool zone, float share, bool onlyWithoutSewers)
    {
        int hit = 0;
        foreach (var c in new List<Vector2Int>(keys))
        {
            var p = plots[c];
            if (p.zone != zone || p.level <= 0 || Random.value > share) continue;
            if (p.record != null && BuildingRecord.EventYear > 0 && p.record.built > BuildingRecord.EventYear) continue;   // not built yet in that year
            if (onlyWithoutSewers && Laws.CholeraProof) continue;
            if (onlyWithoutSewers && Utilities.Served(Utilities.U.Sewage, p.net, c.x * 73856093 ^ c.y * 19349663) && GameState.HasService(Tool.Sewage)) continue;
            hit++;
            p.level--;
            string fam = p.record != null && p.record.OwnerNow.Length > 0 ? " of the " + p.record.OwnerNow + "s" : "";
            if (p.record != null) p.record.Add("emptied", onlyWithoutSewers ? "cholera struck the household" + fam : "plague struck the household" + fam + "; the house stood half empty");
            if (p.level <= 0) Burn(c, onlyWithoutSewers ? "abandoned after cholera" : "abandoned after the plague"); else ShapeBuilding(c, p);
        }
        return hit;
    }

    /// <summary>Works out which road network each lot is on and how much each network needs.</summary>
    void CountUtilities()
    {
        Utilities.BeginDay();
        foreach (var kv in plots)
        {
            var p = kv.Value;
            if (p.zone == Tool.Farm) { p.net = -1; continue; }
            p.net = Utilities.NetworkAt(CellCenter(kv.Key), MaxRoadDist + 6f);
            if (p.level > 0) Utilities.AddLoad(p.net, p.level);
        }
        Utilities.EndDay();
    }

    static bool Has(Utilities.U u, Vector2Int c, Plot p) { return Utilities.Served(u, p.net, c.x * 73856093 ^ c.y * 19349663); }

    /// <summary>What industry makes and what the shops need today.</summary>
    void CountGoods()
    {
        Goods.Clear();
        // the watermill grinds food; the riverside market sells food and bread
        foreach (var s in GameState.services)
        {
            if (s.kind == Tool.Mill) Goods.produced[Goods.Food] += 30f;
            if (s.kind == Tool.Market) { Goods.needed[Goods.Food] += 10f; Goods.needed[Goods.Bread] += 6f; }
        }
        foreach (var p in plots.Values)
        {
            if (p.level <= 0) continue;
            if (p.zone == Tool.Farm) Goods.produced[Goods.Food] += 2.5f * Laws.FoodMult * Charters.FoodMult;
            else if (p.zone == Tool.Industrial)
            {
                int g = Goods.IndustryKind(p.seed);
                Goods.produced[g] += IndCap[p.level] * 1.1f;
                Goods.industryCount[g]++;
            }
            else if (p.zone == Tool.Commercial)
            {
                int k = Goods.ShopKind(p.seed);
                Goods.shopCount[k]++;
                for (int g = 0; g < Goods.N; g++) Goods.needed[g] += ComCap[p.level] * Goods.Need(k, g);
            }
        }
    }

    void ComputeStats(out int pop, out int comJobs, out int indJobs)
    {
        pop = comJobs = indJobs = 0;
        foreach (var p in plots.Values)
        {
            if (p.level <= 0) continue;
            if (p.zone == Tool.Residential) pop += ResCap[p.level];
            else if (p.zone == Tool.Commercial) comJobs += ComCap[p.level];
            else if (p.zone == Tool.Industrial) indJobs += IndCap[p.level];
            else if (p.zone == Tool.Farm) indJobs += 2;   // farm work counts as primary industry
        }
    }

    void Build(Vector2Int c, Plot p)
    {
        p.level = 1;
        // the seed also says what the lot is: which kind of shop, or what the factory makes
        if (p.zone == Tool.Commercial) p.seed = Goods.SeedFor(Goods.PickShop(Town.District(CellCenter(c)), false), 8);
        else if (p.zone == Tool.Industrial) p.seed = Goods.SeedFor(Goods.PickIndustry(), Goods.N);
        else p.seed = Random.Range(0, 1000000);
        p.style = (Eras.On ? Eras.Current : Eras.Modern) + 1;
        NewRecord(p);
        // the lot turns from a zone colour into a garden / paving / concrete yard
        SkinPad(p.pad, p.zone, true);
        ShapeBuilding(c, p);
    }

    // while the showcase town is laid out, buildings grow without being shaped; each is shaped once at the end
    bool deferShapes;
    readonly HashSet<Vector2Int> deferred = new HashSet<Vector2Int>();

    static readonly System.Diagnostics.Stopwatch swShape = new System.Diagnostics.Stopwatch();
    static double tCreate, tBake, tDecor, tAccess, tRoad; static int shapes;

    /// <summary>
    /// Real streets were built one house at a time: before the Georgians, a house sits a few degrees off square and a
    /// little forward or back on its plot, and every building before 1901 differs a little in height. Only the
    /// building's own parts move; its plot, fences and garden stay on the grid.
    /// </summary>
    void Irregular(Plot p, bool aligned)
    {
        if (p.building == null || p.style <= 0 || p.zone == Tool.Farm) return;
        int era = p.style - 1;
        if (era >= Eras.Twentieth) return;
        uint h = (uint)(p.seed * 2654435761u) ^ 0x9e3779b9u;
        float U() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h & 0xffffff) / 16777215f; }
        float sy = Mathf.Lerp(0.94f, 1.08f, U());
        float yaw = era < Eras.Georgian && !aligned ? Mathf.Lerp(-4f, 4f, U()) : 0f;
        float dz = era < Eras.Georgian && !aligned ? Mathf.Lerp(-0.35f, 0.3f, U()) : 0f;
        float dx = era < Eras.Georgian && !aligned ? Mathf.Lerp(-0.25f, 0.25f, U()) : 0f;
        foreach (Transform ch in p.building.transform)
        {
            var s = ch.localScale; ch.localScale = new Vector3(s.x, s.y * sy, s.z);
            ch.localRotation = Quaternion.Euler(0f, yaw, 0f) * ch.localRotation;
            ch.localPosition += new Vector3(dx, 0f, dz);
        }
    }

    /// <summary>A plot's ground: the zone colour with a gap while it waits, and once built on, garden, yard or soil
    /// laid edge to edge with its neighbours so a street is not a chequerboard.</summary>
    void SkinPad(GameObject pad, Tool z, bool built)
    {
        if (pad == null) return;
        pad.GetComponent<Renderer>().sharedMaterial = built ? LotMat(z) : PadMat(z);
        float w = built ? Cell : Cell - 0.4f;
        pad.transform.localScale = new Vector3(w, pad.transform.localScale.y, w);
    }

    /// <summary>Zoning around c changed: built plots nearby that stand on a street's building line get re-laid.</summary>
    void FrontageChanged(Vector2Int c)
    {
        for (int dx = -2; dx <= 2; dx++)
            for (int dz = -2; dz <= 2; dz++)
            {
                var n = new Vector2Int(c.x + dx, c.y + dz);
                if (n != c && plots.TryGetValue(n, out var q) && q.level > 0 && q.building != null) relay.Add(n);
            }
    }
    readonly HashSet<Vector2Int> relay = new HashSet<Vector2Int>();

    void Relay()
    {
        if (relay.Count == 0) return;
        var todo = new List<Vector2Int>(relay); relay.Clear();
        foreach (var n in todo)
            if (plots.TryGetValue(n, out var q) && q.level > 0 && q.building != null && Frontage.For(n, m => plots.TryGetValue(m, out var r) && r.zone != Tool.Farm, out var pose)
                && !Frontage.Same(q.building, pose))
                ShapeBuilding(n, q);
    }

    void ShapeBuilding(Vector2Int c, Plot p)
    {
        if (deferShapes) { deferred.Add(c); return; }
        bool timing = DevSettings.Has("perf.txt");
        swShape.Restart();
        if (p.building != null) { BuildingFactory.FreeMeshes(p.building); Destroy(p.building); }
        if (p.record != null)
        {
            p.style = p.record.era + 1;
            p.record.type = BuildingRecord.TypeOf(p.record, p.zone, p.level);
        }
        Vector3 centre = CellCenter(c);
        // face the nearest road, like real streets
        Vector3 road = GameState.NearestRoadPoint(centre);
        Vector3 dir = road - centre; dir.y = 0f;
        float yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : 0f;
        float off = Mathf.Repeat(yaw + 2.5f, 90f);
        BuildingFactory.CurrentAligned = off < 5f;                              // square to the grid: terrace houses can fill the frontage
        // on a street at an angle or a bend: stand on the street's building line, joined to the neighbours (Frontage)
        var line = default(Frontage.Pose);
        bool onLine = p.zone != Tool.Farm && Frontage.For(c, n => plots.TryGetValue(n, out var q) && q.zone != Tool.Farm, out line);
        if (onLine) BuildingFactory.CurrentAligned = true;
        bool wasAligned = BuildingFactory.CurrentAligned;
        BuildingFactory.CurrentCore = p.record != null && p.record.core > 0 ? p.record.core - 1 : -1;
        BuildingFactory.CurrentCondition = p.record != null ? p.record.condition : 100;
        BuildingFactory.CurrentYear = p.record != null ? p.record.built : 0;
        BuildingFactory.CurrentDistrict = Town.District(centre);
        BuildingFactory.CurrentEra = p.style <= 0 ? Eras.Modern : p.style - 1;
        tRoad += swShape.Elapsed.TotalMilliseconds; swShape.Restart();
        p.building = BuildingFactory.Create(p.zone, p.level, p.seed);
        tCreate += swShape.Elapsed.TotalMilliseconds; swShape.Restart();
        if (onLine) yaw = line.yaw;
        else if (BuildingFactory.CurrentAligned) yaw = Mathf.Round(yaw / 90f) * 90f;
        Vector3 at = onLine ? line.pos : centre;
        BuildingFactory.CurrentCore = -1; BuildingFactory.CurrentCondition = 100; BuildingFactory.CurrentAligned = false; BuildingFactory.CurrentYear = 0;
        // 20th-century and modern buildings vary by their year: the record takes the name of the design actually built
        if (p.record != null && p.record.era >= Eras.Twentieth && Eras.On && p.record.core == 0 && p.building != null && p.zone == Tool.Residential)
            p.record.type = p.building.name;
        BuildingFactory.Bake(p.building);
        tBake += swShape.Elapsed.TotalMilliseconds; swShape.Restart();
        if (onLine) Frontage.Fit(p.building, line.width);
        Irregular(p, wasAligned);
        p.building.transform.SetParent(transform, false);
        p.building.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw + p.rot, 0f));
        if (p.ox != 0f || p.oz != 0f) p.building.transform.position += Quaternion.Euler(0f, yaw, 0f) * new Vector3(p.ox, 0f, p.oz);
        if (p.zone == Tool.Industrial && p.level >= 2 && (p.seed / 5) % 3 == 0)
        {
            var rs = p.building.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds bb = rs[0].bounds;
                foreach (var rr in rs) bb.Encapsulate(rr.bounds);
                Fx.AddSmoke(p.building.transform, p.building.transform.InverseTransformPoint(new Vector3(bb.center.x, bb.max.y + 0.3f, bb.center.z)));
            }
        }
        LotDecor.Apply(p.building, p.zone, p.level, p.seed);
        tDecor += swShape.Elapsed.TotalMilliseconds; swShape.Restart();
        if (p.zone != Tool.Farm)
        {
            var kind = p.zone == Tool.Industrial ? Access.Kind.Industry : p.zone == Tool.Commercial ? Access.Kind.Shop : Access.Kind.Home;
            p.access = Access.Build(p.building, at, p.zone == Tool.Industrial ? 3.7f : 3.3f, kind);
            p.hasAccess = true;
        }
        tAccess += swShape.Elapsed.TotalMilliseconds;
        if (timing && ++shapes % 200 == 0)
            Debug.Log("[shape] " + shapes + " buildings: road " + (tRoad / shapes).ToString("F1") + " ms, create " + (tCreate / shapes).ToString("F1") + " ms, bake " + (tBake / shapes).ToString("F1") + " ms, decor " + (tDecor / shapes).ToString("F1") + " ms, access " + (tAccess / shapes).ToString("F1") + " ms each");
        if (!loading && (!GameState.demo || Rise.TestSeconds > 0f))
        {
            // construction: the building grows out of the ground; tall ones take longer
            var rs = p.building.GetComponentsInChildren<Renderer>();
            float height = 6f;
            if (rs.Length > 0) { Bounds bb2 = rs[0].bounds; foreach (var rr2 in rs) bb2.Encapsulate(rr2.bounds); height = bb2.size.y; }
            p.building.AddComponent<Rise>().duration = Mathf.Clamp(1.2f + height * 0.12f, 1.6f, 5.5f);
        }
    }
}
