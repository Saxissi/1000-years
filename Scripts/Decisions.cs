using UnityEngine;

/// <summary>
/// Turning points of the town's history (master prompt, section 4; docs/research/10_DECISIONS.md). When the calendar
/// reaches one, the game pauses and the player chooses; the choice is recorded in the Town Chronicle and changes the
/// simulation for years or for good. Some turning points are not choices but events that still change the town (the
/// world wars, the NHS). The Black Death's aftermath and the railway's arrival are simulated here too.
/// Only in the 1,000 Years game. Choices are saved (one number per decision).
/// </summary>
public class Decisions : MonoBehaviour
{
    public class Option { public string label, text, chronicle; public System.Action act; }
    public class Decision { public int year; public string title, text; public Option[] options; }

    /// <summary>The option chosen for each decision, plus one (0 = not yet reached). Saved.</summary>
    public static int[] Chosen = new int[16];
    public static int RailwayYear;                 // when the line reaches the town (0 = not decided). Saved.
    public static bool RailwayAnnounced;           // the first train has been written into the Chronicle. Saved.
    public static int SkipBefore;                  // a save from before decisions existed: turning points before this year are history
    static int pending = -1;
    static Decision[] list;
    GUIStyle title, body, button;

    public static void Reset() { Chosen = new int[16]; RailwayYear = 0; RailwayAnnounced = false; pending = -1; SkipBefore = 0; }
    const int Passed = 99;                          // a turning point the town lived through without a choice (years skipped, or an old save)

    static int Year { get { return Eras.Year; } }
    static bool Took(int d, int option) { return Eras.On && Chosen.Length > d && Chosen[d] == option + 1; }
    static bool Between(int a, int b) { int y = Year; return y >= a && y < b; }

    // ---------- the modifiers other systems read ----------
    public static float FoodMult
    {
        get
        {
            if (!Eras.On) return 1f;
            float m = 1f;
            if (Between(1348, 1366)) m *= 0.75f;                                  // Black Death: land falls vacant
            if (Took(1, 2) && Between(1349, 1500)) m *= 0.8f;                      // fields put down to grass
            if (Took(2, 0)) m *= 1.2f;                                            // the priory's farms
            if (Took(6, 0) && Between(1940, 1950)) m *= 1.3f;                      // dig for victory
            return m;
        }
    }
    public static float IndustryMult { get { if (!Eras.On) return 1f; float m = 1f; if (Took(1, 2) && Between(1349, 1500)) m *= 1.25f; if (Took(6, 1) && Between(1940, 1946)) m *= 1.3f; return m; } }
    public static float ShopMult { get { if (!Eras.On) return 1f; return Took(8, 0) ? 0.85f : Took(8, 1) ? 1.1f : 1f; } }
    /// <summary>Labour costs: after the Black Death the survivors could ask for more (unless wages were held down).</summary>
    public static float WageMult { get { if (!Eras.On) return 1f; if (Between(1349, 1400)) return Took(1, 0) ? 1.0f : Took(1, 1) ? 1.3f : 1.15f; return 1f; } }
    public static float DailyIncome { get { return Eras.On && Took(8, 0) ? 40f : 0f; } }
    public static float HousingDemand
    {
        get
        {
            if (!Eras.On) return 0f;
            float d = 0f;
            if (Between(1348, 1361)) d -= 0.3f;                                   // empty houses after the plague
            if (Took(1, 1) && Between(1361, 1400)) d += 0.2f;                      // good wages draw people in
            if (Between(1940, 1946)) d += 0.2f;                                   // evacuees
            if (Between(1946, 1960)) d += 0.25f;                                  // the post-war housing shortage
            return d;
        }
    }
    public static float Approval
    {
        get
        {
            if (!Eras.On) return 0f;
            float a = 0f;
            if (Took(0, 1) && Year < 1200) a += 5f;
            if (Took(0, 2) && Year < 1200) a -= 5f;
            if (Took(1, 0) && Between(1349, 1386)) a -= 8f;
            if (Took(1, 0) && Between(1381, 1386)) a -= 10f;                       // the Peasants' Revolt
            if (Took(3, 0) && Between(1760, 1790)) a -= 5f;
            if (Took(3, 1)) a += 4f;
            if (Between(1914, 1919)) a -= 6f;
            if (Took(6, 1) && Between(1940, 1946)) a -= 3f;
            if (Took(8, 0)) a += 3f; if (Took(8, 1)) a += 2f;
            if (Took(9, 0)) a += 4f; if (Took(9, 1)) a += 3f;
            return a;
        }
    }
    /// <summary>Faction support from choices: Church / Guilds / Gentry (Workers / Industrialists / Reformers later).</summary>
    public static float Faction(int f)
    {
        if (!Eras.On) return 0f;
        float s = 0f;
        if (Eras.Current < Eras.Victorian)
        {
            if (Took(0, 0) && f == 2) s += 10f;
            if (Took(0, 2) && f == 2) s += 10f;
            if (Took(0, 3) && f == 0) s += 15f;
            if (Took(1, 0) && f == 2) s += 10f;
            if (Took(1, 1) && f == 1) s += 10f;
            if (Took(2, 0) && f == 2) s += 10f;
            if (Took(2, 1) && f == 0) s -= 5f;
            if (Took(2, 3) && f == 0) s -= 15f;
            if (Took(3, 0) && f == 2) s += 10f;
        }
        else
        {
            if (Took(4, 0) && f == 1) s += 10f;
            if (Took(4, 2) && f == 0) s += 5f;
        }
        return s;
    }
    public static bool FreeNeed(int need) { return Eras.On && ((Took(2, 1) && need == 4) || (Took(2, 2) && need == 9)); }
    public static float CastleCost { get { return Took(0, 0) ? 0.5f : 1f; } }
    public static float ChurchCost { get { return Took(0, 3) ? 0.5f : 1f; } }
    /// <summary>The NHS (1948) pays for the town's hospitals and clinics.</summary>
    public static float HealthUpkeepShare { get { return Eras.On && Year >= 1948 ? 0.2f : 1f; } }
    public static bool RailwayArrived { get { return !Eras.On || (RailwayYear > 0 && Year >= RailwayYear); } }

    // ---------- the turning points ----------
    static Decision[] Build()
    {
        string town = Town.Name;
        return new[]
        {
            new Decision { year = 1068, title = "The Norman settlement", text = "Duke William's men have come. The new lord must decide how " + town + " will be held.", options = new[]
            {
                new Option { label = "Raise a castle", text = "A mound and a timber tower over the river. The castle costs half; the gentry approve.", chronicle = "The Normans chose to hold " + town + " with a castle." },
                new Option { label = "Keep the Saxon families", text = "The old families keep their land and swear fealty. People are happier until 1200.", chronicle = "The new lord let the old Saxon families of " + town + " keep their land." },
                new Option { label = "Grant land to knights", text = "Norman knights take the land: +3,000 now, but the people resent it until 1200.", chronicle = "The lands of " + town + " were granted to Norman knights.", act = () => GameState.money += 3000f },
                new Option { label = "Endow the church", text = "Gifts to the church (-1,500). The Church is pleased; a parish church costs half.", chronicle = "The new lord endowed the church of " + town + ".", act = () => GameState.money -= 1500f },
            } },
            new Decision { year = 1349, title = "After the Black Death", text = "A third of " + town + " is dead. Fields lie empty and the survivors want more for their work. What will the town do?", options = new[]
            {
                new Option { label = "Enforce the Statute of Labourers", text = "Hold wages at the old rates. Costs stay down, but the people are bitter, and in 1381 they may rise.", chronicle = town + " enforced the Statute of Labourers and held wages down." },
                new Option { label = "Pay what labour asks", text = "Wages rise (services cost 30% more until 1400), but people come back to the town sooner.", chronicle = "With labour scarce, " + town + " paid what the survivors asked." },
                new Option { label = "Put the fields down to sheep", text = "Fewer hands needed: food falls by a fifth until 1500, but wool makes industry 25% richer.", chronicle = "The empty fields of " + town + " were turned over to sheep, and wool brought new wealth." },
            } },
            new Decision { year = 1536, title = "The Dissolution of the Monasteries", text = "The King's commissioners have closed the priory beside " + town + ". Its lands, buildings and hospital are for the taking.", options = new[]
            {
                new Option { label = "Buy the priory lands", text = "-6,000 now. Farms grow 20% more for good; the gentry approve.", chronicle = town + "'s gentry bought the priory lands after the Dissolution.", act = () => GameState.money -= 6000f },
                new Option { label = "Make it a grammar school", text = "Every home counts as having schooling, for good. The Church is not pleased.", chronicle = "The priory of " + town + " became a grammar school." },
                new Option { label = "Keep its hospital", text = "-2,000. The priory hospital becomes an almshouse: every home counts as having a doctor.", chronicle = "The priory hospital of " + town + " was kept as an almshouse for the sick and old.", act = () => GameState.money -= 2000f },
                new Option { label = "Quarry it for stone", text = "Its walls are pulled down: +150 stone and +30 lime for building. The Church is angry.", chronicle = "The priory of " + town + " was pulled down and its stone carted off for building.", act = () => { Materials.stock[(int)Materials.M.Stone] += 150f; Materials.stock[(int)Materials.M.Lime] += 30f; } },
            } },
            new Decision { year = 1760, title = "Enclosure of the common fields", text = "The landowners petition Parliament to enclose " + town + "'s open fields and common.", options = new[]
            {
                new Option { label = "Enclose", text = "Hedged fields: farms grow 50% more (the Enclosure law). Villagers lose their common rights and resent it for a generation.", chronicle = "An Act of Parliament enclosed the open fields of " + town + ".", act = () => { for (int i = 0; i < Laws.List.Length; i++) if (Laws.List[i].name == "Enclosure") Laws.Active |= 1 << i; } },
                new Option { label = "Keep the common", text = "The village keeps its common grazing. People are happier for good.", chronicle = town + " kept its common fields open." },
            } },
            new Decision { year = 1836, title = "The railway company", text = "Promoters want to run a line through " + town + ". They are selling shares.", options = new[]
            {
                new Option { label = "Subscribe for shares", text = "-8,000. The line comes within four years: cheap slate and coal, visitors, a station.", chronicle = town + "'s merchants put their money into the railway.", act = () => { GameState.money -= 8000f; RailwayYear = Mathf.Max(1840, Year + 4); } },
                new Option { label = "Let others invest", text = "No cost; the line comes when the company can afford it, in about twenty years.", chronicle = town + " left the railway to others.", act = () => RailwayYear = Year + 20 },
                new Option { label = "Oppose the line", text = "Keep the old town quiet. The railway passes it by until 1901.", chronicle = town + " opposed the railway, and the line was laid through another town.", act = () => RailwayYear = 1901 },
            } },
            new Decision { year = 1914, title = "War", text = "Britain is at war. The young men of " + town + " are joining up.", options = new[]
            {
                new Option { label = "Continue", text = "Until 1919 people are anxious and grieving.", chronicle = null, act = () => Chronicle.Add(Chronicle.Kind.Milestone, "1914: war. " + Mathf.Max(5, GameState.population / 9) + " men of " + town + " served in the Great War; " + Mathf.Max(1, GameState.population / 80) + " did not come home. Their names are on the memorial.") },
            } },
            new Decision { year = 1940, title = "The Second World War", text = "Rationing, the blackout and air raids. How will " + town + " do its part?", options = new[]
            {
                new Option { label = "Dig for victory", text = "Allotments everywhere: food grows 30% more until 1950.", chronicle = town + " dug for victory: parks and gardens became allotments." },
                new Option { label = "Turn the factories to war work", text = "Industry earns 30% more until 1946; people work long hours.", chronicle = town + "'s factories turned to war work." },
            } },
            new Decision { year = 1948, title = "The National Health Service", text = "From 5 July 1948 medical care is free for everyone, paid for by the nation.", options = new[]
            {
                new Option { label = "Continue", text = "The nation now pays most of the cost of the town's clinics and hospitals.", chronicle = "5 July 1948: the National Health Service began. Care in " + town + " became free for all." },
            } },
            new Decision { year = 1995, title = "Supermarket or high street?", text = "A supermarket chain wants to build on the edge of " + town + ".", options = new[]
            {
                new Option { label = "Approve it", text = "Cheap food and jobs: +40 a day, people are a little happier, but high-street shops earn 15% less.", chronicle = town + " approved an out-of-town supermarket." },
                new Option { label = "Protect the high street", text = "The old shops keep their trade: shops earn 10% more.", chronicle = town + " refused the supermarket to protect its high street." },
            } },
            new Decision { year = 2005, title = "The bypass", text = "Traffic chokes the old streets. Build a bypass across the fields?", options = new[]
            {
                new Option { label = "Build the bypass", text = "-20,000. The old town is quieter and safer.", chronicle = town + " built a bypass, and lorries left the old streets.", act = () => GameState.money -= 20000f },
                new Option { label = "Protect the countryside", text = "The fields stay green; people are glad of it.", chronicle = town + " refused the bypass to protect its countryside." },
            } },
        };
    }

    void Update()
    {
        if (!Eras.On || GameState.menuOpen) return;
        if (list == null) list = Build();
        int y = Year;
        // the railway reaching town: the signature moment of the Victorian age
        if (!RailwayAnnounced && RailwayYear > 0 && y >= RailwayYear)
        {
            RailwayAnnounced = true;
            Chronicle.Add(Chronicle.Kind.Milestone, RailwayYear + ": the first train steamed into " + Town.Name + ", bringing Welsh slate, coal and visitors.");
            GameState.Toast("The railway has reached " + Town.Name + "!");
        }
        // an air raid on a town worth bombing (a railway and factories)
        if (Chosen[6] > 0 && !raidDone && y >= 1941 && y < 1945 && RailwayArrived && ZoneSystem.Instance != null) { raidDone = true; AirRaid(); }
        if (pending >= 0) return;
        for (int i = 0; i < list.Length && i < Chosen.Length; i++)
        {
            if (Chosen[i] != 0 || y < list[i].year) continue;
            if (list[i].year < SkipBefore || y > list[i].year + 40)
            {
                Chosen[i] = Passed;
                if (i == 4 && RailwayYear == 0) RailwayYear = Mathf.Max(1840, Mathf.Min(y, list[i].year + 20));   // the line came anyway
                continue;
            }
            if (i == 4 && Eras.Current < Eras.Victorian) continue;                  // the railway question waits for the Victorian town
            if (GameState.demo && !DevSettings.TestHas("decide") && !DevSettings.TestHas("askdecision")) continue;
            if (DevSettings.TestHas("decide")) { Choose(i, 0); continue; }
            pending = i;
            GameState.speed = 0; Time.timeScale = 0f;
            break;
        }
    }
    bool raidDone;

    static void AirRaid()
    {
        int hit = ZoneSystem.Instance.AirRaid(4);
        if (hit > 0)
        {
            Chronicle.Add(Chronicle.Kind.Fire, "1941: German bombers, aiming for the railway and the works, hit " + Town.Name + ". " + hit + " buildings were destroyed.");
            GameState.Toast("Air raid: " + hit + " buildings destroyed");
        }
    }

    static void Choose(int d, int option)
    {
        var dec = list[d]; var o = dec.options[option];
        Chosen[d] = option + 1;
        if (o.act != null) o.act();
        if (!string.IsNullOrEmpty(o.chronicle)) Chronicle.Add(Chronicle.Kind.Civic, dec.year + ": " + o.chronicle);
        Debug.Log("[decision] " + dec.title + ": " + o.label);
    }

    void OnGUI()
    {
        if (pending < 0 || GameState.menuOpen || list == null) return;
        GUI.matrix = Matrix4x4.identity;
        float s = Screen.height / 900f * GameState.uiScale;
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            body = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            button = new GUIStyle(GUI.skin.button) { wordWrap = true, alignment = TextAnchor.UpperCenter };
            title.normal.textColor = body.normal.textColor = Color.white;
        }
        title.fontSize = Mathf.RoundToInt(26 * s); body.fontSize = Mathf.RoundToInt(16 * s); button.fontSize = Mathf.RoundToInt(14 * s);
        GUI.color = new Color(0f, 0f, 0f, 0.62f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        var d = list[pending];
        GUI.Label(new Rect(0, Screen.height * 0.16f, Screen.width, 44 * s), d.year + ": " + d.title, title);
        GUI.Label(new Rect(Screen.width * 0.18f, Screen.height * 0.16f + 48 * s, Screen.width * 0.64f, 60 * s), d.text, body);
        int n = d.options.Length;
        float w = Mathf.Min(290 * s, (Screen.width * 0.9f - (n - 1) * 18 * s) / n), h = 170 * s, gap = 18 * s;
        float x0 = (Screen.width - (n * w + (n - 1) * gap)) / 2f, y = Screen.height * 0.36f;
        for (int k = 0; k < n; k++)
            if (GUI.Button(new Rect(x0 + k * (w + gap), y, w, h), "\n" + d.options[k].label.ToUpperInvariant() + "\n\n" + d.options[k].text, button))
            {
                Choose(pending, k);
                pending = -1;
                GameState.speed = 1; Time.timeScale = 1f;
            }
    }
}
