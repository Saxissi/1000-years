using System.Collections.Generic;
using UnityEngine;

public enum Tool { None, Road, Residential, Commercial, Industrial, Bulldoze, Power, Water, Police, Fire, Health, School, Park, Pump, Farm, TownHall, Library, HighSchool, Sports, BusStop, WindPower, SolarPower, WaterPump, Sewage, Recycling, Bridge, Mill, Market, MarketHall, Cathedral, ClockTower, Land, Woodcutter, ReedBed, ClayPit, Quarry, Kiln, Brickworks, Glassworks, Foundry, CementWorks, Castle, Station, Renovate, Manor, Wharf, Embankment, Museum, Trees, Hedge, Move, Place }

/// <summary>Shared game data (money, selected tool, roads, stats).</summary>
public static class GameState
{
    public static Tool tool = Tool.None;
    public static bool photoMode;        // interface hidden, camera drifting
    public static bool roadDrawing;      // a road is half-placed
    public static bool cancelRequest;
    public static bool demo = DevSettings.Has("demo.flag");    // development shortcut: a pre-built showcase town
    public static float money = 50000f;
    public static float roadMeters;
    public static List<Vector3> roadPts = new List<Vector3>();
    public static List<Vector3[]> roadPaths = new List<Vector3[]>();   // one polyline per road segment (for traffic)
    /// <summary>Goes up every time the roads change. Anything that keeps something worked out from the roads can
    /// compare this with the number it saw last (the road lookups below do).</summary>
    public static int roadVersion;
    /// <summary>Call after changing roadPts or roadPaths (only the road tool does).</summary>
    public static void RoadsChanged() { unchecked { roadVersion++; } }

    public static int population, jobs, day = 1;
    public static float netPerDay;
    public static float demandR, demandC, demandI;

    public class Service { public Tool kind; public Vector3 pos; public GameObject go; public BuildingRecord record; }
    public static List<Service> services = new List<Service>();
    public static float powerPct = 100f, waterPct = 100f, servicePct = 0f, approval = 75f;
    public static int speed = 1;
    public static float loan = 0f, taxRate = 9f, incomeDay = 0f, upkeepDay = 0f;
    public static float busCoverage;
    public static float taxR = 9f, taxC = 9f, taxI = 9f;           // separate rates once the town hall is built
    public static float incomeRes, incomeShops, incomeInd, incomeTrade, incomeTickets, costRoads, costServices, costImports, costLoan, costLand;
    public static string ToolName(Tool t) { return GameUI.LabelOf(t); }
    public static bool HasService(Tool t) { foreach (var s in services) if (s.kind == t) return true; return false; }
    public static int milestone = 0;
    public static int zoneCount = 0;
    public static float pollutedPct;
    public static float sewagePct = 100f, rubbishPct = 100f;   // share of lots with sewage and rubbish collection

    /// <summary>How busy the streets are at this hour: quiet at night, peaks at the morning and evening rush.</summary>
    public static float Bustle()
    {
        float h = DayNight.Hour;
        float morning = Mathf.Exp(-(h - 8.5f) * (h - 8.5f) / 3.0f);
        float evening = Mathf.Exp(-(h - 17.5f) * (h - 17.5f) / 3.5f);
        float daytime = Mathf.Clamp01(Mathf.Sin((h - 6f) / 13f * Mathf.PI)) * 0.55f;
        return Mathf.Clamp01(0.12f + daytime + Mathf.Max(morning, evening) * 0.5f);
    }
    // ---- assists and settings (chosen on the start menu or in Options) ----
    public static int difficulty = 1;                     // 0 easy, 1 normal, 2 hard
    public static float StartMoney { get { return difficulty == 0 ? 100000f : difficulty == 2 ? 25000f : 50000f; } }
    public static bool starterHelp = true;                // the first power plant and water tower are free
    public static bool pauseOnDisaster = true;            // pause and look at a disaster when it starts
    public static bool colorBlind;
    public static float uiScale = 1f, volume = 0.8f, musicVolume = 0.45f;
    public static string hintText = ""; public static float hintUntil;
    public static readonly List<string> eventLog = new List<string>();
    static readonly List<System.Action> undoStack = new List<System.Action>();

    public static void Log(string m)
    {
        eventLog.Add("day " + day + ": " + m);
        if (eventLog.Count > 30) eventLog.RemoveAt(0);
    }

    /// <summary>A fire, flood or power cut begins: tell the player, and (as an assist) pause and look at it.</summary>
    public static void Disaster(string msg, Vector3? at)
    {
        Log(msg);
        Toast(msg);
        if (!pauseOnDisaster) return;
        if (at.HasValue && Camera.main != null)
        {
            var rc = Camera.main.GetComponent<RtsCamera>();
            if (rc != null) rc.focus = at.Value;
        }
        speed = 0;
        Time.timeScale = 0f;
        Toast(msg + "   (paused: press Space)");
    }

    public static void PushUndo(System.Action a)
    {
        undoStack.Add(a);
        if (undoStack.Count > 40) undoStack.RemoveAt(0);
    }

    public static bool Undo()
    {
        if (undoStack.Count == 0) return false;
        var a = undoStack[undoStack.Count - 1];
        undoStack.RemoveAt(undoStack.Count - 1);
        a();
        return true;
    }

    public static bool disasters = true;     // fires, floods and power cuts (chosen on the start menu)
    public static int mode;                  // 0 sandbox, 1 twenty-minute challenge
    public static int seed;                  // map seed (0 = the classic map)
    public static bool skipMenu, pendingLoad, menuOpen, challengeDone;
    public static float challengeLeft = 1200f, finalScore;
    public static int season, floodState, burned, floodDamaged;

    /// <summary>Challenge score: big, happy, well-run cities score high; fires and floods cost points.</summary>
    public static float Score()
    {
        float s = population + approval * 12f + money / 300f - loan / 200f + milestone * 150f + services.Count * 40f
                  - burned * 400f - floodDamaged * 250f;
        return Mathf.Max(0f, s);
    }
    public static bool blackout;
    public static int weather;                 // 0 clear, 1 rain, 2 fog, 3 snow
    public static float weatherDim = 1f;

    public static bool IsService(Tool t) { return t >= Tool.Power && t < Tool.Trees && t != Tool.Farm && t != Tool.Bridge && t != Tool.Land && t != Tool.Renovate; }
    /// <summary>The free-hand tools: planting, hedging, moving and placing buildings (any era).</summary>
    public static bool IsHandTool(Tool t) { return t >= Tool.Trees && t <= Tool.Place; }
    public static bool ownStyle = true;        // buildings made in code instead of from asset packs
    public static bool gridSnap = true;      // roads snap to the 8 m zoning grid (G toggles)
    public static bool IsZoneTool(Tool t) { return t == Tool.Residential || t == Tool.Commercial || t == Tool.Industrial || t == Tool.Bulldoze || t == Tool.Farm; }

    /// <summary>Is this ground position inside the coverage circle of a service of the given kind?</summary>
    public static bool Covered(Tool kind, Vector3 p)
    {
        if (kind == Tool.Power && blackout) return false;
        float r = ServiceSystem.Get(kind).radius;
        for (int i = 0; i < services.Count; i++)
        {
            if (services[i].kind != kind) continue;
            float dx = services[i].pos.x - p.x, dz = services[i].pos.z - p.z;
            if (dx * dx + dz * dz <= r * r) return true;
        }
        return false;
    }

    public static float ServiceUpkeep()
    {
        float u = 0f;
        for (int i = 0; i < services.Count; i++)
        {
            var k = services[i].kind;
            u += ServiceSystem.Get(k).upkeep * (k == Tool.Health ? Decisions.HealthUpkeepShare : 1f) * (Utilities.Supplies(k, out _, out _) ? Future.UtilityUpkeep : 1f);
        }
        return u * Decisions.WageMult;          // labour costs: high after the Black Death
    }

    public static string toast = "";
    public static string banner = ""; public static float bannerUntil;     // milestone message
    public static float toastUntil;

    public static void Reset()
    {
        tool = Tool.None;
        roadDrawing = false;
        cancelRequest = false;
        money = StartMoney;
        undoStack.Clear();
        eventLog.Clear();
        roadMeters = 0f;
        roadPts.Clear();
        roadPaths.Clear();
        RoadsChanged();
        services.Clear();
        powerPct = waterPct = sewagePct = rubbishPct = 100f;
        servicePct = 0f; approval = 75f; speed = 1;
        loan = 0f; taxRate = 9f; taxR = taxC = taxI = 9f; incomeDay = upkeepDay = 0f; milestone = 0;
        blackout = false; weather = 0; weatherDim = 1f; zoneCount = 0;
        season = 0; floodState = 0; burned = 0; floodDamaged = 0; challengeDone = false; challengeLeft = 1200f;
        population = jobs = 0;
        day = 1;
        netPerDay = 0f;
        demandR = demandC = demandI = 0f;
        toast = "";
        Chronicle.Clear();
    }

    public static void Toast(string m)
    {
        toast = m; toastUntil = Time.unscaledTime + 2f;
        if (DevSettings.Enabled && !string.IsNullOrEmpty(m)) Debug.Log("[toast] " + m);   // lets tests read messages from the log
    }

    public static bool PointerOverUI(Vector2 mouse)
    {
        Vector2 p = new Vector2(mouse.x, Screen.height - mouse.y);
        return GameUI.Blocks(p);
    }

    /// <summary>Closest road centre-line sample to a point (or the point itself if there are no roads).
    /// Looked up through a grid of the samples (RoadIndex): the same answer as trying every sample, far quicker.</summary>
    public static Vector3 NearestRoadPoint(Vector3 p)
    {
        int i = RoadIndex.Nearest(roadPts, roadVersion, p, out _);
        return i < 0 ? p : roadPts[i];
    }

    /// <summary>Distance (on the ground plane) from a point to the nearest road centre-line sample
    /// (a huge number if there are no roads).</summary>
    public static float DistToRoad(Vector3 p)
    {
        RoadIndex.Nearest(roadPts, roadVersion, p, out float best);
        return Mathf.Sqrt(best);
    }
}
