using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Power plants, water towers and city services (police, fire, health, school).
/// Each one covers a circle around it. Zones need power + water to start growing and
/// services to grow bigger. Every building costs money to build and to run each day.
/// </summary>
public class ServiceSystem : MonoBehaviour
{
    public static ServiceSystem Instance;
    /// <summary>Why the selected service can't go where the mouse is ("" when it can), for the tool panel.</summary>
    public static string PlaceStatus = "";

    public struct Info { public string name; public float cost, upkeep, radius; public Color color; }

    /// <summary>The building's name in the current era (a parish lock-up before the police station, and so on).</summary>
    public static Info Get(Tool t)
    {
        var info = GetBase(t);
        if (!Eras.On) return info;
        int e = Eras.Current;
        string n = null;
        switch (t)
        {
            case Tool.School: n = e == 2 ? "Grammar school" : e == 3 ? "Charity school" : e == 4 ? "Board school" : null; break;
            case Tool.HighSchool: n = e == 4 ? "Higher grade school" : null; break;
            case Tool.Police: n = e <= 3 ? "Lock-up" : null; break;
            case Tool.Fire: n = e == 3 ? "Fire-engine house" : null; break;
            case Tool.Water: n = e == 3 ? "Waterworks" : null; break;
            case Tool.Library: n = e == 3 ? "Subscription library" : e == 4 ? "Free library" : null; break;
            case Tool.Power: n = e == 4 ? "Generating station" : null; break;
            case Tool.Sewage: n = e == 4 ? "Pumping station" : null; break;
            case Tool.Health: n = e == 4 ? "Cottage hospital" : null; break;
            case Tool.Pump: n = e <= 4 ? "Pump house" : null; break;
            case Tool.Wharf: n = e <= 2 ? "Quay" : e == 3 ? "Wharf" : e <= 5 ? "Docks" : "Waterfront"; break;
            case Tool.Embankment: n = e >= Eras.Twentieth ? "Flood defences" : null; break;
        }
        if (n != null) info.name = n;
        if (t == Tool.Castle) info.cost *= Decisions.CastleCost;
        if (t == Tool.Cathedral && e < Eras.Victorian) info.cost *= Decisions.ChurchCost;
        return info;
    }

    static Info GetBase(Tool t)
    {
        switch (t)
        {
            case Tool.Power:  return new Info { name = "Power plant", cost = 9000, upkeep = 60, radius = 0f, color = new Color(1f, 0.85f, 0.2f) };
            case Tool.Water:  return new Info { name = "Water tower", cost = 4500, upkeep = 30, radius = 0f, color = new Color(0.3f, 0.65f, 1f) };
            case Tool.Police: return new Info { name = "Police station", cost = 3500, upkeep = 25, radius = 180f, color = new Color(0.3f, 0.4f, 1f) };
            case Tool.Fire:   return new Info { name = "Fire station", cost = 3500, upkeep = 25, radius = 180f, color = new Color(1f, 0.3f, 0.25f) };
            case Tool.Health: return new Info { name = "Clinic", cost = 5000, upkeep = 35, radius = 220f, color = new Color(0.95f, 0.95f, 0.95f) };
            case Tool.Pump:   return new Info { name = "Flood pump", cost = 3000, upkeep = 15, radius = 170f, color = new Color(0.3f, 0.85f, 0.85f) };
            case Tool.Park:   return new Info { name = "Park", cost = 1500, upkeep = 8, radius = 150f, color = new Color(0.4f, 0.85f, 0.45f) };
            case Tool.TownHall:   return new Info { name = Eras.On && Eras.Current <= 2 ? "Guildhall" : "Town hall", cost = 15000, upkeep = 40, radius = 320f, color = new Color(0.85f, 0.72f, 0.45f) };
            case Tool.Library:    return new Info { name = "Library", cost = 4000, upkeep = 22, radius = 200f, color = new Color(0.62f, 0.45f, 0.85f) };
            case Tool.HighSchool: return new Info { name = "High school", cost = 7000, upkeep = 45, radius = 280f, color = new Color(0.95f, 0.58f, 0.22f) };
            case Tool.Sports:     return new Info { name = "Sports ground", cost = 6000, upkeep = 35, radius = 280f, color = new Color(0.3f, 0.8f, 0.55f) };
            case Tool.BusStop:    return new Info { name = "Bus stop", cost = 400, upkeep = 5, radius = 90f, color = new Color(1f, 0.82f, 0.2f) };
            // utilities through the roads: the radius is only for the old coverage rings and is not used for supply
            case Tool.WindPower:  return new Info { name = "Wind turbine", cost = 4500, upkeep = 15, radius = 0f, color = new Color(0.85f, 0.92f, 1f) };
            case Tool.SolarPower: return new Info { name = "Solar farm", cost = 3500, upkeep = 8, radius = 0f, color = new Color(0.35f, 0.55f, 0.95f) };
            case Tool.WaterPump:  return new Info { name = "Pumping station", cost = 6000, upkeep = 35, radius = 0f, color = new Color(0.25f, 0.6f, 0.95f) };
            case Tool.Sewage:     return new Info { name = "Sewage works", cost = 7000, upkeep = 40, radius = 0f, color = new Color(0.55f, 0.45f, 0.3f) };
            // landmarks: one each, unlocked by milestones, liked by everyone around them
            case Tool.Woodcutter:  return new Info { name = "Woodcutter", cost = 800, upkeep = 6, radius = 70f, color = new Color(0.45f, 0.32f, 0.2f) };
            case Tool.ReedBed:     return new Info { name = "Reed bed", cost = 500, upkeep = 4, radius = 0f, color = new Color(0.8f, 0.72f, 0.4f) };
            case Tool.ClayPit:     return new Info { name = "Clay pit", cost = 600, upkeep = 5, radius = 0f, color = new Color(0.7f, 0.45f, 0.3f) };
            case Tool.Quarry:      return new Info { name = "Quarry", cost = 1500, upkeep = 10, radius = 0f, color = new Color(0.75f, 0.73f, 0.68f) };
            case Tool.Kiln:        return new Info { name = "Lime & tile kiln", cost = 1800, upkeep = 12, radius = 0f, color = new Color(0.85f, 0.55f, 0.35f) };
            case Tool.Brickworks:  return new Info { name = "Brickworks", cost = 3500, upkeep = 20, radius = 0f, color = new Color(0.7f, 0.3f, 0.2f) };
            case Tool.Glassworks:  return new Info { name = "Glassworks", cost = 4000, upkeep = 22, radius = 0f, color = new Color(0.6f, 0.8f, 0.9f) };
            case Tool.Foundry:     return new Info { name = "Iron foundry", cost = 7000, upkeep = 40, radius = 0f, color = new Color(0.35f, 0.35f, 0.38f) };
            case Tool.CementWorks: return new Info { name = "Cement works", cost = 8000, upkeep = 45, radius = 0f, color = new Color(0.8f, 0.8f, 0.78f) };
            case Tool.Manor:      return new Info { name = "Manor house", cost = 8000, upkeep = 20, radius = 300f, color = new Color(0.8f, 0.7f, 0.55f) };
            case Tool.Castle:     return new Info { name = "Castle", cost = 20000, upkeep = 30, radius = 380f, color = new Color(0.75f, 0.72f, 0.65f) };
            case Tool.Station:    return new Info { name = "Railway station", cost = 25000, upkeep = 40, radius = 360f, color = new Color(0.6f, 0.3f, 0.2f) };
            case Tool.MarketHall: return new Info { name = Eras.On && Eras.Current == 3 ? "Market house" : "Market hall", cost = 12000, upkeep = 30, radius = 260f, color = new Color(0.85f, 0.6f, 0.35f) };
            case Tool.Cathedral:  return new Info { name = Eras.On && Eras.Current < Eras.Victorian ? "Parish church" : "Cathedral", cost = 30000, upkeep = 50, radius = 420f, color = new Color(0.8f, 0.78f, 0.7f) };
            case Tool.ClockTower: return new Info { name = "Clock tower", cost = 18000, upkeep = 25, radius = 360f, color = new Color(0.65f, 0.7f, 0.6f) };
            case Tool.Museum:     return new Info { name = "Museum", cost = 14000, upkeep = 30, radius = 220f, color = new Color(0.85f, 0.8f, 0.68f) };
            case Tool.Wharf:      return new Info { name = "Wharf", cost = 9000, upkeep = 25, radius = 0f, color = new Color(0.45f, 0.4f, 0.35f) };
            case Tool.Embankment: return new Info { name = "Embankment", cost = 15000, upkeep = 20, radius = 0f, color = new Color(0.6f, 0.6f, 0.62f) };
            case Tool.Mill:       return new Info { name = "Watermill", cost = 5000, upkeep = 20, radius = 120f, color = new Color(0.62f, 0.48f, 0.32f) };
            case Tool.Market:     return new Info { name = "Riverside market", cost = 4000, upkeep = 15, radius = 150f, color = new Color(0.92f, 0.55f, 0.25f) };
            case Tool.Recycling:  return new Info { name = "Recycling centre", cost = 5000, upkeep = 35, radius = 0f, color = new Color(0.3f, 0.75f, 0.35f) };
            default:          return new Info { name = "School", cost = 4000, upkeep = 30, radius = 200f, color = new Color(1f, 0.8f, 0.3f) };
        }
    }

    static bool AnyOfKind(Tool t)
    {
        foreach (var s in GameState.services) if (s.kind == t) return true;
        return false;
    }

    public static int RequiredPop(Tool t)
    {
        if (Eras.On) return 0;          // in the 1,000 Years game the eras decide what is available
        switch (t)
        {
            case Tool.Police: case Tool.Fire: return 200;
            case Tool.Health: return 800;
            case Tool.School: return 1500;
            case Tool.TownHall: return 300;
            case Tool.Library: return 1000;
            case Tool.Sports: return 1200;
            case Tool.HighSchool: return 2500;
            case Tool.Sewage: return 100;
            case Tool.Mill: return 200;
            case Tool.MarketHall: return 500;
            case Tool.Cathedral: return 2000;
            case Tool.ClockTower: return 6000;
            case Tool.Market: return 400;
            case Tool.Recycling: return 300;
            default: return 0;
        }
    }

    public void Restore(SaveSystem.ServiceSave[] list)
    {
        foreach (var s in GameState.services) if (s.go != null) Destroy(s.go);
        GameState.services.Clear();
        if (list == null) return;
        foreach (var s in list)
        {
            var t = (Tool)s.kind;
            if (s.record != null) s.record.Migrate();
            var rec = s.record != null && s.record.Valid ? s.record : NewRecord(t, 0);   // older saves: year unknown
            BuildingFactory.ServiceEra = rec.era;                                          // rebuilt in the style it was built in
            BuildingFactory.CurrentYear = rec.built;
            var go = BuildingFactory.CreateService(t);
            BuildingFactory.ServiceEra = -1; BuildingFactory.CurrentYear = 0;
            BuildingFactory.Bake(go);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(s.pos, FacingRoad(s.pos));
            AddAccess(go, t, s.pos);
            RiverWorks.Attach(go, t, s.pos, rec.era);
            GameState.services.Add(new GameState.Service { kind = t, pos = s.pos, go = go, record = rec });
        }
    }

    const float MinRoad = 11f, MaxRoad = 55f, Spacing = 22f;

    LineRenderer ring;
    GameObject ghost;
    Tool ghostTool = Tool.None;
    Material ringMat;

    void Awake() { Instance = this; }

    void Start()
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        ringMat = sh != null ? new Material(sh) : Mats.Make(Color.white);
        var go = new GameObject("CoverageRing");
        go.transform.SetParent(transform, false);
        ring = go.AddComponent<LineRenderer>();
        ring.loop = true; ring.useWorldSpace = true; ring.positionCount = 96;
        ring.widthMultiplier = 2.2f; ring.sharedMaterial = ringMat;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.SetActive(false);
        if (GameState.demo) StartCoroutine(DemoPlace());
        if (DevSettings.TestHas("river")) StartCoroutine(DevRiver());
    }

    /// <summary>Development: test.txt "river" puts a watermill, a wharf and an embankment on the bank near the roads.</summary>
    System.Collections.IEnumerator DevRiver()
    {
        yield return new WaitForSecondsRealtime(DevSettings.Has("load.txt") ? 12f : 6f);
        foreach (var t in new[] { Tool.Mill, Tool.Wharf, Tool.Embankment })
        {
            bool done = false;
            for (float z = -40f; z < 300f && !done; z += 6f)
                foreach (int sign in new[] { 1, -1 })
                {
                    float x = Terra.RiverX(z) + sign * (RiverWorks.EdgeDist(z, sign) + (t == Tool.Mill ? 12f : 10f));
                    var p = new Vector3(x, Terra.Height(x, z), z);
                    if (!CanPlace(p, out string _, t)) continue;
                    Place(t, p, true);
                    Debug.Log("[river] " + t + " at " + p);
                    done = true; break;
                }
        }
    }

    System.Collections.IEnumerator DemoPlace()
    {
        yield return null; yield return null;
        Tool[] kinds = { Tool.Power, Tool.Water, Tool.Police, Tool.Fire, Tool.Health, Tool.School };
        Vector3[] at =
        {
            new Vector3(100, 0, 78), new Vector3(105, 0, -48), new Vector3(28, 0, 52),
            new Vector3(184, 0, 52), new Vector3(105, 0, -85), new Vector3(28, 0, -45)
        };
        for (int i = 0; i < kinds.Length; i++)
        {
            if (!Eras.Unlocked(kinds[i])) continue;
            Vector3 p = at[i];
            p.y = Terra.Height(p.x, p.z);
            Place(kinds[i], p, true);
        }
        // the newer civic buildings: find a free spot near the middle of town
        foreach (var k in new[] { Tool.TownHall, Tool.Sports, Tool.HighSchool, Tool.Library, Tool.WaterPump, Tool.Sewage, Tool.Recycling, Tool.Power, Tool.Mill, Tool.Market, Tool.MarketHall, Tool.Cathedral, Tool.ClockTower })
        {
            if (!Eras.Unlocked(k)) continue;
            Vector3 best = Vector3.zero; float bd = float.MaxValue;
            bool river = k == Tool.WaterPump || k == Tool.Mill || k == Tool.Market;
            for (float x = river ? -240f : -40f; x <= (river ? -60f : 220f); x += 6f)
                for (float z = -120f; z <= 120f; z += 6f)
                {
                    var q = new Vector3(x, Terra.Height(x, z), z);
                    if (!CanPlace(q, out string _, k)) continue;
                    float d = (q - new Vector3(90f, q.y, 10f)).sqrMagnitude;
                    if (d < bd) { bd = d; best = q; }
                }
            if (bd < float.MaxValue) Place(k, best, true);
        }
        var pts = GameState.roadPts;
        for (int i = 20; i < pts.Count && Eras.Unlocked(Tool.BusStop); i += 45)
        {
            Vector3 a = pts[i], b = pts[Mathf.Min(i + 1, pts.Count - 1)];
            Vector3 dir = b - a; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) continue;
            Vector3 side = new Vector3(dir.z, 0f, -dir.x).normalized;
            Place(Tool.BusStop, SnapToKerb(a + side * 8.2f), true);
        }
    }

    void Update()
    {
        var mouse = Mouse.current; var cam = Camera.main;
        Tool t = GameState.tool;
        bool svc = GameState.IsService(t);
        if (mouse == null || cam == null) return;

        // remove a service with the bulldozer
        if (t == Tool.Bulldoze && mouse.leftButton.wasPressedThisFrame && !GameState.PointerOverUI(mouse.position.ReadValue()))
        {
            if (Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit h, 2000f)) RemoveNear(h.point);
        }

        if (!svc)
        {
            if (ghost != null) ghost.SetActive(false);
            if (ring != null) ring.gameObject.SetActive(false);
            return;
        }

        if (ghost == null || ghostTool != t)
        {
            if (ghost != null) Destroy(ghost);
            ghost = BuildingFactory.CreateService(t);
            ghost.transform.SetParent(transform, false);
            ghostTool = t;
        }

        bool over = GameState.PointerOverUI(mouse.position.ReadValue());
        if (over || !Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit hit, 2000f))
        {
            ghost.SetActive(false); ring.gameObject.SetActive(false);
            return;
        }

        Vector3 p = new Vector3(hit.point.x, Terra.Height(hit.point.x, hit.point.z), hit.point.z);
        if (t == Tool.BusStop) p = SnapToKerb(p);
        bool ok = CanPlace(p, out string why, t);
        if (ok && t == Tool.TownHall && AnyOfKind(Tool.TownHall)) { ok = false; why = "The town already has a town hall"; }
        if (ok && IsLandmark(t) && AnyOfKind(t)) { ok = false; why = "There is only one " + Get(t).name.ToLowerInvariant() + " in a town"; }
        if (ok && !GameState.demo && GameState.population < RequiredPop(t)) { ok = false; why = "Unlocks at " + RequiredPop(t) + " residents"; }
        ghost.SetActive(true);
        ghost.transform.SetPositionAndRotation(p, FacingRoad(p));
        PlaceStatus = ok ? "" : why;
        if (Get(t).radius > 0f) DrawRing(p, Get(t).radius, ok ? Get(t).color : new Color(1f, 0.2f, 0.2f));
        else ring.gameObject.SetActive(false);

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (!ok) GameState.Toast(why);
            else Place(t, p, false);
        }
    }

    void DrawRing(Vector3 c, float r, Color col)
    {
        ring.gameObject.SetActive(true);
        if (ringMat.HasProperty("_BaseColor")) ringMat.SetColor("_BaseColor", col);
        for (int i = 0; i < ring.positionCount; i++)
        {
            float a = i * Mathf.PI * 2f / ring.positionCount;
            float x = c.x + Mathf.Cos(a) * r, z = c.z + Mathf.Sin(a) * r;
            ring.SetPosition(i, new Vector3(x, Terra.Height(x, z) + 0.8f, z));
        }
    }

    static Quaternion FacingRoad(Vector3 p)
    {
        Vector3 d = GameState.NearestRoadPoint(p) - p; d.y = 0f;
        float yaw = d.sqrMagnitude > 0.01f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : 0f;
        return Quaternion.Euler(0f, Mathf.Round(yaw / 90f) * 90f, 0f);
    }

    /// <summary>Bus stops sit on the pavement, just off the road.</summary>
    static Vector3 SnapToKerb(Vector3 p)
    {
        Vector3 rp = GameState.NearestRoadPoint(p);
        Vector3 d = p - rp; d.y = 0f;
        if (d.sqrMagnitude < 0.01f) d = Vector3.right;
        Vector3 q = rp + d.normalized * 8.2f;
        q.y = Terra.Height(q.x, q.z);
        return q;
    }

    /// <summary>How far from a road's centre-line a building of this kind has to stand.</summary>
    static float RoadGap(Tool kind)
    {
        return kind == Tool.BusStop ? 6f : kind == Tool.Castle || kind == Tool.Station ? 20f : kind == Tool.Sports || kind == Tool.Cathedral ? 16f : kind == Tool.MarketHall ? 13f : kind == Tool.TownHall || kind == Tool.HighSchool || kind == Tool.Manor ? 14f : MinRoad;
    }

    /// <summary>
    /// Would a new road along these samples run into a public building? It may pass closer than the building could
    /// have been put up beside a road (that is only untidy), but not within four metres of that: then its carriageway
    /// would be on the building. Bus stops stand on the pavement and never block a road.
    /// </summary>
    public static bool InWay(List<Vector3> pts)
    {
        foreach (var s in GameState.services)
        {
            if (s.kind == Tool.BusStop) continue;
            float r = RoadGap(s.kind) - 4f, rr = r * r;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - s.pos.x, dz = pts[i].z - s.pos.z;
                if (dx * dx + dz * dz < rr) return true;
            }
        }
        return false;
    }

    static bool CanPlace(Vector3 p, out string why, Tool kind = Tool.None)
    {
        why = "";
        if (Mathf.Abs(p.x) > Terra.BuildLimit || Mathf.Abs(p.z) > Terra.BuildLimit) { why = "Too close to the map edge"; return false; }
        if (p.y < Terra.WaterLevel + 0.8f) { why = "Can't build in water"; return false; }
        if (!Land.IsOwned(p)) { why = "You don't own this land (Land: buy it)"; return false; }
        string site = Materials.IsYard(kind) ? Materials.SiteProblem(kind, p) : null;
        if (site != null) { why = site; return false; }
        float d = GameState.DistToRoad(p);
        bool stop = kind == Tool.BusStop;
        float min = RoadGap(kind);
        if (d < min) { why = "Too close to the road"; return false; }
        if (d > (stop ? 12f : MaxRoad)) { why = "Needs to be near a road"; return false; }
        if (kind == Tool.WaterPump && Terra.RiverDist(p.x, p.z) > 80f) { why = "A pumping station must be near the river"; return false; }
        if ((kind == Tool.Mill || kind == Tool.Market) && Terra.RiverDist(p.x, p.z) > 70f) { why = "Must be by the river"; return false; }
        if ((kind == Tool.Wharf || kind == Tool.Embankment) && Terra.RiverDist(p.x, p.z) > RiverWorks.EdgeDist(p.z, p.x >= Terra.RiverX(p.z) ? 1 : -1) + 26f) { why = "Must be on the river bank"; return false; }
        foreach (var s in GameState.services)
        {
            // bus stops are small: they only need room from other bus stops
            float gap = stop || s.kind == Tool.BusStop ? (stop && s.kind == Tool.BusStop ? 40f : 9f) : Spacing;
            if ((s.pos - p).sqrMagnitude < gap * gap) { why = stop && s.kind == Tool.BusStop ? "Too close to another bus stop" : "Too close to another building"; return false; }
        }
        return true;
    }

    public void Place(Tool t, Vector3 p, bool free)
    {
        var info = Get(t);
        float cost = info.cost;
        if (free && !CanPlace(p, out string _, t)) return;
        if (!free && t == Tool.TownHall && AnyOfKind(Tool.TownHall)) { GameState.Toast("The town already has a town hall"); return; }
        if (!free && IsLandmark(t) && AnyOfKind(t)) { GameState.Toast("There is only one " + Get(t).name.ToLowerInvariant() + " in a town"); return; }
        if (!free)
        {
            if (!GameState.demo && GameState.population < RequiredPop(t)) { GameState.Toast("Unlocks at " + RequiredPop(t) + " residents"); return; }
            if (GameState.starterHelp && (t == Tool.Power || t == Tool.Water) && !AnyOfKind(t)) cost = 0f;   // first one is free
            float materials = Materials.On ? Materials.ShortfallCost(Materials.ServiceRecipe(t)) : 0f;
            if (GameState.money < cost + materials) { GameState.Toast("Not enough money" + (materials > 0f ? " (materials to buy in: " + Money.Format(materials) + ")" : "")); return; }
            GameState.money -= cost;
            Materials.Use(Materials.ServiceRecipe(t));
        }
        bool firstOfKind = !AnyOfKind(t);
        BuildingFactory.CurrentYear = Eras.On ? BuildingRecord.Now : 0;
        var go = BuildingFactory.CreateService(t);
        BuildingFactory.CurrentYear = 0;
        BuildingFactory.Bake(go);
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(p, FacingRoad(p));
        AddAccess(go, t, p);
        RiverWorks.Attach(go, t, p, Eras.On ? Eras.Current : Eras.Modern);
        if (!free) go.AddComponent<Rise>().duration = 2.5f;
        GameState.services.Add(new GameState.Service { kind = t, pos = p, go = go, record = NewRecord(t, BuildingRecord.Now) });
        float clear = t == Tool.BusStop ? 3f : t == Tool.Cathedral || t == Tool.Castle || t == Tool.Station ? 20f : t == Tool.Sports || t == Tool.TownHall || t == Tool.Manor || t == Tool.Museum || t == Tool.HighSchool || t == Tool.MarketHall || t == Tool.Sewage || t == Tool.Recycling || t == Tool.SolarPower ? 16f : 12f;
        if (TreeSystem.Instance != null) TreeSystem.Instance.Clear(p, clear + 2f);
        if (ZoneSystem.Instance != null) ZoneSystem.Instance.ClearNear(p, clear);
        if (!free)
        {
            GameState.Toast(info.name + " built" + (cost == 0f ? " (free starter help)" : ""));
            int story = firstOfKind ? Chronicle.Add(Chronicle.Kind.Civic, CivicStory(t)) : 0;
            var entry = GameState.services[GameState.services.Count - 1];
            float refund = cost;
            GameState.PushUndo(() =>
            {
                if (entry.go != null) Destroy(entry.go);
                GameState.services.Remove(entry);
                GameState.money += refund;
                Chronicle.Remove(story);
                GameState.Toast(info.name + " removed (undo)");
            });
        }
    }

    /// <summary>The record of a new public building (year 0 = unknown, for buildings from older saves).</summary>
    public static BuildingRecord NewRecord(Tool t, int year)
    {
        string name = Get(t).name;
        var r = new BuildingRecord
        {
            built = year, era = Eras.On ? Eras.Current : Eras.Modern, type = name, materials = BuildingRecord.Words(Materials.ServiceRecipe(t)),
            original = name, purpose = name, condition = 100
        };
        if (year > 0) r.Add("built", "built as the town's " + name.ToLowerInvariant(), year);
        return r;
    }

    /// <summary>The public building at a point (within its footprint), or null.</summary>
    public static GameState.Service At(Vector3 p, float r = 12f)
    {
        GameState.Service best = null; float bd = r * r;
        foreach (var s in GameState.services)
        {
            float dx = s.pos.x - p.x, dz = s.pos.z - p.z, d = dx * dx + dz * dz;
            if (d < bd) { bd = d; best = s; }
        }
        return best;
    }

    public static bool IsLandmark(Tool t) { return t == Tool.Museum || t == Tool.Manor || t == Tool.MarketHall || t == Tool.Cathedral || t == Tool.ClockTower || t == Tool.Castle || t == Tool.Station; }

    /// <summary>Driveway or service yard from the building to the road (not for stops, parks and flood pumps).</summary>
    static void AddAccess(GameObject go, Tool t, Vector3 p)
    {
        if (t == Tool.BusStop || t == Tool.Park || t == Tool.Pump || t == Tool.SolarPower || t == Tool.WindPower) return;
        float depth = t == Tool.TownHall ? 8.6f : t == Tool.Sports ? 7.6f : t == Tool.Library ? 7.1f : t == Tool.HighSchool ? 6.7f
                    : t == Tool.Power ? 9.5f : t == Tool.Sewage || t == Tool.Recycling ? 7.1f : 6.5f;
        bool works = t == Tool.Power || t == Tool.Water || t == Tool.WaterPump || t == Tool.Sewage || t == Tool.Recycling || Materials.IsYard(t);
        BuildingFactory.CurrentEra = Eras.On ? Eras.Current : Eras.Modern;
        Access.Build(go, p, depth, works ? Access.Kind.Industry : Access.Kind.Civic);
    }

    /// <summary>A line for the town chronicle when the town gets its first building of a kind.</summary>
    static string CivicStory(Tool t)
    {
        string town = Town.Name;
        switch (t)
        {
            case Tool.Power: return Eras.On && Eras.Current == 4 ? "The lights came on: the generating station's engines started, and its chimney rose over " + town + "." : "The lights came on: " + town + "'s first power plant started up.";
            case Tool.Water: return Eras.On && Eras.Current == 3 ? "A waterworks opened: a steam engine now pumps river water to a cistern above the town." : "Clean water flowed from the new water tower.";
            case Tool.Police: return Eras.On && Eras.Current <= 3 ? "The parish built a stone lock-up, where drunkards and thieves spend the night." : town + " opened its first police station, its blue lamp lit over the door.";
            case Tool.Fire: return Eras.On && Eras.Current == 3 ? "The parish bought a fire engine and built a house to keep it in." : "The first fire station opened, its engines polished and ready.";
            case Tool.Health: return Eras.On && Eras.Current == 4 ? "A cottage hospital opened, paid for by subscription." : "The first clinic opened its doors to patients.";
            case Tool.School: return Eras.On && Eras.Current == 2 ? town + " founded a grammar school, where boys learn Latin in a single schoolroom." : Eras.On && Eras.Current == 3 ? "A charity school opened for the poor children of " + town + "." : Eras.On && Eras.Current == 4 ? "The school board opened " + town + "'s first board school, with separate doors for boys and girls." : "The school bell rang for the first time in " + town + ".";
            case Tool.Park: return "The first park opened, with benches, flower beds and young trees.";
            case Tool.Pump: return "The first flood pump was built beside the river.";
            case Tool.TownHall:
                if (Eras.On && Eras.Current == 2) return "The guild of " + town + " finished its timber-framed guildhall, where the town's business is now done.";
                if (Eras.On && Eras.Current == 3) return town + " built a new town hall, with a pediment, a clock and a cupola over the market place.";
                return town + " built its town hall, with a clock tower that can be seen across the valley.";
            case Tool.Library: return Eras.On && Eras.Current == 3 ? "Gentlemen of " + town + " founded a subscription library." : Eras.On && Eras.Current == 4 ? town + " opened a free library, open to all." : "The public library opened under its copper dome.";
            case Tool.HighSchool: return "The high school opened, so teenagers no longer leave town to study.";
            case Tool.Sports: return town.ToUpperInvariant() + " FC got a home ground, with a stand and floodlights.";
            case Tool.BusStop: return "The first bus stop went up on a street corner.";
            case Tool.WindPower: return "The first wind turbine began to turn on the edge of " + town + ".";
            case Tool.SolarPower: return town + " built its first solar farm.";
            case Tool.WaterPump: return "A pumping station began drawing water from the river.";
            case Tool.Sewage: return Eras.On && Eras.Current == 4 ? "The pumping station's engines started: " + town + "'s sewers now carry the waste away, and cholera retreats." : "The sewage works opened, and the town's drains finally go somewhere.";
            case Tool.Recycling: return "The recycling centre opened, and the bin lorries began their rounds.";
            case Tool.Castle: return "A castle rose on its mound above " + town + ", and the lord took up residence.";
            case Tool.Manor:
                if (Eras.On && Eras.Current == 0) return "The lord's stone manor house was built, its hall raised over a vaulted undercroft. From here the manor of " + town + " is run.";
                if (Eras.On && Eras.Current == 2) return "A new brick manor house rose outside " + town + ", with gabled wings and tall chimneys.";
                if (Eras.On && Eras.Current >= 3) return "The squire built a fine new house in the Palladian style beside " + town + ".";
                return "The manor house of " + town + " was built, with its great hall and solar.";
            case Tool.Station: return "The railway station opened, and the first train steamed into " + town + ".";
            case Tool.MarketHall:
                if (Eras.On && Eras.Current <= 2) return town + " raised a market hall: a timber-framed room on oak posts, with the market held beneath it.";
                if (Eras.On && Eras.Current == 3) return town + " built a market house, with an open arcade for the traders and an assembly room above.";
                return town + " opened its covered market hall, its iron roof ringing with traders' calls.";
            case Tool.Cathedral:
                if (Eras.On && Eras.Current == 0) return "A stone church was built in " + town + ", with round-headed windows and a carved doorway: the first stone building most villagers had seen.";
                if (Eras.On && Eras.Current <= 2) return town + "'s parish church was finished, its tower rising over the roofs.";
                if (Eras.On && Eras.Current == 3) return town + " built a new church in the classical style, with a portico and a tall steeple.";
                return "After years of work the cathedral was finished. Its spire can be seen from every corner of " + town + ".";
            case Tool.ClockTower: return "The great clock tower struck the hour for the first time over " + town + ".";
            case Tool.Mill: return "The watermill's wheel began to turn, grinding flour for " + town + ".";
            case Tool.Market: return "The first riverside market set out its stalls along the water.";
            case Tool.Museum:
                if (Eras.On && Eras.Current <= Eras.Victorian) return town + " opened its museum: Roman coins from the fields, a medieval charter, the old guild's silver, and a stuffed bear that every child remembered.";
                return town + " opened a museum of the town's history, from its first Norman cottages to the present day.";
            case Tool.Wharf:
                if (Eras.On && Eras.Current <= 2) return "A timber quay was built on the river at " + town + ", with a storehouse and a treadwheel crane: boats could now load wool and grain at the town's own bank.";
                if (Eras.On && Eras.Current == 3) return town + " built a stone wharf and a brick warehouse: coal, timber and corn came and went by barge, cheaper than any road.";
                if (Eras.On && Eras.Current >= Eras.Modern) return "The old warehouses on " + town + "'s waterfront were turned into flats, with cafés along the quay.";
                return town + "'s docks opened: tall warehouses, iron cranes and a quay where barges unloaded day and night.";
            case Tool.Embankment:
                if (Eras.On && Eras.Current >= Eras.Twentieth) return town + " built concrete flood defences along the river: the low streets behind them would stay dry.";
                return "The river embankment was finished: a granite wall with iron railings and lamps, and a promenade along the water. The low town behind it would flood no more.";
            default: return null;
        }
    }

    void RemoveNear(Vector3 p)
    {
        for (int i = GameState.services.Count - 1; i >= 0; i--)
        {
            var s = GameState.services[i];
            if ((s.pos - p).sqrMagnitude < 12f * 12f)
            {
                GameState.money += Get(s.kind).cost * 0.5f;
                SiteLedger.Add(SiteLedger.CellOf(s.pos), s.record, "demolished", 98);
                Fx.AddDust(s.pos, 5f, 1.5f);
                if (s.go != null) Destroy(s.go);
                GameState.services.RemoveAt(i);
                GameState.Toast(Get(s.kind).name + " removed");
                return;
            }
        }
    }
}
