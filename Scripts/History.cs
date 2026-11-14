using UnityEngine;

/// <summary>
/// Dated events in the 1,000 Years game. Each happens once, when the calendar reaches its year (or passes it, if the
/// town moved on to the next era first): the Black Death, the later plagues, the window and brick taxes, the coming of
/// the railway, the cholera years, Decimal Day. Effects are kept fair and readable: they hit buildings that history says
/// would suffer (homes without sewers in a cholera year), and each one is written into the Town Chronicle.
/// Timber towns also catch fire more often than stone and brick ones (see CityEvents).
/// </summary>
public class History : MonoBehaviour
{
    class Ev { public int year; public string title, text; public System.Action act; }

    public static int Done;                 // bit per event already happened (saved)
    int lastYear = -1;
    Ev[] events;

    public static bool WindowTax { get { int y = Eras.Year; return Eras.On && y >= 1696 && y < 1851; } }
    public static bool BrickTax { get { int y = Eras.Year; return Eras.On && y >= 1784 && y < 1850; } }
    public static bool Railway { get { return Decisions.RailwayArrived; } }      // the line comes when the town (or others) invest

    void Awake()
    {
        events = new[]
        {
            new Ev { year = 1348, title = "The Black Death", act = () => Strike(Tool.Residential, 0.33f, false),
                     text = "The Black Death reached {0}. About a third of its people died, and many houses stood empty." },
            new Ev { year = 1563, title = "Plague", act = () => Strike(Tool.Residential, 0.1f, false),
                     text = "Plague returned to {0}; families fled to the country until it passed." },
            new Ev { year = 1665, title = "The last great plague", act = () => Strike(Tool.Residential, 0.12f, false),
                     text = "The great plague of 1665 was the last to strike {0}." },
            new Ev { year = 1696, title = "Window tax", act = null,
                     text = "Parliament taxed windows. In {0} some householders bricked theirs up rather than pay." },
            new Ev { year = 1784, title = "Brick tax", act = null,
                     text = "A tax on bricks made building dearer in {0}." },
            new Ev { year = 1832, title = "Cholera", act = () => Strike(Tool.Residential, 0.2f, true),
                     text = "Cholera broke out in {0}'s crowded streets. Homes without sewers suffered worst." },
            new Ev { year = 1840, title = "Railway mania", act = null,
                     text = "Railway mania: new lines spread across England, and promoters began to talk of {0}." },
            new Ev { year = 1849, title = "Cholera again", act = () => Strike(Tool.Residential, 0.15f, true),
                     text = "Cholera returned to {0}. The town began to talk seriously about sewers." },
            new Ev { year = 1851, title = "Window tax abolished", act = null,
                     text = "The window tax was abolished, and light came back into {0}'s houses." },
            new Ev { year = 1971, title = "Decimal Day", act = null,
                     text = "On 15 February 1971 the pound was split into a hundred new pence. Shillings vanished from {0}'s tills." },
        };
    }

    void Update()
    {
        if (!Eras.On || GameState.menuOpen || ZoneSystem.Instance == null) { lastYear = -1; return; }
        int y = Eras.Year;
        if (lastYear < 0) { lastYear = y; return; }
        if (y == lastYear) return;
        // a jump of decades (the town reached the next era early): the years in between still happened, but they are
        // reported together instead of stopping the game once for each
        bool jump = y - lastYear > 20;
        string passed = "";
        for (int i = 0; i < events.Length; i++)
        {
            var e = events[i];
            if ((Done & (1 << i)) != 0 || y < e.year || lastYear >= e.year) continue;
            Done |= 1 << i;
            string text = string.Format(e.text, Town.Name);
            BuildingRecord.EventYear = e.year;
            try { if (e.act != null) e.act(); }
            finally { BuildingRecord.EventYear = 0; }
            if (jump) passed += (passed.Length > 0 ? ", " : "") + e.title.ToLowerInvariant() + " (" + e.year + ")";
            else GameState.Disaster(e.year + ": " + e.title, null);
            GameState.Log(e.year + ": " + e.title);
            Chronicle.Add(e.act != null ? Chronicle.Kind.Flood : Chronicle.Kind.Milestone, text);
        }
        if (passed.Length > 0) GameState.Toast("While the years passed: " + passed);
        lastYear = y;
    }

    static void Strike(Tool zone, float share, bool onlyWithoutSewers)
    {
        int n = ZoneSystem.Instance.Strike(zone, share, onlyWithoutSewers);
        GameState.Toast(n + (n == 1 ? " home" : " homes") + " emptied");
    }
}
