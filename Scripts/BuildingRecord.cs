using System.Collections.Generic;
using UnityEngine;

/// <summary>One thing that happened to a building, in the year it happened.</summary>
[System.Serializable]
public class BuildingEvent
{
    public int year;
    public string kind = "";    // built, extended, renovated, repaired, damaged, emptied, decay, note
    public string text = "";
}

/// <summary>
/// The history of one building: when it was built and in which style, what it is made of, what it was built for and
/// what it is used for now, its condition, and what has happened to it since (extended, flooded, emptied by plague,
/// renovated, repaired). A building keeps the style it was built in for as long as it stands; only a deliberate
/// renovation rebuilds it in the style of the day. Saved with the town.
///
/// The record is the one true source of a building's style (era); the lot's own style number is copied from it.
/// The type name ("Hall house") is worked out again whenever the building changes size, so it can't go stale.
/// </summary>
[System.Serializable]
public class BuildingRecord
{
    public int built;               // year it was put up (0 = unknown, as in older saves)
    public int era;                 // Eras index of its architectural style
    public string type = "";        // e.g. "Cruck cottage", "Shop", "Workshop"; refreshed from era, zone and size
    public string materials = "";   // e.g. "timber, thatch, clay"
    public string original = "";    // what it was built for
    public string purpose = "";     // what it is used for now
    public int condition = 100;     // 0-100: kept up by its owners while the town can afford it
    public int extensions;          // times it has been enlarged in its own style
    public int core;                // an older structure kept behind a newer front: its era + 1 (0 = none)
    public int origin;              // the style it was first built in: era + 1 (0 = unknown; worked out on load)
    public List<Owner> owners = new List<Owner>();   // the families who owned it, oldest first
    public int listed;              // statutory listing (from 1947): 0 none, 1 Grade II, 2 Grade II*, 3 Grade I
    public static readonly string[] Grades = { "", "Grade II", "Grade II*", "Grade I" };
    /// <summary>Daily visitor income this building brings (listed buildings in good repair draw tourists).</summary>
    public float TourismIncome { get { return listed == 0 ? 0f : (listed == 3 ? 2.5f : listed == 2 ? 1.0f : 0.3f) * Mathf.Clamp01(condition / 80f); } }

    /// <summary>One household that lived in the building (see Households.cs). A family name alone in older saves; the rest is filled in.</summary>
    [System.Serializable] public class Owner
    {
        public int from; public string name = "";
        public string head = "";        // the head of the household ("Thomas")
        public string trade = "";       // "weaver", "attorney", "nurse"
        public int rank;                // 0 labouring, 1 middling, 2 gentry
        public int gen = 1;             // the generation of this family in the house
        public int size;                // people in the household
        public int tenure;              // 0 owned, 1 rented, 2 council
        public string landlord = "";
    }

    public const int MaxOwners = 16;
    [System.NonSerialized] public int lastScore;
    /// <summary>The share of the town's buildings first built in each era (counted once a year).</summary>
    public static readonly float[] OriginShare = new float[7];
    public int OriginEra { get { return origin > 0 ? origin - 1 : core > 0 ? core - 1 : era; } }
    public string OwnerNow { get { return owners != null && owners.Count > 0 ? owners[owners.Count - 1].name : ""; } }

    /// <summary>English family names, for owners.</summary>
    public static readonly string[] Families =
    {
        "Fletcher", "Mason", "Cooper", "Turner", "Webb", "Harding", "Foster", "Carter", "Lane", "Palmer", "Shepherd", "Ward",
        "Bailey", "Hayward", "Pike", "Thatcher", "Smith", "Baker", "Miller", "Wright", "Chandler", "Fuller", "Dyer", "Tanner",
        "Archer", "Bowyer", "Cook", "Draper", "Hunt", "Knight", "Parsons", "Reeve", "Sawyer", "Slater", "Taylor", "Walker"
    };

    public void AddOwner(string name, int year)
    {
        if (owners == null) owners = new List<Owner>();
        int i = owners.Count;
        while (i > 0 && owners[i - 1].from > year) i--;
        owners.Insert(i, new Owner { from = year, name = name });
        if (owners.Count > MaxOwners) owners.RemoveAt(1);
    }

    /// <summary>How historically significant the building is, in a word, with the reasons.</summary>
    public string Significance(out string why)
    {
        int score = 0; string reasons = "";
        void Reason(string r, int pts) { score += pts; reasons += (reasons.Length > 0 ? "; " : "") + r; }
        int age = Age;
        if (age >= 300) Reason("over " + (age / 100 * 100) + " years old", 3);
        else if (age >= 150) Reason(age + " years old", 2);
        else if (age >= 75) Reason(age + " years old", 1);
        int now = Eras.On ? Eras.Current : Eras.Modern;
        bool rare = OriginShare[Mathf.Clamp(OriginEra, 0, 6)] < 0.15f;     // rarity: few of its age survive in the town
        if (OriginEra <= now - 3 && rare) Reason("a rare survival from the " + StyleName(OriginEra).ToLowerInvariant() + " town", 2);
        if (OriginEra == 0 && now >= 3 && rare) Reason("one of the oldest houses in England", 2);
        if (core > 0) Reason("a " + StyleName(core - 1).ToLowerInvariant() + " house hidden behind a later front", 1);
        bool plague = false, flood = false;
        foreach (var e in events) { if (e.kind == "emptied") plague = true; if (e.kind == "damaged") flood = true; }
        if (plague) Reason("survived plague years", 1);
        if (flood) Reason("survived floods", 1);
        if (owners != null && owners.Count >= 4) Reason("home to " + owners.Count + " families", 1);
        why = reasons;
        lastScore = score;
        return score >= 6 ? "Exceptional" : score >= 4 ? "Notable" : score >= 2 ? "Local interest" : "Not yet";
    }
    public List<BuildingEvent> events = new List<BuildingEvent>();
    public List<string> history = new List<string>();   // saves before version 5 kept text lines; moved into events on load

    public const int MaxEvents = 24;

    /// <summary>Set while a dated event from the past is applied (years skipped), so it is recorded in its own year.</summary>
    public static int EventYear;
    public static int Now { get { return EventYear > 0 ? EventYear : Eras.Year; } }

    /// <summary>Adds an event in date order (events from skipped years can arrive after later ones).</summary>
    public void Add(string kind, string text, int year = 0)
    {
        var e = new BuildingEvent { year = year > 0 ? year : Now, kind = kind, text = text };
        int i = events.Count;
        while (i > 1 && events[i - 1].year > e.year) i--;
        events.Insert(i, e);
        if (events.Count > MaxEvents) events.RemoveAt(1);    // keep the first line (when it was built)
    }

    /// <summary>Older records kept history as "year: text" lines; turn them into events (once, on load).</summary>
    public void Migrate()
    {
        if (events == null) events = new List<BuildingEvent>();
        if (history == null) history = new List<string>();
        if (events.Count == 0)
            foreach (var h in history)
            {
                int colon = h.IndexOf(": ");
                int y = 0;
                bool dated = colon > 0 && int.TryParse(h.Substring(0, colon), out y);
                string text = dated ? h.Substring(colon + 2) : h;
                string kind = text.StartsWith("built") ? "built" : text.StartsWith("enlarged") ? "extended" : text.StartsWith("rebuilt") ? "renovated"
                            : text.Contains("flood") ? "damaged" : text.Contains("plague") || text.Contains("cholera") ? "emptied" : "note";
                events.Add(new BuildingEvent { year = dated ? y : built, kind = kind, text = text });
            }
        history.Clear();
        if (owners == null) owners = new List<Owner>();
        if (origin == 0)
        {
            // the first style: an older core, or the style it had before its first rebuilding ("(it had been medieval)")
            int o = core > 0 ? core - 1 : era;
            foreach (var e in events)
            {
                int k = e.text.IndexOf("(it had been ");
                if (k < 0) continue;
                string name = e.text.Substring(k + 13).TrimEnd(')');
                for (int i = 0; i < StyleNames.Length; i++) if (StyleNames[i].ToLowerInvariant() == name) { o = i; break; }
                break;
            }
            origin = o + 1;
        }
        if (materials == null) materials = "";
        if (type == null) type = "";
        if (original == null) original = "";
        if (purpose == null) purpose = "";
    }

    public bool Valid { get { return built > 0 || (events != null && events.Count > 0) || (history != null && history.Count > 0); } }

    /// <summary>The history as lines to show, oldest first.</summary>
    public IEnumerable<string> Lines()
    {
        foreach (var e in events) yield return (e.year > 0 ? e.year + ": " : "") + e.text;
    }

    public int Age { get { return built > 0 ? Mathf.Max(0, Eras.Year - built) : 0; } }

    public string ConditionWord
    {
        get { return condition >= 80 ? "Well kept" : condition >= 55 ? "Weathered" : condition >= 30 ? "Shabby" : "Derelict"; }
    }

    /// <summary>A list of materials, in words.</summary>
    public static string Words(float[] recipe)
    {
        string s = "";
        if (recipe == null) return s;
        for (int i = 0; i < Materials.Count && i < recipe.Length; i++) if (recipe[i] > 0f) s += (s.Length > 0 ? ", " : "") + Materials.Names[i].ToLowerInvariant();
        return s;
    }

    /// <summary>The materials a building of this era is made of, in words.</summary>
    public static string MaterialsOf(int era, Tool zone) { return Words(Materials.Recipe(era, zone, 1)); }

    /// <summary>What kind of building this is, in the words of its time.</summary>
    public static string TypeOf(int era, Tool zone, int level)
    {
        if (zone == Tool.Residential)
        {
            switch (era)
            {
                case 0: return level == 1 ? "Peasant cottage" : "Longhouse";
                case 1: return level == 1 ? "Cottage" : level == 2 ? "Hall house" : "Merchant's house";
                case 2: return level == 1 ? "Timber-framed cottage" : "Jettied town house";
                case 3: return level == 1 ? "Georgian cottage" : level == 2 ? "Georgian townhouse" : "Georgian merchant's house";
                case 4: return level == 1 ? "Workers' terrace" : level == 2 ? "Bay-fronted terrace" : "Victorian villa";
                case 5: return level == 1 ? "Semi-detached house" : "Block of flats";
                default: return level == 1 ? "Modern house" : "Apartments";
            }
        }
        if (zone == Tool.Commercial) return era <= 2 ? "Shop and dwelling" : era <= 4 ? "Shop" : "Shop or office";
        if (zone == Tool.Industrial) return era <= 2 ? "Workshop" : era <= 4 ? "Works" : "Factory";
        return "Field";
    }

    /// <summary>The type name, allowing for a refronted building ("Georgian-fronted hall house").</summary>
    public static string TypeOf(BuildingRecord r, Tool zone, int level)
    {
        if (r.core > 0 && r.core - 1 < r.era) return StyleName(r.era) + "-fronted " + TypeOf(r.core - 1, zone, level).ToLowerInvariant();
        return TypeOf(r.era, zone, level);
    }

    public static readonly string[] StyleNames = { "Norman", "Medieval", "Tudor", "Georgian", "Victorian", "20th-century", "Modern" };
    public static string StyleName(int era) { return StyleNames[Mathf.Clamp(era, 0, StyleNames.Length - 1)]; }
}
