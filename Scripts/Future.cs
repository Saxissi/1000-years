using UnityEngine;

/// <summary>
/// After 2026 (master prompt §13): the game does not end; the Modern era runs on, and new technologies arrive by year
/// around the historic town. None of them replaces the old buildings: they change how the town is run, powered and
/// built from then on. Each is announced in the Town Chronicle when its year comes.
///
/// These are game projections, not history (G). Years are spaced so that a town reaching 2026 meets one every few
/// years of play: autonomous transport (2030), advanced renewables (2033), AI-managed utilities (2036), advanced
/// recycling (2040), flood-resistant infrastructure (2045) and engineered timber construction (2050).
/// </summary>
public class Future : MonoBehaviour
{
    public struct Tech { public int year; public string name, text; }
    public static readonly Tech[] List =
    {
        new Tech { year = 2030, name = "Autonomous transport", text = "Driverless shuttles and shared cars came to {0}: fewer cars on the streets, quieter roads and less to mend." },
        new Tech { year = 2033, name = "Advanced renewables", text = "New turbines and solar cells in {0} made half as much power again from the wind and the sun." },
        new Tech { year = 2036, name = "AI-managed utilities", text = "{0}'s water, power and sewage networks began to run themselves, finding leaks before they burst: utilities cost less to run." },
        new Tech { year = 2040, name = "Advanced recycling", text = "{0}'s recycling centre began turning waste back into glass and steel for building." },
        new Tech { year = 2045, name = "Flood-resistant infrastructure", text = "Flood-resistant doors, raised power points and sponge streets came to {0}: floods now do half the damage." },
        new Tech { year = 2050, name = "Engineered timber", text = "{0} began to build in engineered timber again, as it had for its first six hundred years: new buildings use far less concrete and steel." },
    };

    public static bool Has(int i) { return Eras.On && Eras.Year >= List[i].year; }
    public static bool Autonomous { get { return Has(0); } }
    public static bool Renewables { get { return Has(1); } }
    public static bool SmartUtilities { get { return Has(2); } }
    public static bool Recycling { get { return Has(3); } }
    public static bool FloodResistant { get { return Has(4); } }
    public static bool Timber { get { return Has(5); } }

    public static float CarMult { get { return Autonomous ? 0.7f : 1f; } }
    public static float RoadUpkeep { get { return Autonomous ? 0.8f : 1f; } }
    public static float RenewableMult { get { return Renewables ? 1.5f : 1f; } }
    public static float UtilityUpkeep { get { return SmartUtilities ? 0.85f : 1f; } }
    public static float Approval { get { return Autonomous ? 2f : 0f; } }

    /// <summary>The next technology to come, for the goal card ("" when all have come).</summary>
    public static string Next
    {
        get
        {
            foreach (var t in List) if (Eras.Year < t.year) return t.name + " (" + t.year + ")";
            return "";
        }
    }

    int announced = -1;     // the last year whose technologies are in the Chronicle

    void Update()
    {
        if (!Eras.On || GameState.menuOpen) { announced = -1; return; }
        int y = Eras.Year;
        if (announced < 0) { announced = y; return; }           // a loaded or new town: nothing old is announced again
        if (y <= announced) return;
        foreach (var t in List)
            if (t.year > announced && t.year <= y)
            {
                Chronicle.Add(Chronicle.Kind.First, string.Format(t.text, Town.Name));
                GameState.Toast(t.name + " arrives");
            }
        announced = y;
    }
}
