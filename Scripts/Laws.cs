using UnityEngine;

/// <summary>
/// Laws and factions in the 1,000 Years game (after Frostpunk and Tropico). Each era offers a few real English laws with
/// a trade-off; passing one pleases some factions and angers others. Until 1800 the town answers to the Church, the
/// Guilds and the Gentry; from the Victorians on, to the Workers, the Industrialists and the Reformers. Faction support
/// feeds into approval. Other systems read the modifiers below.
/// </summary>
public static class Laws
{
    public class Law
    {
        public string name, text;
        public int from, until;              // years it can be passed (it stays in force once passed, unless repealed)
        public float cost;                   // per day, today's money (negative = income)
        public int[] support = new int[3];   // change to each faction while in force
    }

    public static readonly string[] OldFactions = { "Church", "Guilds", "Gentry" };
    public static readonly string[] NewFactions = { "Workers", "Industrialists", "Reformers" };
    public static string[] Factions { get { return Eras.Current >= Eras.Victorian ? NewFactions : OldFactions; } }

    public static readonly Law[] List =
    {
        new Law { name = "Market charter", from = 1066, until = 1500, cost = -5f, text = "A weekly market and fair. Shops earn 15% more.", support = new[] { 0, 15, -5 } },
        new Law { name = "Forest law", from = 1066, until = 1600, cost = 0f, text = "The woods belong to the lord. Woodcutters make half as much timber.", support = new[] { 0, -15, 20 } },
        new Law { name = "Tithe to the Church", from = 1066, until = 1836, cost = 8f, text = "A tenth to the Church. Costs money; the Church is pleased.", support = new[] { 20, -5, -5 } },
        new Law { name = "Guild ordinances", from = 1200, until = 1700, cost = 0f, text = "Guilds set prices and train apprentices. Shops earn 10% more; industry 10% less.", support = new[] { 0, 20, -10 } },
        new Law { name = "Enclosure", from = 1500, until = 1850, cost = 0f, text = "Common land is fenced off. Farms grow 50% more food; villagers resent it.", support = new[] { -10, -5, 25 } },
        new Law { name = "Poor relief (1601)", from = 1601, until = 1834, cost = 10f, text = "Parishes look after the poor. Costs money; people are happier.", support = new[] { 15, 5, -10 } },
        new Law { name = "Turnpike trust", from = 1706, until = 1880, cost = -6f, text = "Tolls pay for the roads. Road upkeep falls by a third; travellers grumble.", support = new[] { 0, -5, 15 } },
        new Law { name = "Gin restrictions (1751)", from = 1751, until = 2200, cost = 0f, text = "Fewer gin shops. Pubs earn less; the Church approves.", support = new[] { 15, -10, 0 } },
        new Law { name = "Factory Act (1833)", from = 1833, until = 2200, cost = 0f, text = "No young children in mills. Industry earns 10% less.", support = new[] { 20, -15, 15 } },
        new Law { name = "Workhouse (1834)", from = 1834, until = 1948, cost = -8f, text = "Relief only inside the workhouse. Saves money; harsh on the poor.", support = new[] { -25, 15, -10 } },
        new Law { name = "Public Health Act (1848)", from = 1848, until = 2200, cost = 12f, text = "A local board of health. Costs money; cholera spares the town.", support = new[] { 10, -10, 25 } },
        new Law { name = "Council housing (1919)", from = 1919, until = 2200, cost = 15f, text = "The council builds homes. More people want to live here.", support = new[] { 25, -5, 10 } },
        new Law { name = "Green belt (1955)", from = 1955, until = 2200, cost = 0f, text = "Countryside protected. Land costs 50% more; people are happier.", support = new[] { 0, -15, 20 } },
        new Law { name = "Clean Air Act (1956)", from = 1956, until = 2200, cost = 0f, text = "Smokeless zones. Smog no longer harms homes; industry earns 15% less.", support = new[] { 15, -20, 20 } },
        new Law { name = "Conservation areas (1967)", from = 1967, until = 2200, cost = 5f, text = "Buildings over 100 years old can't be rebuilt in a new style, and cobbled streets stay cobbled.", support = new[] { 5, -10, 20 } },
        new Law { name = "Congestion charge", from = 2003, until = 2200, cost = -10f, text = "Drivers pay to enter the centre. Fewer cars; some grumbling.", support = new[] { -5, -10, 15 } },
    };

    public static int Active;                         // bit per law in force (saved)
    public static bool On(int i) { return Eras.On && (Active & (1 << i)) != 0; }
    static bool On(string name) { for (int i = 0; i < List.Length; i++) if (List[i].name == name) return On(i); return false; }

    public static bool Available(int i) { int y = Eras.Year; return Eras.On && y >= List[i].from && y < List[i].until; }

    public static void Toggle(int i)
    {
        if (!Eras.On) return;
        if (On(i)) { Active &= ~(1 << i); GameState.Toast(List[i].name + " repealed"); return; }
        if (!Available(i)) return;
        Active |= 1 << i;
        GameState.Toast(List[i].name + " passed");
        Chronicle.Add(Chronicle.Kind.Civic, Town.Name + " passed the " + List[i].name.ToLowerInvariant() + ". " + List[i].text);
    }

    /// <summary>Support (0-100) for faction f, from 50 plus the laws in force that belong to the faction's age.</summary>
    public static float Support(int f)
    {
        float s = 50f;
        if (f == 0 && !(Eras.Current >= Eras.Victorian) && Charters.Has("Cathedral city")) s = 60f;
        bool late = Eras.Current >= Eras.Victorian;
        for (int i = 0; i < List.Length; i++)
            if (On(i) && (List[i].from >= 1800) == late) s += List[i].support[f];
        s += Decisions.Faction(f);
        return Mathf.Clamp(s, 0f, 100f);
    }

    public static float ApprovalBonus
    {
        get
        {
            if (!Eras.On) return 0f;
            float a = (Support(0) + Support(1) + Support(2)) / 3f - 50f;
            if (On("Poor relief (1601)")) a += 6f;
            if (On("Green belt (1955)")) a += 4f;
            if (On("Enclosure")) a -= 4f;
            if (On("Workhouse (1834)")) a -= 5f;
            if (On("Congestion charge")) a -= 2f;
            return a * 0.4f;
        }
    }

    public static float DailyCost { get { float c = 0f; for (int i = 0; i < List.Length; i++) if (On(i)) c += List[i].cost; return c; } }
    public static float ShopIncome { get { return (On("Market charter") ? 1.15f : 1f) * (On("Guild ordinances") ? 1.1f : 1f) * (On("Gin restrictions (1751)") ? 0.95f : 1f); } }
    public static float IndustryIncome { get { return (On("Guild ordinances") ? 0.9f : 1f) * (On("Factory Act (1833)") ? 0.9f : 1f) * (On("Clean Air Act (1956)") ? 0.85f : 1f); } }
    public static float TimberMult { get { return On("Forest law") ? 0.5f : 1f; } }
    public static float FoodMult { get { return On("Enclosure") ? 1.5f : 1f; } }
    public static float RoadUpkeep { get { return On("Turnpike trust") ? 0.67f : 1f; } }
    public static float LandPrice { get { return On("Green belt (1955)") ? 1.5f : 1f; } }
    public static float CarMult { get { return On("Congestion charge") ? 0.6f : 1f; } }
    public static bool SmogHarmless { get { return On("Clean Air Act (1956)"); } }
    public static bool CholeraProof { get { return On("Public Health Act (1848)"); } }
    public static bool KeepOldLook { get { return On("Conservation areas (1967)"); } }
    public static float HousingDemand { get { return On("Council housing (1919)") ? 0.25f : 0f; } }
}
