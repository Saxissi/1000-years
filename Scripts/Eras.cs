using UnityEngine;

/// <summary>
/// "1,000 Years" mode: one river town from a Norman village in 1066 to today. Each era unlocks its own
/// tools, needs its own utilities, and ends when the town reaches the era's goal; then the calendar jumps to the next
/// era. Sandbox and the challenge are unchanged: they play in the modern era with everything open.
/// </summary>
public class Eras : MonoBehaviour
{
    public const int Mode = 2;                  // GameState.mode for the centuries game

    public class Era
    {
        public string name, problem;
        public int start, end, goalPop;
        public Tool[] unlock;                   // tools that arrive in this era
        public Tool[] goalBuild;                // the town must have built these to move on
        public string[] requires;               // utilities buildings need from this era on (power, water, sewage, rubbish)
    }

    public static readonly Era[] List =
    {
        new Era { name = "Norman village", start = 1066, end = 1200, goalPop = 150, problem = "Harvests and the river",
                  unlock = new[] { Tool.Road, Tool.Residential, Tool.Commercial, Tool.Industrial, Tool.Farm, Tool.Bulldoze, Tool.Renovate, Tool.Mill, Tool.Market, Tool.Park, Tool.Land, Tool.Woodcutter, Tool.ReedBed, Tool.ClayPit, Tool.Quarry, Tool.Castle, Tool.Cathedral, Tool.Manor },
                  goalBuild = new[] { Tool.Mill, Tool.Market }, requires = new string[0] },
        new Era { name = "Medieval town", start = 1200, end = 1485, goalPop = 600, problem = "Fire in the timber streets",
                  unlock = new[] { Tool.Bridge, Tool.MarketHall, Tool.Kiln, Tool.Wharf },
                  goalBuild = new[] { Tool.Bridge, Tool.MarketHall }, requires = new string[0] },
        new Era { name = "Tudor town", start = 1485, end = 1714, goalPop = 1200, problem = "Plague",
                  unlock = new[] { Tool.TownHall, Tool.School, Tool.Police, Tool.Brickworks, Tool.Glassworks },
                  goalBuild = new[] { Tool.TownHall, Tool.School }, requires = new string[0] },
        new Era { name = "Georgian town", start = 1714, end = 1837, goalPop = 2000, problem = "Fire",
                  unlock = new[] { Tool.Water, Tool.Fire, Tool.Library, Tool.Pump },
                  goalBuild = new[] { Tool.Water, Tool.Fire }, requires = new string[0] },
        new Era { name = "Victorian town", start = 1837, end = 1901, goalPop = 3500, problem = "Smoke and cholera",
                  unlock = new[] { Tool.Power, Tool.Health, Tool.Sewage, Tool.HighSchool, Tool.ClockTower, Tool.Foundry, Tool.Station, Tool.Embankment, Tool.Museum },
                  goalBuild = new[] { Tool.Power, Tool.Sewage }, requires = new[] { "water" } },
        new Era { name = "Twentieth century", start = 1901, end = 1990, goalPop = 6000, problem = "Cars and floods",
                  unlock = new[] { Tool.BusStop, Tool.Sports, Tool.WaterPump, Tool.CementWorks },
                  goalBuild = new[] { Tool.BusStop, Tool.Sports }, requires = new[] { "water", "power", "sewage" } },
        new Era { name = "Modern town", start = 1990, end = int.MaxValue, goalPop = int.MaxValue, problem = "Bigger floods, and keeping the old town alive",
                  unlock = new[] { Tool.WindPower, Tool.SolarPower, Tool.Recycling },
                  goalBuild = new Tool[0], requires = new[] { "water", "power", "sewage" } },
    };

    // era numbers other systems check
    public const int Georgian = 3, Victorian = 4, Twentieth = 5, Modern = 6;

    public static bool On { get { return GameState.mode == Mode; } }
    public static int Current;                  // index into List
    public static int StartDay;                 // GameState.day when the current era began
    const float YearsPerDay = 0.18f;

    /// <summary>The calendar year: the era's start plus the time spent in it (it never runs past the era's end).</summary>
    public static int Year
    {
        get
        {
            if (!On) return 2026 + GameState.day / 4;
            var e = List[Current];
            int y = e.start + Mathf.FloorToInt((GameState.day - StartDay) * YearsPerDay);
            return Current >= List.Length - 1 ? y : Mathf.Min(e.end - 1, y);      // after today the calendar just keeps going
        }
    }

    /// <summary>Is a tool available yet? Everything is, outside the centuries game.</summary>
    public static bool Unlocked(Tool t)
    {
        if (!On || t == Tool.None || GameState.IsHandTool(t)) return true;
        for (int i = 0; i <= Current; i++)
            foreach (var u in List[i].unlock) if (u == t) return true;
        return false;
    }

    /// <summary>The era a tool arrives in (for the locked label), or -1.</summary>
    public static int ArrivesIn(Tool t)
    {
        for (int i = 0; i < List.Length; i++) foreach (var u in List[i].unlock) if (u == t) return i;
        return -1;
    }

    /// <summary>Do buildings need this utility yet? Medieval houses use wells, cesspits and candles.</summary>
    public static bool Needs(string utility)
    {
        if (!On) return true;
        foreach (var r in List[Current].requires) if (r == utility) return true;
        return false;
    }

    /// <summary>The era a calendar year falls in.</summary>
    public static int EraOf(int year)
    {
        int e = 0;
        for (int i = 0; i < List.Length; i++) if (year >= List[i].start) e = i;
        return e;
    }

    public static void Reset() { Current = 0; StartDay = 1; locked = false; }

    /// <summary>What still stands between the town and the next era, for the goal card ("" when it is ready).</summary>
    public static string Missing()
    {
        var e = List[Current];
        if (Current >= List.Length - 1) return "";
        string m = "";
        if (GameState.population < e.goalPop) m += GameState.population.ToString("N0") + " / " + e.goalPop.ToString("N0") + " residents";
        foreach (var t in e.goalBuild)
            if (!GameState.HasService(t) && !(t == Tool.Bridge && Bridges.Count > 1))
                m += (m.Length > 0 ? ", " : "") + "a " + ServiceSystem.Get(t).name.ToLowerInvariant();
        return m;
    }

    float check;
    static bool locked;     // the development shortcut holds the era still

    void Awake()
    {
        // development shortcut: era.txt (0-6) plays the showcase town as that era
        if (DevSettings.TryInt("era.txt", out int e)) { GameState.mode = Mode; Current = Mathf.Clamp(e, 0, List.Length - 1); StartDay = 0; locked = true; }
        // development shortcut: year.txt sets the calendar to a year within the era
        if (DevSettings.TryInt("year.txt", out int yr) && yr >= List[Current].start) StartDay = -Mathf.RoundToInt((yr - List[Current].start) / YearsPerDay);
    }

    float devUpAt = -1f; int devUps;

    void Update()
    {
        // development shortcut: eraup.txt "seconds count" moves the era on that many times after a delay
        if (devUpAt < 0f && DevSettings.Has("eraup.txt"))
        {
            var t = DevSettings.Text("eraup.txt").Split(' ');
            devUpAt = Time.unscaledTime + (t.Length > 0 && float.TryParse(t[0], out float s0) ? s0 : 30f);
            devUps = t.Length > 1 && int.TryParse(t[1], out int n) ? n : 1;
        }
        if (devUps > 0 && devUpAt > 0f && Time.unscaledTime > devUpAt && Current < List.Length - 1) { devUps--; Advance(); }
        if (!On || GameState.menuOpen) return;
        check -= Time.unscaledDeltaTime;
        if (check > 0f) return;
        check = 1f;
        if (!locked && Current < List.Length - 1 && Missing() == "") Advance();
    }

    public static void Advance()
    {
        var old = List[Current];
        Current++;
        StartDay = GameState.day;
        var e = List[Current];
        GameState.banner = e.start + ": " + e.name;
        GameState.bannerUntil = Time.unscaledTime + 5f;
        string news = "";
        foreach (var t in e.unlock) news += (news.Length > 0 ? ", " : "") + GameState.ToolName(t);
        GameState.Toast("A new era: " + e.name + (news.Length > 0 ? ". New: " + news : ""));
        GameState.Log("The " + e.name.ToLowerInvariant() + " era began");
        Charters.Offer(Current);
        Chronicle.Add(Chronicle.Kind.Milestone, "The years passed and " + Town.Name + " grew from a " + old.name.ToLowerInvariant() + " into a " + e.name.ToLowerInvariant() + ". " + EraLine(Current));
    }

    static string EraLine(int i)
    {
        switch (i)
        {
            case 1: return "Stone began to replace timber, and a bridge crossed the river.";
            case 2: return "Tall timber houses leaned over the lanes, and a town hall rose over the market.";
            case 3: return "Brick and stone fronts lined the streets, and water came to the town.";
            case 4: return "Mills and chimneys crowded the riverbank, and the town smelled of coal.";
            case 5: return "Cars appeared in the old streets, and buses began to run.";
            case 6: return "Nearly a thousand years after the first cottages, the town still stands by its river.";
            default: return "";
        }
    }
}
