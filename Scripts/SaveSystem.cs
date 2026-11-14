using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Save and load the whole city: roads, zones and buildings, services, money, loans, time.
/// F5 = save, F9 = load (the Save / Load buttons do the same). The city also autosaves.
/// A save is checked before anything is touched, and if applying it fails the city is put back as it was.
/// </summary>
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance;

    /// <summary>Version 1: original saves. Version 2 adds per-zone tax rates and difficulty.</summary>
    public const int CurrentVersion = 5;      // 3: roads can be bridges; 4: game mode and era; 5: building events, site ledger, public-building records

    [System.Serializable] public class RoadSave { public Vector3 a, c, b; public bool bridge, cobbled; public int surface, era, year; }   // era: a bridge's style era + 1 (0 = unknown)
    [System.Serializable] public class ZoneSave { public int x, y, zone, level, seed, style; public BuildingRecord record; public float ox, oz, rot; }
    [System.Serializable] public class PlantSave { public int kind, variant; public Vector3 a, b; public float h; }
    [System.Serializable] public class ServiceSave { public int kind; public Vector3 pos; public BuildingRecord record; }
    [System.Serializable]
    public class SaveData
    {
        public int version = 1;   // missing in a file = 1, so old saves keep loading
        public int seed;
        public bool disasters = true;
        public float money, roadMeters, loan, taxRate, hour, taxR, taxC, taxI;
        public int day, milestone, difficulty = 1;
        public Chronicle.Entry[] chronicle;      // version 2: the town chronicle
        public int chronicleYear = 1, chronicleFirsts;
        public int mode, era, eraStartDay;       // version 4 (older saves: sandbox)
        public int land;                         // owned map tiles (0 = all, as in older saves)
        public float[] materials;                // stores of building materials (1,000 Years)
        public int history;                      // dated events that have happened
        public int laws;                         // laws in force
        public int charters;                     // charters granted
        public int year;                         // version 5: the calendar year when saved (for checks and the load list)
        public SiteLedger.SiteSave[] sites;      // version 5: what stood on each site before
        public int[] decisions;                  // the turning points chosen (option + 1)
        public int railwayYear; public bool railwayAnnounced;
        public RoadSave[] roads;
        public ZoneSave[] zones;
        public ServiceSave[] services;
        public PlantSave[] plants;              // trees and hedges planted by hand
    }

    static string PathFor(string name) { return Path.Combine(Application.persistentDataPath, name + ".json"); }
    public static bool HasSave { get { return File.Exists(PathFor("city")); } }

    float autoTimer;
    static string pendingName = "city";     // which save to open after the map of that save has been rebuilt

    void Awake() { Instance = this; }

    void Start()
    {
        if (GameState.pendingLoad) StartCoroutine(LoadSoon());
        // development shortcut: load.txt names a save to open a few seconds in (for testing broken saves)
        else if (DevSettings.Has("load.txt")) StartCoroutine(DevLoad(DevSettings.Text("load.txt")));
        // development shortcut: saveas.txt saves under that name 25 seconds in
        if (DevSettings.Has("saveas.txt"))
        {
            var sp = DevSettings.Text("saveas.txt").Trim().Split(' ');
            StartCoroutine(DevSave(sp[0], sp.Length > 1 && float.TryParse(sp[1], out float sec) ? sec : 25f));
        }
    }

    System.Collections.IEnumerator DevSave(string name, float wait)
    {
        yield return new WaitForSecondsRealtime(wait);
        Save(name);
        Debug.Log("[save] saved " + name);
    }

    System.Collections.IEnumerator DevLoad(string name)
    {
        yield return new WaitForSecondsRealtime(6f);
        Load(name);
    }

    System.Collections.IEnumerator LoadSoon()
    {
        for (int i = 0; i < 4; i++) yield return null;   // wait until the new map's systems exist
        GameState.pendingLoad = false;
        string n = pendingName; pendingName = "city";
        Load(n);
    }

    public static int PeekSeed()
    {
        try { var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor("city"))); return d != null ? d.seed : 0; }
        catch { return 0; }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.f5Key.wasPressedThisFrame) Save("city");
            if (kb.f9Key.wasPressedThisFrame) Load("city");
        }
        autoTimer += Time.unscaledDeltaTime;
        if (autoTimer > 90f && !GameState.demo)
        {
            autoTimer = 0f;
            Save("autosave", true);
        }
    }

    /// <summary>The current city as save data (used for saving and as the undo copy while loading).</summary>
    SaveData Capture()
    {
        var d = new SaveData
        {
            version = CurrentVersion,
            seed = GameState.seed, disasters = GameState.disasters, money = GameState.money, roadMeters = GameState.roadMeters, loan = GameState.loan, taxRate = GameState.taxRate,
            taxR = GameState.taxR, taxC = GameState.taxC, taxI = GameState.taxI, difficulty = GameState.difficulty,
            hour = DayNight.Hour, day = GameState.day, milestone = GameState.milestone,
            roads = RoadTool.Instance.ExportRoads(), zones = ZoneSystem.Instance.ExportZones()
        };
        var sv = new List<ServiceSave>();
        foreach (var s in GameState.services) sv.Add(new ServiceSave { kind = (int)s.kind, pos = s.pos, record = s.record });
        d.services = sv.ToArray();
        d.plants = PlantTool.Export();
        d.chronicle = Chronicle.entries.ToArray();
        d.chronicleYear = Chronicle.year;
        d.chronicleFirsts = Chronicle.firsts;
        d.mode = GameState.mode; d.era = Eras.Current; d.eraStartDay = Eras.StartDay; d.land = Land.Owned;
        d.materials = (float[])Materials.stock.Clone();
        d.history = History.Done;
        d.laws = Laws.Active;
        d.charters = Charters.Chosen;
        d.year = Eras.Year;
        d.sites = SiteLedger.Export();
        d.decisions = (int[])Decisions.Chosen.Clone(); d.railwayYear = Decisions.RailwayYear; d.railwayAnnounced = Decisions.RailwayAnnounced;
        return d;
    }

    public void Save(string name, bool quiet = false)
    {
        if (RoadTool.Instance == null || ZoneSystem.Instance == null) return;
        try
        {
            string path = PathFor(name), tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Capture()));      // write first, so a crash can't leave a half-written save
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            if (!quiet) GameState.Toast("City saved");
        }
        catch (System.Exception e) { GameState.Toast("Could not save: " + e.Message); }
    }

    // ---------- checking a save before it is used ----------
    static bool Finite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }
    static bool Finite(Vector3 v) { return Finite(v.x) && Finite(v.y) && Finite(v.z) && Mathf.Abs(v.x) < 5000f && Mathf.Abs(v.y) < 5000f && Mathf.Abs(v.z) < 5000f; }

    /// <summary>Returns null when the save is usable, otherwise a short reason for the player.</summary>
    static string Check(SaveData d)
    {
        if (d.version < 1) return "it has no valid version number";
        if (d.version > CurrentVersion) return "it was saved by a newer version of the game";
        if (!Finite(d.money) || !Finite(d.roadMeters) || !Finite(d.loan) || !Finite(d.taxRate) || !Finite(d.hour) || !Finite(d.taxR) || !Finite(d.taxC) || !Finite(d.taxI)) return "it contains invalid numbers";
        if (d.hour < 0f || d.hour > 24f) return "the time of day is out of range";
        if (d.day < 0 || d.day > 10000000 || d.milestone < 0 || d.milestone > 10) return "the date or milestone is out of range";
        if (d.roadMeters < 0f || d.loan < 0f || d.loan > 10000000f) return "money or road values are out of range";
        if (d.roads != null)
        {
            if (d.roads.Length > 6000) return "it has too many roads";
            foreach (var r in d.roads) if (r == null || !Finite(r.a) || !Finite(r.b) || !Finite(r.c)) return "a road has invalid coordinates";
        }
        if (d.zones != null)
        {
            if (d.zones.Length > 30000) return "it has too many zones";
            foreach (var z in d.zones)
            {
                if (z == null) return "a zone entry is empty";
                if (z.level < 0 || z.level > 3) return "a building level is out of range";
                var t = (Tool)z.zone;
                if (!(t == Tool.Residential || t == Tool.Commercial || t == Tool.Industrial || t == Tool.Farm)) return "a zone has an unknown type";
                if (Mathf.Abs(z.x) > 1000 || Mathf.Abs(z.y) > 1000) return "a zone is outside the map";
            }
        }
        if (d.services != null)
        {
            if (d.services.Length > 3000) return "it has too many services";
            foreach (var s in d.services)
            {
                if (s == null || !Finite(s.pos)) return "a service has an invalid position";
                if (!System.Enum.IsDefined(typeof(Tool), s.kind) || !GameState.IsService((Tool)s.kind)) return "a service has an unknown type";
            }
        }
        if (d.chronicle != null)
        {
            if (d.chronicle.Length > Chronicle.MaxEntries + 50) return "its chronicle is too long";
            foreach (var e in d.chronicle)
                if (e != null && ((e.text != null && e.text.Length > 400) || (e.photo != null && e.photo.Length > 200))) return "a chronicle entry is damaged";
        }
        if (d.chronicleYear < 0 || d.chronicleYear > 100000) return "the chronicle year is out of range";
        if (d.mode < 0 || d.mode > Eras.Mode || d.era < 0 || d.era >= Eras.List.Length) return "its game mode or era is unknown";
        return null;
    }

    /// <summary>Puts a save into the running game. Throws if something goes wrong.</summary>
    void Apply(SaveData d)
    {
        GameState.disasters = d.disasters;
        RoadTool.Instance.ImportRoads(d.roads);
        ZoneSystem.Instance.ImportZones(d.zones);
        ServiceSystem.Instance.Restore(d.services);
        PlantTool.Import(d.plants);
        GameState.money = d.money;
        GameState.roadMeters = d.roadMeters;
        GameState.loan = d.loan;
        GameState.taxRate = d.taxRate <= 0f ? 9f : Mathf.Clamp(d.taxRate, 4f, 20f);
        GameState.taxR = d.taxR <= 0f ? GameState.taxRate : Mathf.Clamp(d.taxR, 4f, 20f);
        GameState.taxC = d.taxC <= 0f ? GameState.taxRate : Mathf.Clamp(d.taxC, 4f, 20f);
        GameState.taxI = d.taxI <= 0f ? GameState.taxRate : Mathf.Clamp(d.taxI, 4f, 20f);
        GameState.difficulty = Mathf.Clamp(d.difficulty, 0, 2);
        GameState.day = d.day;
        GameState.milestone = d.milestone;
        DayNight.Hour = d.hour;
        Chronicle.Restore(d.chronicle, d.chronicleYear, d.chronicleFirsts);
        GameState.mode = d.mode == 1 ? 0 : d.mode;      // a finished challenge carries on as a sandbox
        Eras.Current = d.era; Eras.StartDay = d.eraStartDay;
        Land.Owned = d.land;
        Materials.Clear();
        History.Done = d.history;
        Laws.Active = d.laws;
        Charters.Chosen = d.charters; Charters.Choosing = false;
        SiteLedger.Import(d.sites);
        Decisions.Reset();
        if (d.decisions != null) for (int i = 0; i < d.decisions.Length && i < Decisions.Chosen.Length; i++) Decisions.Chosen[i] = d.decisions[i];
        Decisions.RailwayYear = d.railwayYear; Decisions.RailwayAnnounced = d.railwayAnnounced;
        // older saves already past 1840 had their railway on the old fixed date
        if (d.decisions == null && Eras.On) { Decisions.SkipBefore = Eras.Year; if (Eras.Year >= 1840) { Decisions.RailwayYear = 1840; Decisions.RailwayAnnounced = true; } }
        if (d.materials != null) for (int i = 0; i < Materials.Count && i < d.materials.Length; i++) Materials.stock[i] = Mathf.Clamp(d.materials[i], 0f, 400f);
    }

    public void Load(string name)
    {
        string p = PathFor(name);
        if (!File.Exists(p)) { GameState.Toast("No saved city yet (F5 saves)"); return; }
        SaveData d;
        try
        {
            string json = File.ReadAllText(p);
            if (string.IsNullOrWhiteSpace(json)) { GameState.Toast("Could not load: the save file is empty"); return; }
            d = JsonUtility.FromJson<SaveData>(json);
        }
        catch (System.Exception) { GameState.Toast("Could not load: the save file is damaged"); return; }
        if (d == null) { GameState.Toast("Could not load: the save file is damaged"); return; }

        string problem = Check(d);
        if (problem != null) { GameState.Toast("Could not load this save: " + problem + ". Your current city is untouched."); return; }

        if (d.seed != GameState.seed)
        {
            // the save belongs to another map: rebuild that map first, then load (checked above, so it can't fail on a bad file)
            GameState.seed = d.seed; GameState.mode = d.mode == Eras.Mode ? Eras.Mode : 0; GameState.pendingLoad = true; GameState.skipMenu = true;
            pendingName = name;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            return;
        }
        if (RoadTool.Instance == null || ZoneSystem.Instance == null || ServiceSystem.Instance == null) { GameState.Toast("Could not load: the game is still starting"); return; }

        SaveData before = Capture();      // so a failure half-way can be undone
        try
        {
            Apply(d);
            GameState.Toast("City loaded");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Load failed, restoring the previous city: " + e);
            try { Apply(before); } catch (System.Exception e2) { Debug.LogError("Could not restore the previous city: " + e2); }
            GameState.Toast("Could not load this save, so your city was left as it was");
        }
    }
}
