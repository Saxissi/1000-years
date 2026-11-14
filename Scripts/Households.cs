using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The households who live in the town's buildings: a named head, a trade, a social rank, the size of the household,
/// whether they own the house or rent it, and how many generations of the family have lived there.
///
/// Households are an aggregated simulation, as the master prompt asks: nobody is simulated as an individual. Each
/// building's record keeps a short list of its occupants (BuildingRecord.owners), and once a year ZoneSystem.Weather
/// passes the house on to the next generation or to a new family. The trades come from the era, the kind of building
/// and the town's industries; families can rise (a weaver's grandson a merchant) or fall over the generations.
/// See docs/research/11_HOUSEHOLDS.md for the historical basis.
/// </summary>
public static class Households
{
    public static readonly string[] Ranks = { "labouring", "middling", "gentry" };
    public static readonly string[] Tenures = { "owner-occupied", "rented", "council tenancy" };

    // first names by era: common English names of each period (male, then female)
    static readonly string[][] Male =
    {
        new[] { "William", "Robert", "Walter", "Ralph", "Hugh", "Richard", "Roger", "Geoffrey", "Godwin", "Alfred" },
        new[] { "John", "Thomas", "William", "Richard", "Robert", "Henry", "Walter", "Nicholas", "Adam", "Simon" },
        new[] { "John", "Thomas", "William", "Richard", "Henry", "Edward", "Robert", "Nicholas", "Francis", "Christopher" },
        new[] { "John", "William", "Thomas", "George", "James", "Joseph", "Samuel", "Charles", "Richard", "Edward" },
        new[] { "William", "John", "George", "Thomas", "James", "Albert", "Arthur", "Frederick", "Henry", "Alfred" },
        new[] { "John", "William", "George", "Arthur", "Ernest", "Harold", "Frank", "Peter", "David", "Michael" },
        new[] { "Oliver", "Jack", "Harry", "James", "Daniel", "Thomas", "Mohammed", "Joshua", "Liam", "Adam" },
    };
    static readonly string[][] Female =
    {
        new[] { "Matilda", "Alice", "Emma", "Agnes", "Edith", "Mabel", "Isabel", "Cecily" },
        new[] { "Agnes", "Joan", "Alice", "Margaret", "Isabel", "Matilda", "Emma", "Juliana" },
        new[] { "Elizabeth", "Margaret", "Agnes", "Joan", "Anne", "Alice", "Mary", "Katherine" },
        new[] { "Mary", "Elizabeth", "Sarah", "Ann", "Jane", "Hannah", "Susannah", "Martha" },
        new[] { "Mary", "Elizabeth", "Sarah", "Annie", "Emma", "Florence", "Edith", "Alice" },
        new[] { "Mary", "Margaret", "Doris", "Joan", "Dorothy", "Jean", "Susan", "Linda" },
        new[] { "Olivia", "Amelia", "Emily", "Sophie", "Jessica", "Chloe", "Priya", "Grace" },
    };

    // trades by era and rank: [era][rank]
    static readonly string[][][] Trades =
    {
        new[] {   // Norman
            new[] { "cottar", "villein", "swineherd", "ploughman", "shepherd" },
            new[] { "smith", "miller", "carpenter", "potter", "freeman farmer" },
            new[] { "reeve", "knight's steward", "priest" } },
        new[] {   // medieval
            new[] { "labourer", "carter", "thatcher", "shepherd", "spinster" },
            new[] { "weaver", "tanner", "fuller", "dyer", "baker", "brewer", "cordwainer", "smith" },
            new[] { "wool merchant", "mercer", "guild master", "bailiff" } },
        new[] {   // Tudor
            new[] { "labourer", "servant", "carter", "spinner", "husbandman" },
            new[] { "clothier", "joiner", "glover", "butcher", "chandler", "innkeeper" },
            new[] { "yeoman", "merchant", "lawyer", "grammar master", "gentleman" } },
        new[] {   // Georgian
            new[] { "labourer", "servant", "stocking knitter", "ostler", "washerwoman" },
            new[] { "shopkeeper", "clockmaker", "printer", "cabinet maker", "schoolmaster", "coachman" },
            new[] { "attorney", "surgeon", "banker", "merchant", "clergyman", "gentleman" } },
        new[] {   // Victorian
            new[] { "mill hand", "labourer", "domestic servant", "laundress", "navvy" },
            new[] { "railwayman", "clerk", "engine fitter", "draper", "schoolmistress", "police constable" },
            new[] { "mill owner", "solicitor", "doctor", "manufacturer", "bank manager" } },
        new[] {   // 20th century
            new[] { "factory hand", "bus conductor", "cleaner", "labourer", "shop assistant" },
            new[] { "electrician", "typist", "nurse", "teacher", "mechanic", "postman" },
            new[] { "company director", "doctor", "solicitor", "headmaster", "architect" } },
        new[] {   // Modern
            new[] { "care worker", "delivery driver", "retail assistant", "warehouse operative", "cleaner" },
            new[] { "nurse", "electrician", "teacher", "software developer", "paramedic", "plumber" },
            new[] { "business owner", "consultant", "GP", "barrister", "company director" } },
    };

    /// <summary>Typical household size (people under one roof) in each era.</summary>
    static readonly float[] Size = { 4.5f, 4.5f, 4.8f, 4.8f, 4.6f, 3.2f, 2.4f };

    static int Hash(string s, int salt)
    {
        unchecked { int h = salt * 31 + 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; }
    }

    static string Pick(string[] a, int h) { return a[h % a.Length]; }

    public static string HeadName(int era, int h)
    {
        era = Mathf.Clamp(era, 0, 6);
        // women headed perhaps one household in six (widows, mostly) before the 20th century
        bool woman = (h / 7) % (era >= 5 ? 3 : 6) == 0;
        return Pick(woman ? Female[era] : Male[era], h / 13);
    }

    /// <summary>A trade of the era, picked by a number (for the town diary).</summary>
    public static string AnyTrade(int era, int h)
    {
        era = Mathf.Clamp(era, 0, 6);
        int rank = h % 10 < 5 ? 0 : h % 10 < 9 ? 1 : 2;
        return Pick(Trades[era][rank], h / 7);
    }

    /// <summary>The usual rank of a household in this kind of building.</summary>
    public static int RankFor(Tool zone, int level, int era, int h)
    {
        int r = zone == Tool.Commercial || zone == Tool.Industrial ? 1 : level >= 3 ? 2 : level == 2 ? 1 : 0;
        int roll = h % 10;
        if (roll == 0) r = Mathf.Max(0, r - 1); else if (roll == 9) r = Mathf.Min(2, r + 1);
        if (zone == Tool.Commercial || zone == Tool.Industrial) r = Mathf.Max(1, r);
        return r;
    }

    public static string TradeFor(int era, int rank, Tool zone, string purpose, int h)
    {
        era = Mathf.Clamp(era, 0, 6);
        if (zone == Tool.Commercial && purpose.Length > 0 && rank == 1) return "keeper of the " + purpose.ToLowerInvariant();
        if (zone == Tool.Industrial && purpose.Length > 0) return rank >= 2 ? "master of the " + purpose.ToLowerInvariant() : purpose.ToLowerInvariant();
        return Pick(Trades[era][Mathf.Clamp(rank, 0, 2)], h / 3);
    }

    /// <summary>How a house of this era and size is usually held.</summary>
    public static int TenureFor(int era, Tool zone, int level, int year, string type, int h)
    {
        int roll = h % 100;
        if (zone != Tool.Residential) return roll < 40 ? 1 : 0;
        if (type.Contains("Council") || type.Contains("Prefab") || type.Contains("Tower") || type.Contains("Deck")) return 2;
        if (era <= 2) return roll < (level <= 1 ? 50 : 20) ? 1 : 0;      // tenants of the manor or of townsmen
        if (era <= 4) return roll < (level <= 2 ? 85 : 30) ? 1 : 0;      // most Georgian and Victorian families rented
        if (year < 1945) return roll < 55 ? 1 : 0;
        if (year < 1990) return roll < 35 ? 1 : 0;
        return roll < 35 ? 1 : 0;                                          // about two-thirds own their homes today
    }

    /// <summary>Fills in a household that has only a family name (new occupants, or a save from before households).</summary>
    public static void Fill(BuildingRecord.Owner o, BuildingRecord rec, Tool zone, int level, BuildingRecord.Owner before)
    {
        if (o.head.Length > 0) return;
        int era = Eras.EraOf(Mathf.Max(1066, o.from));
        int h = Hash(o.name, o.from);
        bool inherited = before != null && before.name == o.name;
        if (inherited)
        {
            o.gen = Mathf.Max(1, before.gen) + 1;
            o.tenure = before.tenure; o.landlord = before.landlord;
            // the next generation mostly follows the family trade, but families rise and fall
            int roll = h % 10;
            o.rank = Mathf.Clamp(before.rank + (roll < 2 ? 1 : roll == 9 ? -1 : 0), 0, 2);
            o.trade = o.rank == before.rank && roll < 7 && era == Eras.EraOf(Mathf.Max(1066, before.from)) ? before.trade : TradeFor(era, o.rank, zone, rec.purpose, h);
        }
        else
        {
            o.gen = 1;
            o.rank = RankFor(zone, level, era, h);
            o.trade = TradeFor(era, o.rank, zone, rec.purpose, h);
            o.tenure = TenureFor(era, zone, level, o.from, rec.type, h);
            o.landlord = o.tenure == 1 ? (era <= 1 ? "the lord of the manor" : BuildingRecord.Families[(h / 11) % BuildingRecord.Families.Length] + " family") : o.tenure == 2 ? "the council" : "";
            if (o.landlord == o.name + " family") o.landlord = "the " + BuildingRecord.Families[(h / 17 + 3) % BuildingRecord.Families.Length] + " family";
            else if (o.landlord.EndsWith(" family")) o.landlord = "the " + o.landlord;
        }
        o.head = HeadName(era, h);
        o.size = Mathf.Max(1, Mathf.RoundToInt(Size[era] * (0.5f + (h % 9) / 8f) * (zone == Tool.Residential ? 1f + 0.25f * (level - 1) : 1f)));
    }

    /// <summary>Makes sure every occupant of the building has a full household (cheap; only fills what is missing).</summary>
    public static void Ensure(BuildingRecord rec, Tool zone, int level)
    {
        if (rec == null || rec.owners == null) return;
        for (int i = 0; i < rec.owners.Count; i++) Fill(rec.owners[i], rec, zone, level, i > 0 ? rec.owners[i - 1] : null);
    }

    /// <summary>The occupants, joined into lineages: one line for each unbroken run of one family.</summary>
    public struct Lineage { public string name, heads, trades; public int from, to, gens, size, rank, tenure; public string landlord; }

    public static List<Lineage> Lineages(BuildingRecord rec)
    {
        var l = new List<Lineage>();
        if (rec == null || rec.owners == null) return l;
        for (int i = 0; i < rec.owners.Count; i++)
        {
            var o = rec.owners[i];
            int to = i + 1 < rec.owners.Count ? rec.owners[i + 1].from : 0;
            if (l.Count > 0 && l[l.Count - 1].name == o.name)
            {
                var last = l[l.Count - 1];
                last.to = to; last.gens++; last.size = o.size; last.rank = o.rank; last.tenure = o.tenure;
                if (!last.trades.Contains(o.trade)) last.trades += ", then " + o.trade;
                last.heads = o.head;
                l[l.Count - 1] = last;
            }
            else l.Add(new Lineage { name = o.name, heads = o.head, trades = o.trade, from = o.from, to = to, gens = 1, size = o.size, rank = o.rank, tenure = o.tenure, landlord = o.landlord });
        }
        // records keep only so many occupants, and long gaps between them stand for generations not written down
        for (int i = 0; i < l.Count; i++)
        {
            var x = l[i]; int end = x.to > 0 ? x.to : Eras.Year;
            x.gens = Mathf.Max(x.gens, 1 + (end - x.from) / 32);
            l[i] = x;
        }
        return l;
    }

    public static string Ordinal(int n)
    {
        int t = n % 100;
        string s = t >= 11 && t <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th";
        return n + s;
    }

    /// <summary>One-line description of the present household, for the inspector summary.</summary>
    public static string Present(BuildingRecord rec, Tool zone)
    {
        if (rec == null || rec.owners == null || rec.owners.Count == 0) return "";
        var o = rec.owners[rec.owners.Count - 1];
        var ls = Lineages(rec); var lin = ls[ls.Count - 1];
        string who = o.head + " " + o.name + ", " + o.trade;
        string gens = lin.gens > 1 ? " · " + Ordinal(lin.gens) + " generation here since " + lin.from : " · since " + o.from;
        string hold = o.tenure == 1 ? " · tenants of " + o.landlord : o.tenure == 2 ? " · council tenants" : "";
        string home = zone == Tool.Residential ? " · household of " + o.size : "";
        return who + gens + hold + home;
    }

    // ---------------------------------------------------------------------------------------------- the town's people

    /// <summary>Share of people under 15, 15–64 and 65 and over, by era (rough census-based figures).</summary>
    public static readonly float[][] AgeShares =
    {
        new[] { 0.35f, 0.60f, 0.05f }, new[] { 0.35f, 0.60f, 0.05f }, new[] { 0.36f, 0.58f, 0.06f }, new[] { 0.37f, 0.57f, 0.06f },
        new[] { 0.35f, 0.60f, 0.05f }, new[] { 0.24f, 0.65f, 0.11f }, new[] { 0.18f, 0.63f, 0.19f },
    };

    public class Census
    {
        public int households, people, renters, council, newcomers;
        public int[] ranks = new int[3];
        public Dictionary<string, int> trades = new Dictionary<string, int>();
        public List<string> oldest = new List<string>();
    }

    /// <summary>Counts the town's households (called when the Town panel is open, not every frame).</summary>
    public static Census Count()
    {
        var c = new Census();
        if (ZoneSystem.Instance == null) return c;
        var lines = new List<KeyValuePair<int, string>>();
        int y = Eras.Year;
        ZoneSystem.Instance.EachBuilding((pos, zone, level, rec) =>
        {
            if (zone != Tool.Residential || rec.owners == null || rec.owners.Count == 0) return;
            Ensure(rec, zone, level);
            var o = rec.owners[rec.owners.Count - 1];
            c.households++; c.people += o.size;
            c.ranks[Mathf.Clamp(o.rank, 0, 2)]++;
            if (o.tenure == 1) c.renters++; else if (o.tenure == 2) c.council++;
            if (o.gen == 1 && o.from >= y - 25 && o.from > rec.built) c.newcomers++;
            c.trades.TryGetValue(o.trade, out int n); c.trades[o.trade] = n + 1;
            var ls = Lineages(rec); var lin = ls[ls.Count - 1];
            if (lin.gens >= 2) lines.Add(new KeyValuePair<int, string>(lin.from, "The " + lin.name + "s: in their " + rec.type.ToLowerInvariant() + " since " + lin.from + ", " + lin.gens + " generations (" + lin.trades + ")"));
        });
        lines.Sort((a, b) => a.Key.CompareTo(b.Key));
        for (int i = 0; i < lines.Count && i < 8; i++) c.oldest.Add(lines[i].Value);
        return c;
    }
}
