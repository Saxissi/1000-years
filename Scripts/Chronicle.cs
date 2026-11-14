using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// The Town Chronicle: a short, warm record of things that really happened in this town — its founding,
/// milestones, new civic buildings, firsts (the first pub, the first brewery, the first bus), seasons,
/// fires, floods and power cuts. Entries are only written from events the game has verified, and a
/// postcard taken in photo mode is attached to the latest entry. It is saved with the city.
/// </summary>
public class Chronicle : MonoBehaviour
{
    public enum Kind { Founding, Milestone, Civic, First, Season, Fire, Flood, Power, Postcard, Challenge }

    [System.Serializable]
    public class Entry
    {
        public int id, day, year, season, kind;
        public string text;
        public string photo;      // file name of a postcard in the Pictures folder, or empty
    }

    public const int MaxEntries = 300;
    public static readonly List<Entry> entries = new List<Entry>();
    public static int year = 1;            // counts springs
    public static int firsts;              // bit flags so each "first" is told only once
    public static int unread;
    static int nextId = 1;

    // bits in 'firsts'
    const int FirstRoad = 1 << 0, FirstHomes = 1 << 1, BusesRunning = 1 << 2, ChallengeEnd = 1 << 3, FirstShopBase = 8, FirstIndustryBase = 16;

    public static string PostcardFolder
    {
        get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures), "City Builder postcards"); }
    }

    /// <summary>Adds an entry for today. Returns its id (so an undo can take it back), or 0 if nothing was added.</summary>
    public static int Add(Kind kind, string text)
    {
        if (GameState.demo || GameState.menuOpen || string.IsNullOrEmpty(text)) return 0;
        // the same story twice in a row on the same day is noise
        if (entries.Count > 0)
        {
            var last = entries[entries.Count - 1];
            if (last.text == text && last.day == GameState.day) return 0;
        }
        var e = new Entry { id = nextId++, day = GameState.day, year = Eras.On ? Eras.Year : year, season = GameState.season, kind = (int)kind, text = text, photo = "" };
        entries.Add(e);
        if (entries.Count > MaxEntries) entries.RemoveAt(0);
        unread++;
        return e.id;
    }

    public const int FirstFloodDefence = 1 << 5, FirstCrossingClosed = 1 << 6, FirstFestival = 1 << 26;   // festivals use bits 26..29

    /// <summary>Adds an entry only the first time something happens (saved with the chronicle).</summary>
    public static int AddFirst(int bit, Kind kind, string text)
    {
        if ((firsts & bit) != 0) return 0;
        int id = Add(kind, text);
        if (id != 0) firsts |= bit;
        return id;
    }

    /// <summary>Takes an entry back (when the player undoes what it describes).</summary>
    public static void Remove(int id)
    {
        if (id == 0) return;
        for (int i = entries.Count - 1; i >= 0; i--)
            if (entries[i].id == id) { entries.RemoveAt(i); if (unread > 0) unread--; return; }
    }

    /// <summary>A postcard was saved: attach it to a recent entry without a picture, or record the postcard itself.</summary>
    public static void AttachPostcard(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            if (GameState.day - e.day > 12) break;
            if (string.IsNullOrEmpty(e.photo) && e.kind != (int)Kind.Postcard) { e.photo = fileName; return; }
        }
        int id = Add(Kind.Postcard, "A postcard of " + Town.Name + " was sent to friends far away.");
        if (id != 0) entries[entries.Count - 1].photo = fileName;
    }

    public static void Clear()
    {
        entries.Clear(); year = 1; firsts = 0; unread = 0; nextId = 1;
    }

    /// <summary>Puts back a saved chronicle (already checked by the save system).</summary>
    public static void Restore(Entry[] saved, int savedYear, int savedFirsts)
    {
        entries.Clear();
        nextId = 1;
        if (saved != null)
            foreach (var e in saved)
            {
                if (e == null || string.IsNullOrEmpty(e.text)) continue;
                e.photo = string.IsNullOrEmpty(e.photo) ? "" : Path.GetFileName(e.photo);   // only ever a file name
                entries.Add(e);
                nextId = Mathf.Max(nextId, e.id + 1);
            }
        year = Mathf.Max(1, savedYear);
        firsts = savedFirsts;
        unread = 0;
        // an older save has no chronicle: whatever the town already has must not be told as new "firsts"
        absorbChecks = saved == null ? 2 : 0;
    }

    static int absorbChecks;

    // ---------- watching for "firsts" and seasons ----------
    float timer;
    int lastSeason = -1;
    static readonly string[] FirstShop =
    {
        "The first supermarket opened, and the whole street came to look at the shelves.",
        "The first pub opened its doors, and the first pint was poured that evening.",
        "The first café opened. Tables appeared on the pavement the very next morning.",
        "The first bakery opened. The smell of fresh bread reached the end of the street.",
        "The first petrol station opened, with chargers for electric cars as well.",
        "The first little shop opened on the high street.",
        "The first offices opened, bringing desk jobs to town."
    };
    static readonly string[] FirstIndustry =
    {
        "The first food works opened, making food for the town's shops.",
        "The first brewery opened, so the pubs can now buy local drinks.",
        "The first bakery works opened, supplying the cafés and bakeries.",
        "The first factory opened, making goods for the town's shops.",
        "The first fuel depot opened to supply the petrol stations."
    };

    void Update()
    {
        if (GameState.menuOpen || GameState.demo) return;
        // seasons: one entry each time the season turns (a new year starts every spring)
        if (lastSeason < 0) lastSeason = GameState.season;
        if (GameState.season != lastSeason)
        {
            if (GameState.season == 0) year++;
            lastSeason = GameState.season;
            if (GameState.population > 0)
                Add(Kind.Season, SeasonLine(GameState.season));
        }

        timer += Time.unscaledDeltaTime;
        if (timer < 2f) return;
        timer = 0f;
        if (absorbChecks > 0)
        {
            // wait until the zone system has counted the loaded town, then mark what exists as already told
            if (--absorbChecks > 0) return;
            if (GameState.roadMeters > 1f) firsts |= FirstRoad;
            if (GameState.population > 0) firsts |= FirstHomes;
            for (int k = 0; k < FirstShop.Length; k++) if (Goods.shopCount[k] > 0) firsts |= 1 << (FirstShopBase + k);
            for (int g = 0; g < Goods.N; g++) if (Goods.industryCount[g] > 0) firsts |= 1 << (FirstIndustryBase + g);
            int stops = 0;
            foreach (var s in GameState.services) if (s.kind == Tool.BusStop) stops++;
            if (stops >= 2) firsts |= BusesRunning;
            return;
        }
        if ((firsts & FirstRoad) == 0 && GameState.roadMeters > 1f) { firsts |= FirstRoad; Add(Kind.Founding, "The first road of " + Town.Name + " was laid. This is where the town begins."); }
        if ((firsts & FirstHomes) == 0 && GameState.population > 0) { firsts |= FirstHomes; Add(Kind.Founding, "The first families moved in. " + Town.Name + " has residents."); }
        for (int k = 0; k < FirstShop.Length; k++)
        {
            int bit = 1 << (FirstShopBase + k);
            if ((firsts & bit) == 0 && Goods.shopCount[k] > 0) { firsts |= bit; Add(Kind.First, FirstShop[k]); }
        }
        for (int g = 0; g < Goods.N; g++)
        {
            int bit = 1 << (FirstIndustryBase + g);
            if ((firsts & bit) == 0 && Goods.industryCount[g] > 0) { firsts |= bit; Add(Kind.First, FirstIndustry[g]); }
        }
        if ((firsts & BusesRunning) == 0)
        {
            int stops = 0;
            foreach (var s in GameState.services) if (s.kind == Tool.BusStop) stops++;
            if (stops >= 2) { firsts |= BusesRunning; Add(Kind.First, "The first town bus set off on its round, stopping at " + stops + " stops."); }
        }
        if ((firsts & ChallengeEnd) == 0 && GameState.mode == 1 && GameState.challengeDone)
        {
            firsts |= ChallengeEnd;
            Add(Kind.Challenge, "The twenty minutes were up. " + Town.Name + " finished with " + GameState.population.ToString("N0") + " residents and a score of " + Mathf.RoundToInt(GameState.finalScore).ToString("N0") + ".");
        }
    }

    static string SeasonLine(int s)
    {
        int pop = GameState.population;
        switch (s)
        {
            case 0: return "Spring of year " + year + ". " + pop.ToString("N0") + " people live in " + Town.Name + " as the trees come into leaf.";
            case 1: return "Summer came to " + Town.Name + ", now home to " + pop.ToString("N0") + " people.";
            case 2: return "Autumn turned the trees of " + Town.Name + " gold.";
            default: return "Winter arrived in " + Town.Name + ", and snow may soon settle on the rooftops.";
        }
    }

    public static string Stamp(Entry e)
    {
        if (e.year >= 1000) return e.year + " · " + Seasons.Names[Mathf.Clamp(e.season, 0, 3)];     // the 500 Years calendar
        return "Year " + e.year + " · " + Seasons.Names[Mathf.Clamp(e.season, 0, 3)] + " · day " + e.day;
    }
}
