using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cream, rounded city-builder interface: a status bar on top, advisor cards on the left,
/// a category toolbar with a sub-palette at the bottom, and speed controls.
/// </summary>
public class GameUI : MonoBehaviour
{
    // ---------- layout (virtual pixels, scaled by Scale) ----------
    static float Scale { get { return Mathf.Clamp(Screen.height / 900f, 0.8f, 1.7f) * GameState.uiScale; } }
    static float VW { get { return Screen.width / Scale; } }
    static float VH { get { return Screen.height / Scale; } }

    static readonly List<Rect> blockers = new List<Rect>();

    /// <summary>True when the screen position (pixels, origin top-left) is over interface.</summary>
    public static bool Blocks(Vector2 screenTopLeft)
    {
        Vector2 p = screenTopLeft / Scale;
        for (int i = 0; i < blockers.Count; i++) if (blockers[i].Contains(p)) return true;
        if (Time.frameCount - extraFrame <= 2) for (int i = 0; i < extra.Count; i++) if (extra[i].Contains(p)) return true;
        return false;
    }

    /// <summary>The interface scale, for panels drawn by other scripts in the same virtual pixels.</summary>
    public static float UiScale { get { return Scale; } }
    static readonly List<Rect> extra = new List<Rect>();
    static int extraFrame = -10;
    /// <summary>Panels drawn by other scripts register here so clicks on them don't reach the map.</summary>
    public static void Block(Rect r)
    {
        if (Time.frameCount != extraFrame) { extra.Clear(); extraFrame = Time.frameCount; }
        extra.Add(r);
    }

    // ---------- tools / categories ----------
    static readonly string[] CatNames = { "Roads", "Zones", "Utilities", "Services", "River", "Landmarks", "Materials", "Land", "Bulldoze" };
    static readonly Tool[][] CatTools =
    {
        new[] { Tool.Road, Tool.BusStop },
        new[] { Tool.Residential, Tool.Commercial, Tool.Industrial, Tool.Farm, Tool.Place },
        new[] { Tool.Power, Tool.WindPower, Tool.SolarPower, Tool.Water, Tool.WaterPump, Tool.Sewage, Tool.Recycling },
        new[] { Tool.Police, Tool.Fire, Tool.Health, Tool.School, Tool.HighSchool, Tool.Library, Tool.Park, Tool.Sports, Tool.TownHall },
        new[] { Tool.Bridge, Tool.Pump, Tool.Mill, Tool.Market, Tool.Wharf, Tool.Embankment },
        new[] { Tool.Manor, Tool.Castle, Tool.Cathedral, Tool.MarketHall, Tool.ClockTower, Tool.Station, Tool.Museum },
        new[] { Tool.Woodcutter, Tool.ReedBed, Tool.ClayPit, Tool.Quarry, Tool.Kiln, Tool.Brickworks, Tool.Glassworks, Tool.Foundry, Tool.CementWorks },
        new[] { Tool.Land, Tool.Trees, Tool.Hedge, Tool.Move },
        new[] { Tool.Bulldoze, Tool.Renovate }
    };
    static readonly Color[] CatColours =
    {
        new Color(0.55f, 0.55f, 0.6f), new Color(0.35f, 0.75f, 0.4f), new Color(0.95f, 0.75f, 0.2f),
        new Color(0.35f, 0.5f, 0.95f), new Color(0.25f, 0.6f, 0.75f), new Color(0.75f, 0.6f, 0.3f), new Color(0.6f, 0.45f, 0.3f), new Color(0.55f, 0.75f, 0.4f), new Color(0.9f, 0.35f, 0.3f)
    };

    static int CatOf(Tool t)
    {
        for (int c = 0; c < CatTools.Length; c++)
            foreach (var x in CatTools[c]) if (x == t) return c;
        return -1;
    }

    public static string LabelOf(Tool t) { return ToolLabel(t); }

    static string ToolLabel(Tool t)
    {
        switch (t)
        {
            case Tool.Residential: return "Housing";
            case Tool.Commercial: return "Shops";
            case Tool.Industrial: return "Industry";
            case Tool.Power: return "Power";
            case Tool.Water: return "Water";
            case Tool.Police: return "Police";
            case Tool.Fire: return "Fire";
            case Tool.Health: return "Clinic";
            case Tool.School: return "School";
            case Tool.Park: return "Park";
            case Tool.Pump: return "Flood pump";
            case Tool.Farm: return "Farmland";
            case Tool.Road: return "Road";
            case Tool.BusStop: return "Bus stop";
            case Tool.Bridge: return "Bridge";
            case Tool.Mill: return "Watermill";
            case Tool.Wharf: return ServiceSystem.Get(Tool.Wharf).name;
            case Tool.Museum: return "Museum";
            case Tool.Embankment: return ServiceSystem.Get(Tool.Embankment).name;
            case Tool.MarketHall: return "Market hall";
            case Tool.Castle: return "Castle";
            case Tool.Manor: return "Manor house";
            case Tool.Station: return "Station";
            case Tool.Land: return "Buy land";
            case Tool.Trees: return "Plant trees";
            case Tool.Hedge: return "Hedge";
            case Tool.Move: return "Move";
            case Tool.Place: return "Place building";
            case Tool.Renovate: return "Renovate";
            case Tool.Woodcutter: return "Woodcutter";
            case Tool.ReedBed: return "Reed bed";
            case Tool.ClayPit: return "Clay pit";
            case Tool.Quarry: return "Quarry";
            case Tool.Kiln: return "Kiln";
            case Tool.Brickworks: return "Brickworks";
            case Tool.Glassworks: return "Glassworks";
            case Tool.Foundry: return "Foundry";
            case Tool.CementWorks: return "Cement";
            case Tool.Cathedral: return "Cathedral";
            case Tool.ClockTower: return "Clock tower";
            case Tool.Market: return "Market";
            case Tool.HighSchool: return "High school";
            case Tool.Library: return "Library";
            case Tool.Sports: return "Sports";
            case Tool.TownHall: return "Town hall";
            case Tool.WindPower: return "Wind";
            case Tool.SolarPower: return "Solar";
            case Tool.WaterPump: return "Waterworks";
            case Tool.Sewage: return "Sewage";
            case Tool.Recycling: return "Recycling";
            default: return "Bulldoze";
        }
    }

    static Color ToolColour(Tool t)
    {
        switch (t)
        {
            case Tool.Residential: return GameState.colorBlind ? new Color(0.00f, 0.45f, 0.70f) : new Color(0.35f, 0.8f, 0.4f);
            case Tool.Commercial: return GameState.colorBlind ? new Color(0.90f, 0.62f, 0.00f) : new Color(0.35f, 0.6f, 1f);
            case Tool.Industrial: return GameState.colorBlind ? new Color(0.80f, 0.47f, 0.65f) : new Color(1f, 0.82f, 0.3f);
            case Tool.Farm: return new Color(0.80f, 0.64f, 0.30f);
            default: return GameState.IsService(t) ? ServiceSystem.Get(t).color : new Color(0.7f, 0.7f, 0.75f);
        }
    }

    /// <summary>Select a tool, or unselect it if it is already active.</summary>
    static void Toggle(Tool t)
    {
        if (!Eras.Unlocked(t)) { int a = Eras.ArrivesIn(t); GameState.Toast(ToolLabel(t) + " arrives in the " + (a >= 0 ? Eras.List[a].name.ToLowerInvariant() + " era (" + Eras.List[a].start + ")" : "future")); return; }
        if (GameState.tool == t) Back();
        else GameState.tool = t;
    }

    /// <summary>Step back: cancel a half-drawn road first, otherwise drop the tool.</summary>
    static void Back()
    {
        if (GameState.roadDrawing) GameState.cancelRequest = true;
        else GameState.tool = Tool.None;
    }

    // ---------- styles ----------
    Texture2D texPanel, texBtn, texBtnHover, texBtnActive, texBar;
    GUIStyle panel, btn, btnActive, big, cap, label, cardTitle, cardBody, toast, hint;
    float advisorTimer = 99f;
    bool showBudget, showOptions, showGoods, showChronicle, showLaws, showTown;
    int townTab; float townCountedAt = -99f; Households.Census census; Vector2 townScroll;
    readonly System.Collections.Generic.List<KeyValuePair<Vector3, string>> heritageRows = new System.Collections.Generic.List<KeyValuePair<Vector3, string>>();
    readonly int[] gradeCount = new int[4]; float tourismNow;
    bool inspecting; Vector3 inspectAt;
    GameState.Service inspectService;      // set when the inspector shows a public building

    Vector2 inspectScroll;

    /// <summary>The colour of a timeline line, by what happened.</summary>
    static Color EventColour(string kind)
    {
        switch (kind)
        {
            case "built": return new Color(0.20f, 0.36f, 0.20f);
            case "rebuilt": case "renovated": case "restored": return new Color(0.45f, 0.22f, 0.10f);
            case "repaired": case "extended": return new Color(0.18f, 0.32f, 0.45f);
            case "damaged": case "emptied": case "decay": return new Color(0.58f, 0.14f, 0.12f);
            case "converted": return new Color(0.40f, 0.28f, 0.48f);
            default: return new Color(0.32f, 0.30f, 0.28f);
        }
    }

    bool InspectAct(float x, float y, float w, string name, string tip, string problem)
    {
        GUI.enabled = problem == "";
        bool hit = GUI.Button(new Rect(x, y, w, 28), new GUIContent(name, problem == "" ? tip : problem), btn);
        GUI.enabled = true;
        return hit;
    }

    /// <summary>The building inspector: what the building is, its story, and what can be done with it.</summary>
    void DrawInspector(float vw)
    {
        if (!inspecting || ZoneSystem.Instance == null) return;
        bool service = inspectService != null;
        if (service && !GameState.services.Contains(inspectService)) { inspecting = false; inspectService = null; return; }
        var rec = service ? inspectService.record : ZoneSystem.Instance.RecordAt(inspectAt, out _, out _);
        if (rec == null) { inspecting = false; return; }
        var past = service ? SiteLedger.At(SiteLedger.CellOf(inspectService.pos)) : ZoneSystem.Instance.PastAt(inspectAt);

        const float W = 400f, pad = 16f;
        float vh = Screen.height / Mathf.Max(0.01f, GUI.matrix.m11);
        var small = new GUIStyle(label) { fontSize = 13, wordWrap = true, alignment = TextAnchor.UpperLeft };
        var bold = new GUIStyle(small) { fontStyle = FontStyle.Bold };
        var dim = new GUIStyle(cap) { alignment = TextAnchor.UpperLeft, fontSize = 12, wordWrap = true };
        var yearStyle = new GUIStyle(bold) { fontSize = 12, wordWrap = false };
        float tw = W - 2 * pad;

        // the summary
        var lines = new System.Collections.Generic.List<string>();
        string origin = BuildingRecord.StyleName(rec.OriginEra), now = BuildingRecord.StyleName(rec.era);
        lines.Add(rec.built > 0 ? "Built " + rec.built + " in the " + origin.ToLowerInvariant() + " style" + (rec.Age > 0 ? " · " + rec.Age + " years old" : "") : "Year built unknown");
        int lastRebuild = 0; string rebuildKind = "";
        foreach (var e in rec.events) if (e.kind == "rebuilt" || e.kind == "renovated" || e.kind == "restored") { lastRebuild = e.year; rebuildKind = e.kind; }
        if (rec.core > 0 && rec.core - 1 < rec.era) lines.Add("Now: a " + now.ToLowerInvariant() + " front (" + lastRebuild + "); the " + BuildingRecord.StyleName(rec.core - 1).ToLowerInvariant() + " house survives behind it");
        else if (lastRebuild > 0) lines.Add("Now: " + now.ToLowerInvariant() + " style, " + rebuildKind + " " + lastRebuild);
        else lines.Add("Unaltered " + now.ToLowerInvariant() + " building");
        lines.Add("Use: " + rec.purpose + (rec.purpose != rec.original ? " (built as " + rec.original.ToLowerInvariant() + ")" : "") + (rec.extensions > 0 ? " · enlarged " + rec.extensions + "×" : ""));
        if (rec.OwnerNow.Length > 0 && !service)
        {
            ZoneSystem.Instance.RecordAt(inspectAt, out int lvl, out Tool zn);
            Households.Ensure(rec, zn, lvl);
            lines.Add((zn == Tool.Residential ? "Home of " : "Kept by ") + Households.Present(rec, zn));
        }
        var lineages = service ? new System.Collections.Generic.List<Households.Lineage>() : Households.Lineages(rec);
        if (rec.materials.Length > 0) lines.Add("Materials: " + rec.materials);
        if (rec.listed > 0) lines.Add("Listed " + BuildingRecord.Grades[rec.listed] + " · visitors bring in " + Money.Format(rec.TourismIncome) + " a day");
        string sig = rec.Significance(out string sigWhy);
        string sigText = sig + (sigWhy.Length > 0 ? ": " + sigWhy : "");

        // heights
        float hSummary = 0f; foreach (var l in lines) hSummary += small.CalcHeight(new GUIContent(l), tw) + 2f;
        float hSig = dim.CalcHeight(new GUIContent(sigText), tw - 104f) + 4f;
        float hTimeline = 0f; foreach (var e in rec.events) hTimeline += Mathf.Max(17f, dim.CalcHeight(new GUIContent(e.text), tw - 66f)) + 2f;
        float hFam = 0f;
        if (lineages.Count > 0) { hFam = 24f; foreach (var ln in lineages) hFam += dim.CalcHeight(new GUIContent(LineageLine(ln)), tw - 16f) + 2f; }
        hTimeline += hFam;
        float hPast = 0f;
        if (past.Count > 0) { hPast = 24f; foreach (var pb in past) hPast += dim.CalcHeight(new GUIContent(PastLine(pb)), tw - 16f) + 2f; }
        float hActions = service ? 0f : 70f;
        var titleStyle = new GUIStyle(cardTitle) { fontSize = 16, wordWrap = true };
        float titleH = Mathf.Max(24f, titleStyle.CalcHeight(new GUIContent(rec.type), tw - 150f));
        float head = 12f + titleH + hSummary + 4f + 24f + Mathf.Max(20f, hSig) + 4f + 20f;
        float maxTimeline = Mathf.Max(70f, vh - 200f - head - hActions);
        float showTimeline = Mathf.Min(hTimeline + hPast, maxTimeline);
        float H = head + showTimeline + 6f + hActions + 10f;
        var r = new Rect(vw - W - 16f, Mathf.Clamp(vh - H - 96f, 76f, 150f), W, H);
        GUI.Box(r, "", panel); blockers.Add(r);
        float y = r.y + 10;

        // title and era badge
        GUI.Label(new Rect(r.x + pad, y, tw - 150, titleH), rec.type, titleStyle);
        var badge = new GUIStyle(dim) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false };
        GUI.color = new Color(0.86f, 0.78f, 0.62f); GUI.DrawTexture(new Rect(r.xMax - 140, y + 2, 94, 20), texBar); GUI.color = Color.white;
        GUI.Label(new Rect(r.xMax - 140, y + 2, 94, 20), now, badge);
        if (GUI.Button(new Rect(r.xMax - 40, y, 24, 22), "x", btn)) inspecting = false;
        y += titleH + 8f;
        foreach (var l in lines) { float hh = small.CalcHeight(new GUIContent(l), tw); GUI.Label(new Rect(r.x + pad, y, tw, hh), l, small); y += hh + 2f; }
        y += 4;

        // condition and significance
        GUI.Label(new Rect(r.x + pad, y, 96, 18), "Condition", bold);
        GUI.color = new Color(0.8f, 0.72f, 0.6f); GUI.DrawTexture(new Rect(r.x + pad + 104, y + 6, 180, 7), texBar);
        GUI.color = rec.condition > 60 ? new Color(0.35f, 0.7f, 0.35f) : rec.condition > 30 ? new Color(0.95f, 0.7f, 0.2f) : new Color(0.9f, 0.3f, 0.25f);
        GUI.DrawTexture(new Rect(r.x + pad + 104, y + 6, 1.8f * rec.condition, 7), texBar); GUI.color = Color.white;
        GUI.Label(new Rect(r.x + pad + 292, y, tw - 292, 18), rec.ConditionWord, dim);
        y += 24;
        GUI.Label(new Rect(r.x + pad, y, 100, 18), "Significance", bold);
        GUI.Label(new Rect(r.x + pad + 104, y + 1, tw - 104, hSig), sigText, dim);
        y += Mathf.Max(20f, hSig) + 4;

        // the timeline
        GUI.Label(new Rect(r.x + pad, y, tw, 18), "History", bold); y += 20;
        bool scroll = hTimeline + hPast > showTimeline + 0.5f;
        var view = new Rect(r.x + pad, y, tw, showTimeline);
        var content = new Rect(0, 0, tw - (scroll ? 16f : 0f), hTimeline + hPast);
        inspectScroll = GUI.BeginScrollView(view, inspectScroll, content);
        float ty = 0f;
        foreach (var e in rec.events)
        {
            float hh = Mathf.Max(17f, dim.CalcHeight(new GUIContent(e.text), content.width - 50f));
            GUI.color = EventColour(e.kind); GUI.DrawTexture(new Rect(0, ty + 3, 4, hh - 4), texBar); GUI.color = Color.white;
            GUI.Label(new Rect(9, ty, 42, 17), e.year > 0 ? e.year.ToString() : "", yearStyle);
            GUI.Label(new Rect(52, ty, content.width - 52, hh), e.text, dim);
            ty += hh + 2f;
        }
        if (lineages.Count > 0)
        {
            ty += 6f;
            GUI.Label(new Rect(0, ty, content.width, 18), "Who lived here", bold); ty += 18f;
            foreach (var ln in lineages)
            {
                string t = LineageLine(ln);
                float hh = dim.CalcHeight(new GUIContent(t), content.width - 16f);
                GUI.color = new Color(0.55f, 0.42f, 0.25f); GUI.DrawTexture(new Rect(0, ty + 3, 4, hh - 4), texBar); GUI.color = Color.white;
                GUI.Label(new Rect(9, ty, content.width - 9, hh), t, dim); ty += hh + 2f;
            }
        }
        if (past.Count > 0)
        {
            ty += 6f;
            GUI.Label(new Rect(0, ty, content.width, 18), "Before it, on this site", bold); ty += 18f;
            foreach (var pb in past)
            {
                string t = PastLine(pb);
                float hh = dim.CalcHeight(new GUIContent(t), content.width - 16f);
                GUI.Label(new Rect(9, ty, content.width - 9, hh), t, dim); ty += hh + 2f;
            }
        }
        GUI.EndScrollView();
        y += showTimeline + 6;
        if (service) return;

        // actions in two rows; greyed out, with the reason as the tooltip, when not possible
        var z = ZoneSystem.Instance; Vector3 at = inspectAt;
        float bw = (tw - 12f) / 4f;
        string ren = z.RenovateProblem(at);
        if (InspectAct(r.x + pad, y, bw, "Repair", "Minor renovation: repair it in its own style (a quarter of the materials).", z.RepairProblem(at))) z.Repair(at);
        if (InspectAct(r.x + pad + (bw + 4) * 1, y, bw, "Refront", "Major renovation: a new front in today's style (half the materials). The old house survives behind it.", ren)) z.Renovate(at, false);
        if (InspectAct(r.x + pad + (bw + 4) * 2, y, bw, "Rebuild", "Pull it down and rebuild it in today's style. Its old look is lost for ever.", ren)) z.Renovate(at, true);
        if (InspectAct(r.x + pad + (bw + 4) * 3, y, bw, "Restore", "Restore its original look, by craftsmen in the old ways (1.5 times the materials).", z.RestoreProblem(at))) z.Restore(at);
        y += 32;
        if (InspectAct(r.x + pad, y, bw, "Convert", "Change its use: a home becomes a shop, or a shop a home. The building and its history stay.", z.ConvertProblem(at))) z.Convert(at);
        if (InspectAct(r.x + pad + (bw + 4), y, bw, "Demolish", "Pull it down. The lot stays zoned and a new building will rise in today's style.", "")) z.Demolish(at);
        if (GUI.tooltip.Length > 0) GUI.Label(new Rect(r.x + pad + (bw + 4) * 2, y - 3, tw - (bw + 4) * 2, 40), GUI.tooltip, dim);
    }

    /// <summary>The Town panel: its households (families, trades, classes) and its heritage (listed and oldest buildings).</summary>
    void DrawTown(Rect r)
    {
        GUI.Box(r, "", panel); blockers.Add(r);
        if (Time.unscaledTime - townCountedAt > 3f) { CountTown(); townCountedAt = Time.unscaledTime; }
        float y = r.y + 10;
        GUI.Label(new Rect(r.x + 16, y, r.width - 200, 22), Town.Name + " in " + Eras.Year, cardTitle);
        if (GUI.Button(new Rect(r.xMax - 186, y, 84, 24), "Families", townTab == 0 ? btnActive : btn)) townTab = 0;
        if (GUI.Button(new Rect(r.xMax - 98, y, 84, 24), "Heritage", townTab == 1 ? btnActive : btn)) townTab = 1;
        y += 32;
        var small = new GUIStyle(label) { fontSize = 13, wordWrap = true, alignment = TextAnchor.UpperLeft };
        var bold = new GUIStyle(small) { fontStyle = FontStyle.Bold };
        var dim = new GUIStyle(cap) { alignment = TextAnchor.UpperLeft, fontSize = 12, wordWrap = true };
        float tw = r.width - 32;
        var rows = new System.Collections.Generic.List<string>();
        var view = new Rect(r.x + 16, y, tw, r.bottom - y - 10);
        if (townTab == 0)
        {
            var c = census;
            if (c == null || c.households == 0) { GUI.Label(view, "No households yet. Zone homes and families will move in.", small); return; }
            int era = Eras.Current;
            var ages = Households.AgeShares[Mathf.Clamp(era, 0, 6)];
            rows.Add("#About " + c.people + " people in " + c.households + " households");
            rows.Add("The river is " + RiverHealth.Word + " (" + Mathf.RoundToInt(RiverHealth.Health) + "/100)" + (RiverHealth.Health < 60f ? ": works on its banks and the town's sewage foul it. Sewage works and reed beds clean it." : ""));
            rows.Add("Children " + Mathf.RoundToInt(ages[0] * 100) + "% · working age " + Mathf.RoundToInt(ages[1] * 100) + "% · elderly " + Mathf.RoundToInt(ages[2] * 100) + "% (typical of the age)");
            rows.Add("Labouring " + Pct(c.ranks[0], c.households) + " · middling " + Pct(c.ranks[1], c.households) + " · gentry and professions " + Pct(c.ranks[2], c.households));
            rows.Add("Owner-occupiers " + Pct(c.households - c.renters - c.council, c.households) + " · renting " + Pct(c.renters, c.households) + (c.council > 0 ? " · council tenants " + Pct(c.council, c.households) : ""));
            rows.Add("Newcomers in the last 25 years: " + c.newcomers + " households");
            rows.Add("#Commonest trades");
            var tl = new System.Collections.Generic.List<KeyValuePair<string, int>>(c.trades);
            tl.Sort((a, b) => b.Value.CompareTo(a.Value));
            string ts = "";
            for (int i = 0; i < tl.Count && i < 8; i++) ts += (i > 0 ? " · " : "") + tl[i].Key + " " + tl[i].Value;
            rows.Add(ts);
            rows.Add("#Old families");
            if (c.oldest.Count == 0) rows.Add("No family has yet passed a house to the next generation.");
            foreach (var s in c.oldest) rows.Add(s);
        }
        else
        {
            rows.Add("#" + (gradeCount[1] + gradeCount[2] + gradeCount[3]) + " listed buildings" + (Eras.Year < 1947 ? " (listing begins in 1947)" : ""));
            rows.Add("Grade I " + gradeCount[3] + " · Grade II* " + gradeCount[2] + " · Grade II " + gradeCount[1] + " · visitors bring in " + Money.Format(tourismNow) + " a day");
            rows.Add("Listed buildings can't be rebuilt or pulled down. Click one below to see it.");
        }
        float h = 0f;
        foreach (var s in rows) h += (s.StartsWith("#") ? 26f : small.CalcHeight(new GUIContent(s), tw - 20f) + 3f);
        if (townTab == 1) h += 26f + heritageRows.Count * 22f;
        townScroll = GUI.BeginScrollView(view, townScroll, new Rect(0, 0, tw - 20, h));
        float yy = 0;
        foreach (var s in rows)
        {
            if (s.StartsWith("#")) { yy += 4; GUI.Label(new Rect(0, yy, tw - 20, 20), s.Substring(1), bold); yy += 22; continue; }
            float hh = small.CalcHeight(new GUIContent(s), tw - 20f);
            GUI.Label(new Rect(0, yy, tw - 20, hh), s, small); yy += hh + 3f;
        }
        if (townTab == 1)
        {
            yy += 4; GUI.Label(new Rect(0, yy, tw - 20, 20), "Listed buildings (highest grade first), then the oldest", bold); yy += 22;
            foreach (var kv in heritageRows)
            {
                if (GUI.Button(new Rect(0, yy, tw - 24, 20), kv.Value, new GUIStyle(dim) { normal = { textColor = new Color(0.25f, 0.2f, 0.15f) }, hover = { textColor = new Color(0.6f, 0.3f, 0.1f) } }))
                {
                    inspectAt = kv.Key; inspecting = true; inspectService = null; inspectScroll = Vector2.zero;
                    var cam = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null; if (cam != null) { cam.focus = kv.Key; if (cam.distance > 120f) cam.distance = 90f; }
                }
                yy += 22;
            }
        }
        GUI.EndScrollView();
    }

    /// <summary>The time-lapse bar: a year slider, play, compare and record. Everything else is hidden.</summary>
    void DrawHistory(float vw, float vh)
    {
        var tl = TimeLapse.Instance;
        int era = Eras.EraOf(tl.year);
        // the caption (stays in the film)
        var cap1 = new Rect(10, 8, 300, 62);
        GUI.Box(cap1, "", panel);
        GUI.Label(new Rect(cap1.x + 14, cap1.y + 4, 280, 32), Town.Name + "  " + tl.year, new GUIStyle(big) { alignment = TextAnchor.MiddleLeft, fontSize = 24 });
        GUI.Label(new Rect(cap1.x + 14, cap1.y + 38, 280, 18), Eras.List[era].name + (tl.year >= tl.Last ? " · today" : ""), new GUIStyle(cap) { alignment = TextAnchor.MiddleLeft, fontSize = 13 });
        if (tl.recording) { GUI.Label(new Rect(cap1.xMax + 10, cap1.y + 20, 200, 20), "● recording", new GUIStyle(cap) { alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.8f, 0.1f, 0.1f) } }); return; }
        float W = Mathf.Min(820f, vw - 40f);
        var r = new Rect((vw - W) / 2f, vh - 118f, W, 104f);
        GUI.Box(r, "", panel); blockers.Add(r); blockers.Add(cap1);
        float y = r.y + 12f;
        GUI.Label(new Rect(r.x + 16, y, 50, 20), tl.First.ToString(), cap);
        GUI.Label(new Rect(r.xMax - 66, y, 50, 20), tl.Last.ToString(), cap);
        float v = GUI.HorizontalSlider(new Rect(r.x + 64, y + 5, W - 140, 20), tl.year, tl.First, tl.Last);
        if (Mathf.RoundToInt(v) != tl.year && !tl.playing) tl.Show(Mathf.RoundToInt(v));
        y += 34f;
        float bx = r.x + 16f, bw = 62f;
        int[] steps = { -100, -10, 10, 100 };
        string[] names = { "−100", "−10", "+10", "+100" };
        for (int i = 0; i < 4; i++) { if (GUI.Button(new Rect(bx, y, bw, 30), names[i], btn) && !tl.playing) tl.Show(tl.year + steps[i]); bx += bw + 4; }
        bx += 8;
        if (GUI.Button(new Rect(bx, y, 84, 30), new GUIContent(tl.playing ? "Pause" : "Play", "Run the years forward"), tl.playing ? btnActive : btn)) tl.Play(false); bx += 88;
        if (GUI.Button(new Rect(bx, y, 92, 30), new GUIContent("Record", "Play from here and save it as a film (.avi) in your Pictures folder"), btn)) tl.Play(true); bx += 96;
        string cmp = tl.year < tl.Last ? "Then → now" : tl.compareYear > 0 ? "Now → " + tl.compareYear : "Then → now";
        GUI.enabled = tl.year < tl.Last || tl.compareYear > 0;
        if (GUI.Button(new Rect(bx, y, 112, 30), new GUIContent(cmp, "Before and after: flip between this year and today"), btn)) tl.Compare(); bx += 116;
        GUI.enabled = true;
        if (GUI.Button(new Rect(r.xMax - 136, y, 120, 30), "Back to " + tl.Last, btnActive)) tl.Close();
        y += 34f;
        string note = Time.unscaledTime < tl.messageUntil ? tl.message : ZoneSystem.Instance.HistoryPending > 0 ? "Raising the town of " + tl.year + "…" : GUI.tooltip.Length > 0 ? GUI.tooltip : "Buildings and streets as they stood in " + tl.year + ", from their records, in the surface and lighting of the age.";
        GUI.Label(new Rect(r.x + 16, y, W - 32, 18), note, new GUIStyle(cap) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip });
    }

    static string Pct(int n, int of) { return (of > 0 ? Mathf.RoundToInt(100f * n / of) : 0) + "%"; }

    void CountTown()
    {
        census = Households.Count();
        heritageRows.Clear();
        for (int i = 0; i < 4; i++) gradeCount[i] = 0;
        tourismNow = 0f;
        if (ZoneSystem.Instance == null) return;
        var all = new System.Collections.Generic.List<KeyValuePair<int, KeyValuePair<Vector3, string>>>();
        ZoneSystem.Instance.EachBuilding((pos, zone, level, rec) =>
        {
            if (zone == Tool.Farm) return;
            gradeCount[Mathf.Clamp(rec.listed, 0, 3)]++;
            tourismNow += rec.TourismIncome;
            if (rec.listed == 0 && rec.Age < 100) return;
            string t = rec.built + "  " + rec.type + (rec.listed > 0 ? " · " + BuildingRecord.Grades[rec.listed] : "") + " · " + rec.ConditionWord.ToLowerInvariant();
            all.Add(new KeyValuePair<int, KeyValuePair<Vector3, string>>(rec.built - rec.listed * 2000, new KeyValuePair<Vector3, string>(pos, t)));
        });
        if (Laws.KeepOldLook) tourismNow *= 1.5f;
        all.Sort((a, b) => a.Key.CompareTo(b.Key));
        for (int i = 0; i < all.Count && i < 40; i++) heritageRows.Add(all[i].Value);
    }

    static string LineageLine(Households.Lineage l)
    {
        string years = l.from + "–" + (l.to > 0 ? l.to.ToString() : "now");
        return years + "  The " + l.name + " family (" + Households.Ranks[Mathf.Clamp(l.rank, 0, 2)] + "): " + l.trades
             + (l.gens > 1 ? " · " + l.gens + " generations" : "") + (l.tenure == 1 && l.landlord.Length > 0 ? " · tenants of " + l.landlord : l.tenure == 2 ? " · council tenants" : "");
    }

    static string PastLine(PastBuilding pb)
    {
        return (pb.built > 0 ? pb.built + "–" : "") + pb.gone + ": " + (pb.type.Length > 0 ? pb.type : "a building") + ", " + pb.why;
    }
    Vector2 lawScroll;

    /// <summary>The factions and the laws of the age: pass or repeal them.</summary>
    void DrawLaws(Rect r)
    {
        GUI.Box(r, "", panel); blockers.Add(r);
        float y = r.y + 10;
        GUI.Label(new Rect(r.x + 16, y, r.width - 32, 22), "Laws of " + Town.Name + " (" + Eras.Year + ")", cardTitle); y += 26;
        var small = new GUIStyle(label) { fontSize = 13 };
        var f = Laws.Factions;
        for (int i = 0; i < 3; i++)
        {
            float s = Laws.Support(i);
            GUI.Label(new Rect(r.x + 16 + i * 160, y, 150, 18), f[i] + "  " + Mathf.RoundToInt(s) + "%", small);
            GUI.color = new Color(0.8f, 0.72f, 0.6f); GUI.DrawTexture(new Rect(r.x + 16 + i * 160, y + 20, 140, 6), texBar);
            GUI.color = s >= 50f ? new Color(0.35f, 0.7f, 0.35f) : new Color(0.9f, 0.35f, 0.25f);
            GUI.DrawTexture(new Rect(r.x + 16 + i * 160, y + 20, 140 * s / 100f, 6), texBar);
            GUI.color = Color.white;
        }
        y += 36;
        var body = new GUIStyle(cardBody) { wordWrap = true };
        var view = new Rect(r.x + 10, y, r.width - 20, r.bottom - y - 10);
        int shown = 0;
        for (int i = 0; i < Laws.List.Length; i++) if (Laws.Available(i) || Laws.On(i)) shown++;
        lawScroll = GUI.BeginScrollView(view, lawScroll, new Rect(0, 0, view.width - 20, shown * 70));
        float yy = 0;
        for (int i = 0; i < Laws.List.Length; i++)
        {
            if (!Laws.Available(i) && !Laws.On(i)) continue;
            var l = Laws.List[i];
            bool on = Laws.On(i);
            GUI.Label(new Rect(6, yy, 300, 18), l.name + (on ? "  (in force)" : ""), new GUIStyle(small) { fontStyle = FontStyle.Bold });
            string who = "";
            for (int k = 0; k < 3; k++) if (l.support[k] != 0) who += (who.Length > 0 ? ", " : "") + f[k] + (l.support[k] > 0 ? " +" : " ") + l.support[k];
            if ((l.from >= 1800) != (Eras.Current >= Eras.Victorian)) who = "";
            string money = l.cost > 0f ? Money.Format(l.cost) + " a day. " : l.cost < 0f ? "Raises " + Money.Format(-l.cost) + " a day. " : "";
            GUI.Label(new Rect(6, yy + 18, view.width - 130, 46), l.text + " " + money + (who.Length > 0 ? "(" + who + ")" : ""), body);
            if (GUI.Button(new Rect(view.width - 116, yy + 10, 92, 30), on ? "Repeal" : "Pass", on ? btnActive : btn)) Laws.Toggle(i);
            yy += 70;
        }
        GUI.EndScrollView();
    }
    Vector2 chronScroll;
    readonly Dictionary<string, Texture2D> postcardThumbs = new Dictionary<string, Texture2D>();

    /// <summary>A small copy of a saved postcard, loaded once when the chronicle shows it.</summary>
    Texture2D Thumb(string file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        if (postcardThumbs.TryGetValue(file, out var t)) return t;
        Texture2D small = null;
        try
        {
            string path = System.IO.Path.Combine(Chronicle.PostcardFolder, System.IO.Path.GetFileName(file));
            if (System.IO.File.Exists(path))
            {
                var full = new Texture2D(2, 2);
                if (full.LoadImage(System.IO.File.ReadAllBytes(path)))
                {
                    // shrink with the GPU so the big postcard doesn't stay in memory
                    var rt = RenderTexture.GetTemporary(240, Mathf.Max(1, 240 * full.height / full.width));
                    Graphics.Blit(full, rt);
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    small = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    small.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); small.Apply();
                    RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                }
                Destroy(full);
            }
        }
        catch { small = null; }
        postcardThumbs[file] = small;      // remembered even when missing, so the disk isn't asked again
        return small;
    }

    /// <summary>The town chronicle: newest first, with postcards where there are any.</summary>
    void DrawChronicle(Rect r)
    {
        GUI.Box(r, "", panel); blockers.Add(r);
        GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 32, 22), "The chronicle of " + Town.Name, cardTitle);
        var list = Chronicle.entries;
        if (list.Count == 0)
        {
            GUI.Label(new Rect(r.x + 16, r.y + 40, r.width - 32, 60), "Nothing has happened yet. Lay a road and the town's story begins here.", cardBody);
            return;
        }
        var stamp = new GUIStyle(cap) { alignment = TextAnchor.UpperLeft, fontSize = 11 };
        var body = new GUIStyle(cardBody) { wordWrap = true };
        float inner = r.width - 44;
        // measure first so the scroll area knows its height
        float total = 0f;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            bool pic = !string.IsNullOrEmpty(list[i].photo);
            float tw = pic ? inner - 132 : inner;
            total += 18 + Mathf.Max(body.CalcHeight(new GUIContent(list[i].text), tw), pic ? 84 : 0) + 12;
        }
        var view = new Rect(r.x + 10, r.y + 38, r.width - 20, r.height - 48);
        chronScroll = GUI.BeginScrollView(view, chronScroll, new Rect(0, 0, inner, total));
        float y = 0f;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var e = list[i];
            bool pic = !string.IsNullOrEmpty(e.photo);
            float tw = pic ? inner - 132 : inner;
            float h = body.CalcHeight(new GUIContent(e.text), tw);
            GUI.Label(new Rect(6, y, inner, 16), Chronicle.Stamp(e), stamp);
            GUI.Label(new Rect(6, y + 18, tw, h), e.text, body);
            if (pic)
            {
                var t = Thumb(e.photo);
                var pr = new Rect(inner - 120, y + 18, 120, 82);
                if (t != null) GUI.DrawTexture(pr, t, ScaleMode.ScaleAndCrop);
                else GUI.Label(pr, "(postcard not found)", stamp);
            }
            y += 18 + Mathf.Max(h, pic ? 84 : 0) + 12;
        }
        GUI.EndScrollView();
    }

    /// <summary>Supply chains: what the town makes, what its shops need, and what it imports.</summary>
    void DrawGoods(Rect r)
    {
        GUI.Box(r, "", panel); blockers.Add(r);
        float y = r.y + 10;
        GUI.Label(new Rect(r.x + 16, y, 340, 22), "Goods and trade (per day)", cardTitle); y += 26;
        var small = new GUIStyle(label) { fontSize = 13 };
        var head = new GUIStyle(small) { fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(r.x + 16, y, 120, 18), "Good", head);
        GUI.Label(new Rect(r.x + 130, y, 70, 18), "made", head);
        GUI.Label(new Rect(r.x + 190, y, 70, 18), "needed", head);
        GUI.Label(new Rect(r.x + 262, y, 100, 18), "local", head);
        y += 20;
        for (int g = 0; g < Goods.N; g++)
        {
            float made = Goods.produced[g], need = Goods.needed[g];
            float local = need <= 0f ? 1f : Mathf.Clamp01(made / need);
            GUI.Label(new Rect(r.x + 16, y, 120, 18), Goods.Names[g], small);
            GUI.Label(new Rect(r.x + 130, y, 60, 18), Fmt(Mathf.RoundToInt(made)), small);
            GUI.Label(new Rect(r.x + 190, y, 60, 18), Fmt(Mathf.RoundToInt(need)), small);
            GUI.color = new Color(0.8f, 0.72f, 0.6f);
            GUI.DrawTexture(new Rect(r.x + 262, y + 5, 90, 8), texBar);
            GUI.color = local > 0.8f ? new Color(0.35f, 0.7f, 0.35f) : local > 0.4f ? new Color(0.95f, 0.7f, 0.2f) : new Color(0.9f, 0.3f, 0.25f);
            GUI.DrawTexture(new Rect(r.x + 262, y + 5, 90 * local, 8), texBar);
            GUI.color = Color.white;
            y += 20;
        }
        y += 6;
        GUI.Label(new Rect(r.x + 16, y, 340, 18), "Imports  -" + Money.Format(Goods.importCost) + "      Exports  +" + Money.Format(Goods.exportIncome), small); y += 24;
        GUI.Label(new Rect(r.x + 16, y, 340, 18), "Shops", head); y += 18;
        string shops = "";
        for (int k = 0; k < Goods.shopCount.Length; k++) if (Goods.shopCount[k] > 0) shops += Goods.ShopNames[k] + " " + Goods.shopCount[k] + "   ";
        GUI.Label(new Rect(r.x + 16, y, 350, 36), shops.Length > 0 ? shops : "none yet", new GUIStyle(small) { wordWrap = true }); y += 40;
        GUI.Label(new Rect(r.x + 16, y, 340, 18), "Industry", head); y += 18;
        string inds = "";
        for (int g = 0; g < Goods.N; g++) if (Goods.industryCount[g] > 0) inds += Goods.Makers[g] + " " + Goods.industryCount[g] + "   ";
        GUI.Label(new Rect(r.x + 16, y, 350, 36), inds.Length > 0 ? inds : "none yet", new GUIStyle(small) { wordWrap = true }); y += 40;
        GUI.Label(new Rect(r.x + 16, y, 350, 40), "New industry makes whatever the shops are shortest of. Farmland grows food.", new GUIStyle(cap) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 12 });
        if (Materials.On) DrawMaterials(r, y + 36);
    }

    /// <summary>What the selected tool does, what it costs and why it can't go where the mouse is.</summary>
    void DrawToolPanel(float vw, float vh, Rect bar)
    {
        Tool t = GameState.tool;
        if (t == Tool.None) return;
        string title = ToolLabel(t), body = ToolHelp(t);
        string problem = GameState.IsService(t) ? ServiceSystem.PlaceStatus : t == Tool.Bridge ? RoadTool.BridgeStatus : t == Tool.Road ? RoadTool.RoadStatus : "";
        var r = new Rect(vw - 340, bar.y - 62 - 8 - 104, 330, 98);
        GUI.Box(r, "", panel); blockers.Add(r);
        GUI.color = ToolColour(t);
        GUI.DrawTexture(new Rect(r.x + 14, r.y + 14, 10, 10), texBar);
        GUI.color = Color.white;
        GUI.Label(new Rect(r.x + 30, r.y + 8, r.width - 40, 20), title, cardTitle);
        GUI.Label(new Rect(r.x + 14, r.y + 30, r.width - 28, 50), body, cardBody);
        if (!string.IsNullOrEmpty(problem))
            GUI.Label(new Rect(r.x + 14, r.y + 74, r.width - 28, 20), "Can't build here: " + problem, new GUIStyle(cardBody) { normal = { textColor = new Color(0.75f, 0.15f, 0.12f) } });
    }

    static string ToolHelp(Tool t)
    {
        if (Utilities.Supplies(t, out var u, out float cap))
            return Money.Format(ServiceSystem.Get(t).cost) + ". Supplies " + Utilities.Names[(int)u] + " to everything on roads connected to it (" + Fmt((int)cap) + " homes' worth). Green roads are connected.";
        switch (t)
        {
            case Tool.Road: return "Click to start, click to end; end on another road to join it. " + Money.Format(2f) + " a metre. Roads also carry power, water, sewage and rubbish.";
            case Tool.Residential: return "Homes. Paint beside a road (" + Money.Format(4f) + " a square); Shift+click zones a whole street. " + DemandWord(GameState.demandR);
            case Tool.Commercial: return "Shops, pubs, cafés and offices. Each kind sells goods from industry. " + DemandWord(GameState.demandC);
            case Tool.Industrial: return "Factories make what the shops lack. Keep them away from homes: smoke. " + DemandWord(GameState.demandI);
            case Tool.Farm: return "Fields grow food for the town. They need no power or water and can be far from the road.";
            case Tool.Trees: return "Hold and drag to plant (" + Money.Format(PlantTool.TreeCost) + " a tree). Tab: " + PlantTool.KindName + ". Ctrl+drag removes what you planted. [ ] brush size.";
            case Tool.Hedge: return "Click where the hedge starts, click where it ends. " + Money.Format(PlantTool.HedgeCostPerMetre) + " a metre. Right-click cancels.";
            case Tool.Move: return "Click a building or a tree you planted, then drag it. R turns it (Shift+R the other way). A house can shift a few metres on its plot.";
            case Tool.Place: return "Put up a chosen building on a zoned or empty plot by a road. Pick its kind and size in the panel. " + Money.Format(MoveTool.PlaceCost(1)) + " and up.";
            case Tool.Bulldoze: return "Click or drag to remove zones and buildings; click a road or bridge to remove it. Half the price of roads and services is refunded.";
            case Tool.Woodcutter: return Money.Format(800f) + ". Makes timber by felling the woodland around it. Needs trees nearby.";
            case Tool.ReedBed: return Money.Format(500f) + ". Grows reeds for thatched roofs. Must be by the river.";
            case Tool.ClayPit: return Money.Format(600f) + ". Digs clay for wattle-and-daub walls. Must be by the river.";
            case Tool.Quarry: return Money.Format(1500f) + ". Cuts stone for churches, bridges and fine houses. Needs high ground.";
            case Tool.Kiln: return Money.Format(1800f) + ". Burns lime for mortar and fires clay roof tiles.";
            case Tool.Brickworks: return Money.Format(3500f) + ". Makes brick (and tiles): the material of Georgian and Victorian towns.";
            case Tool.Glassworks: return Money.Format(4000f) + ". Makes window glass.";
            case Tool.Foundry: return Money.Format(7000f) + ". Casts iron, and later steel.";
            case Tool.CementWorks: return Money.Format(8000f) + ". Makes cement for concrete, and lime.";
            case Tool.Renovate: return "Click an old building to rebuild it in today's style. It costs this era's materials, and it loses its old look for ever.";
            case Tool.Land: return "Click a green-edged square to buy it. You can build only on land you own; more becomes available as the town grows (next at " + (Land.NextMilestone() > 0 ? Land.NextMilestone().ToString("N0") + " residents" : "none") + ").";
            case Tool.Bridge: return "Click one bank, then the other. " + Money.Format(12f) + " a metre. A stone bridge high above the river, so it stays open in floods. Start or end it on a road.";
            case Tool.BusStop: return Money.Format(400f) + ". Snaps to the pavement. With two stops, buses start; nearby people drive less and shops get more customers.";
            case Tool.Pump: return Money.Format(3000f) + ". Protects the buildings around it from river floods.";
            case Tool.Museum: return Money.Format(14000f) + ". The town's museum. One per town. Draws visitors: " + Money.Format(15f) + " a day, and more for every listed building in town.";
            case Tool.Wharf: return Money.Format(9000f) + ", on the river bank. A quay with a warehouse and a crane: goods go by water, so exports earn more and imports cost less (less so once the railway comes).";
            case Tool.Embankment: return Money.Format(15000f) + ", on the river bank. A wall along 120 m of the river: the buildings behind it never flood.";
            case Tool.Manor: return Money.Format(8000f) + ". The lord's house, from which the manor is run. Built in the style of its day. One per town.";
            case Tool.Castle: return Money.Format(20000f) + ". A Norman castle on its mound. One per town; everyone nearby feels safer and happier.";
            case Tool.Station: return Money.Format(25000f) + ". The railway comes to town: more people want to live here. One per town.";
            case Tool.MarketHall: return Money.Format(12000f) + ". A covered market with an iron roof. One per town; makes everyone nearby happier. Unlocks at 500 residents.";
            case Tool.Cathedral: return Money.Format(30000f) + ". The town's great church, seen from all over the valley. One per town. Unlocks at 2,000 residents.";
            case Tool.ClockTower: return Money.Format(18000f) + ". A tall clock tower on its own square. One per town. Unlocks at 6,000 residents.";
            case Tool.Mill: return Money.Format(5000f) + ", by the river. Its wheel grinds 30 food a day for the town's shops. Unlocks at 200 residents.";
            case Tool.Market: return Money.Format(4000f) + ", by the river. Stalls sell food and bread and pay " + Money.Format(45f) + " a day in rent. Unlocks at 400 residents.";
        }
        if (GameState.IsService(t))
        {
            var info = ServiceSystem.Get(t);
            int req = ServiceSystem.RequiredPop(t);
            return Money.Format(info.cost) + ", " + Money.Format(info.upkeep) + " a day. Covers " + Mathf.RoundToInt(info.radius) + " m around it." + (req > GameState.population ? " Unlocks at " + Fmt(req) + " residents." : "");
        }
        return "";
    }

    static string DemandWord(float d) { return d > 0.35f ? "Wanted now." : d < -0.2f ? "There's enough for now." : "Some demand."; }

    /// <summary>A big, brief message when the town reaches a milestone.</summary>
    void DrawBanner(float vw)
    {
        if (Time.unscaledTime > GameState.bannerUntil || string.IsNullOrEmpty(GameState.banner)) return;
        float a = Mathf.Clamp01((GameState.bannerUntil - Time.unscaledTime) / 0.8f);
        var r = new Rect(vw / 2f - 300, 130, 600, 64);
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.Box(r, "", panel);
        GUI.Label(r, GameState.banner, new GUIStyle(big) { fontSize = 26 });
        GUI.color = Color.white;
    }

    /// <summary>Materials in store, made and used, for the Goods panel in the 1,000 Years game.</summary>
    float DrawMaterials(Rect r, float y)
    {
        var small = new GUIStyle(label) { fontSize = 13 };
        var head = new GUIStyle(small) { fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(r.x + 16, y, 340, 18), "Building materials", head); y += 20;
        GUI.Label(new Rect(r.x + 16, y, 120, 18), "Material", head);
        GUI.Label(new Rect(r.x + 150, y, 60, 18), "store", head);
        GUI.Label(new Rect(r.x + 210, y, 70, 18), "made", head);
        GUI.Label(new Rect(r.x + 280, y, 90, 18), "bought in", head);
        y += 18;
        for (int i = 0; i < Materials.Count; i++)
        {
            if (!Materials.InUse(i)) continue;
            GUI.Label(new Rect(r.x + 16, y, 130, 18), Materials.Names[i], small);
            GUI.Label(new Rect(r.x + 150, y, 60, 18), Fmt(Mathf.RoundToInt(Materials.stock[i])), small);
            GUI.Label(new Rect(r.x + 210, y, 70, 18), Fmt(Mathf.RoundToInt(Materials.madeToday[i])), small);
            if (Materials.importedToday[i] > 0.5f) GUI.contentColor = new Color(0.75f, 0.2f, 0.15f);
            GUI.Label(new Rect(r.x + 280, y, 90, 18), Fmt(Mathf.RoundToInt(Materials.importedToday[i])), small);
            GUI.contentColor = Color.white;
            y += 17;
        }
        return y;
    }

    /// <summary>With no tool selected, hovering over a lot tells you what it is.</summary>
    void DrawHoverInfo()
    {
        if (Event.current.type != EventType.Repaint) return;        // one raycast a frame, not one per GUI event
        if (GameState.tool != Tool.None || ZoneSystem.Instance == null || Camera.main == null || Mouse.current == null) return;
        Vector2 mp = Mouse.current.position.ReadValue();
        if (GameState.PointerOverUI(mp)) return;
        if (!Physics.Raycast(Camera.main.ScreenPointToRay(mp), out RaycastHit hit, 2000f)) return;
        string what = ZoneSystem.Instance.Describe(hit.point);
        string needs = ZoneSystem.Instance.DescribeNeeds(hit.point);
        if (what != null && needs != null) what += "  ·  " + needs;
        if (what == null)
        {
            foreach (var s in GameState.services)
                if ((s.pos - hit.point).sqrMagnitude < 12f * 12f) { what = ServiceSystem.Get(s.kind).name; break; }
        }
        if (what == null) return;
        Vector2 g = new Vector2(mp.x, Screen.height - mp.y) / Scale;
        var hs = new GUIStyle(label) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        float w = Mathf.Min(hs.CalcSize(new GUIContent(what)).x + 24f, 420f);
        float h = Mathf.Max(26f, hs.CalcHeight(new GUIContent(what), w - 16f) + 8f);
        // keep it on screen and clear of the tool bar: flip to the other side of the pointer near the edges
        float x = g.x + 16f, y = g.y + 10f;
        if (x + w > VW - 8f) x = g.x - w - 12f;
        if (y + h > VH - 84f) y = g.y - h - 12f;
        var rr = new Rect(Mathf.Max(8f, x), Mathf.Max(70f, y), w, h);
        GUI.Box(rr, "", panel);
        GUI.Label(new Rect(rr.x + 8f, rr.y, rr.width - 16f, rr.height), what, hs);
    }
    string seedText = "";
    GUIStyle field;
    static bool resultsHidden;
    static bool ResultsOpen { get { return GameState.mode == 1 && GameState.challengeDone && !resultsHidden; } }
    readonly List<string[]> cards = new List<string[]>();

    Vector2 rightDownPos;
    float rightDownTime;

    static Texture2D Rounded(Color fill, Color border, int size = 32, int radius = 12)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // distance outside the rounded rectangle
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                Color c = d > -1.6f ? border : fill;
                c.a *= a;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    void Init()
    {
        if (panel != null) return;
        Color cream = new Color(0.98f, 0.95f, 0.89f, 0.97f), edge = new Color(0.72f, 0.64f, 0.52f, 1f);
        texPanel = Rounded(cream, edge);
        texBtn = Rounded(new Color(0.93f, 0.88f, 0.78f, 1f), new Color(0.78f, 0.7f, 0.58f, 1f), 32, 10);
        texBtnHover = Rounded(new Color(1f, 0.96f, 0.85f, 1f), new Color(0.85f, 0.65f, 0.35f, 1f), 32, 10);
        texBtnActive = Rounded(new Color(0.93f, 0.47f, 0.3f, 1f), new Color(0.75f, 0.3f, 0.18f, 1f), 32, 10);
        texBar = Texture2D.whiteTexture;

        Color ink = new Color(0.24f, 0.19f, 0.16f);
        panel = new GUIStyle { border = new RectOffset(13, 13, 13, 13) };
        panel.normal.background = texPanel;

        btn = new GUIStyle { border = new RectOffset(11, 11, 11, 11), alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold, richText = true };
        btn.normal.background = texBtn; btn.hover.background = texBtnHover; btn.active.background = texBtnActive;
        btn.normal.textColor = ink; btn.hover.textColor = ink; btn.active.textColor = Color.white;
        btnActive = new GUIStyle(btn);
        btnActive.normal.background = texBtnActive; btnActive.hover.background = texBtnActive;
        btnActive.normal.textColor = Color.white; btnActive.hover.textColor = Color.white;

        big = new GUIStyle { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        big.normal.textColor = ink;
        cap = new GUIStyle { fontSize = 11, alignment = TextAnchor.MiddleCenter };
        cap.normal.textColor = new Color(0.45f, 0.38f, 0.32f);
        label = new GUIStyle { fontSize = 15, alignment = TextAnchor.MiddleLeft };
        label.normal.textColor = ink;
        cardTitle = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
        cardTitle.normal.textColor = ink;
        cardBody = new GUIStyle { fontSize = 14, wordWrap = true, alignment = TextAnchor.UpperLeft };
        cardBody.normal.textColor = new Color(0.3f, 0.25f, 0.22f);
        toast = new GUIStyle { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        toast.normal.textColor = Color.white;
        field = new GUIStyle(GUI.skin.textField) { fontSize = 17, alignment = TextAnchor.MiddleLeft };
        hint = new GUIStyle { fontSize = 12, alignment = TextAnchor.MiddleLeft };
        hint.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
    }

    // ---------- input ----------
    void Start()
    {
        resultsHidden = false;
        GameState.speed = 1;
        GameState.menuOpen = !GameState.demo && !GameState.skipMenu;
        GameState.skipMenu = false;
        Time.timeScale = GameState.menuOpen ? 0f : 1f;

        // development shortcuts (Editor and Development Builds only, see DevSettings)
        if (DevSettings.Has("showoptions.txt")) showOptions = true;
        if (DevSettings.Has("showchronicle.txt")) showChronicle = true;
        if (DevSettings.TryInt("showtown.txt", out int tt)) { showTown = true; townTab = tt; }
        if (DevSettings.Has("inspect.txt")) StartCoroutine(DevInspect());
        if (DevSettings.TestHas("nopause")) GameState.pauseOnDisaster = false;
        if (DevSettings.Has("style.txt")) GameState.ownStyle = true;
        // tool.txt (e.g. "Farm") preselects a tool, for screenshots
        if (System.Enum.TryParse(DevSettings.Text("tool.txt") ?? "", out Tool pre)) GameState.tool = pre;

        // autostart.txt ("1 4821" = challenge on seed 4821) lets me test the menu paths without clicking
        if (GameState.menuOpen && DevSettings.Has("autostart.txt"))
        {
            var parts = DevSettings.Text("autostart.txt").Split(' ');
            int m = parts.Length > 0 && int.TryParse(parts[0], out int mm) ? mm : 1;
            seedText = parts.Length > 1 ? parts[1] : "";
            StartGame(m, false);
        }
    }

    System.Collections.IEnumerator DevInspect()
    {
        yield return new WaitForSecondsRealtime(DevSettings.TryFloat("inspect.txt", out float wait) ? wait : 20f);
        var rc = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null;
        if (rc != null && ZoneSystem.Instance != null && ZoneSystem.Instance.NearestBuilt(rc.focus, out Vector3 at))
        {
            if (DevSettings.TestHas("renovate")) ZoneSystem.Instance.Renovate(at, true);
            if (DevSettings.TestHas("refront")) ZoneSystem.Instance.Renovate(at, false);
            if (DevSettings.TestHas("restore")) ZoneSystem.Instance.Restore(at);
            if (DevSettings.TestHas("convert")) ZoneSystem.Instance.Convert(at);
            inspectAt = at; inspecting = true; inspectService = null;
            if (DevSettings.TestHas("frame")) { rc.focus = at; rc.distance = 30f; rc.pitch = 28f; }
            var rec = ZoneSystem.Instance.RecordAt(at, out _, out _);
            if (rec != null) Debug.Log("[inspect] " + rec.type + ", " + BuildingRecord.StyleName(rec.era) + ", built " + rec.built + ", " + rec.ConditionWord + ", history: " + string.Join(" | ", rec.Lines()));
        }
    }

    void SetSpeed(int s)
    {
        GameState.speed = Mathf.Clamp(s, 0, 3);
        Time.timeScale = GameState.speed == 0 ? 0f : GameState.speed == 1 ? 1f : GameState.speed == 2 ? 2f : 4f;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;
        if (GameState.menuOpen || ResultsOpen) return;
        if (kb.digit1Key.wasPressedThisFrame) Toggle(Tool.Road);
        if (kb.digit2Key.wasPressedThisFrame) Toggle(Tool.Residential);
        if (kb.digit3Key.wasPressedThisFrame) Toggle(Tool.Commercial);
        if (kb.digit4Key.wasPressedThisFrame) Toggle(Tool.Industrial);
        if (kb.digit5Key.wasPressedThisFrame) Toggle(Tool.Bulldoze);
        if (kb.digit6Key.wasPressedThisFrame) Toggle(Tool.Power);
        if (kb.digit7Key.wasPressedThisFrame) Toggle(Tool.Water);
        if (kb.digit8Key.wasPressedThisFrame) Toggle(Tool.Police);
        if (kb.digit9Key.wasPressedThisFrame) Toggle(Tool.Fire);
        if (kb.digit0Key.wasPressedThisFrame) Toggle(Tool.Health);
        if (kb.minusKey.wasPressedThisFrame) Toggle(Tool.School);
        if (kb.spaceKey.wasPressedThisFrame) SetSpeed(GameState.speed == 0 ? 1 : 0);
        if (kb.uKey.wasPressedThisFrame) DoUndo();
        if (kb.hKey.wasPressedThisFrame) ShowHint();
        AudioListener.volume = GameState.volume;
        if (kb.escapeKey.wasPressedThisFrame) { if (inspecting) inspecting = false; else Back(); }

        // click a building (no tool) to see its history; with the Renovate tool, rebuild it in today's style
        if (mouse.leftButton.wasPressedThisFrame && !GameState.PointerOverUI(mouse.position.ReadValue()) && Camera.main != null && ZoneSystem.Instance != null
            && (GameState.tool == Tool.None || GameState.tool == Tool.Renovate))
        {
            Vector2 mp = mouse.position.ReadValue();
            bool person = GameState.tool == Tool.None && Citizens.Instance != null && Citizens.Instance.Pick(mp, 30f * Screen.height / 900f) != null;
            if (!person && Physics.Raycast(Camera.main.ScreenPointToRay(mp), out RaycastHit hit, 3000f))
            {
                if (GameState.tool == Tool.Renovate) { if (ZoneSystem.Instance.Renovate(hit.point)) { inspectAt = hit.point; inspecting = true; inspectService = null; } }
                else
                {
                    var rec = ZoneSystem.Instance.RecordAt(hit.point, out _, out _);
                    inspectService = rec == null ? ServiceSystem.At(hit.point) : null;
                    inspecting = rec != null || inspectService != null; inspectAt = hit.point;
                }
            }
        }

        // quick right-click (not a drag) = cancel / put the tool away
        if (mouse.rightButton.wasPressedThisFrame)
        {
            rightDownPos = mouse.position.ReadValue();
            rightDownTime = Time.unscaledTime;
        }
        if (mouse.rightButton.wasReleasedThisFrame)
        {
            bool shortClick = Time.unscaledTime - rightDownTime < 0.35f;
            bool didNotMove = Vector2.Distance(rightDownPos, mouse.position.ReadValue()) < 8f;
            if (shortClick && didNotMove) Back();
        }

        advisorTimer += Time.unscaledDeltaTime;
        if (advisorTimer > 2f) { advisorTimer = 0f; RefreshCards(); }
    }

    static void DoUndo()
    {
        if (!GameState.Undo()) GameState.Toast("Nothing to undo");
    }

    void ShowHint()
    {
        GameState.hintText = BestHint();
        GameState.hintUntil = Time.unscaledTime + 12f;
        advisorTimer = 99f;   // show it now
    }

    /// <summary>The single most useful thing to do next, in plain words.</summary>
    string BestHint()
    {
        if (GameState.blackout) return "Power cut. Wait for the grid to come back, or build a second power plant.";
        if (GameState.floodState > 0) return "Flood. Pumps (Utilities) near the river protect the buildings around them.";
        var saved = new List<string[]>(cards);
        cards.Clear(); AddGoalCard();
        string[] goal = cards.Count > 0 ? cards[0] : null;
        cards.Clear(); cards.AddRange(saved);
        if (goal != null) return goal[0] + ". " + goal[1];
        if (GameState.powerPct < 99f) return "Some buildings have no power. Connect them by road to a power plant, wind turbine or solar farm.";
        if (GameState.waterPct < 99f) return "Some buildings have no water. Connect them by road to a water tower or pumping station.";
        if (GameState.sewagePct < 95f && GameState.population > 100) return "Some buildings have no sewage and cannot grow. Build a sewage works on a connected road.";
        if (GameState.rubbishPct < 95f && GameState.population > 300) return "Rubbish is not being collected everywhere. Build a recycling centre on a connected road.";
        if (GameState.netPerDay < 0f) return "You are losing money each day. Zone more Shops and Industry, or raise taxes in Budget.";
        if (GameState.pollutedPct > 12f) return "Factory smog is reaching homes. Zone Industry further from Housing, or bulldoze the nearest factories.";
        if (GameState.approval < 60f) return "People are unhappy. Add a Park, Police, Fire, Clinic or School, or lower the tax rate.";
        if (GameState.demandR > 0.3f) return "People want homes. Zone more Housing beside your roads (shift+click zones a whole street).";
        if (GameState.demandC > 0.3f) return "The shops need customers. Zone more Shops.";
        if (GameState.demandI > 0.3f) return "There are not enough jobs. Zone more Industry.";
        return "Things look good. Try a Park, or build toward the next milestone.";
    }

    static bool Has(Tool kind)
    {
        foreach (var s in GameState.services) if (s.kind == kind) return true;
        return false;
    }

    /// <summary>The next thing a new mayor should do, as a short checklist.</summary>
    void AddGoalCard()
    {
        int pop = GameState.population;
        int step; string title, body;
        if (GameState.roadMeters < 25f && !GameState.demo) { step = 1; title = "Build a street"; body = "Roads: click to start, click to bend, click to end. Right-click cancels."; }
        else if (GameState.zoneCount == 0) { step = 2; title = "Zone some homes"; body = "Zones, then Housing. Paint beside your street."; }
        else if (!Utilities.AnySource(Utilities.U.Power)) { step = 3; title = "Build a power plant"; body = "Utilities, then Power. Put it near a road, away from homes."; }
        else if (!Utilities.AnySource(Utilities.U.Water)) { step = 4; title = "Build a water tower"; body = "Utilities, then Water. Homes need power and water to grow."; }
        else if (pop < 500) { step = 5; title = "Reach 500 residents"; body = "Add Shops and Industry for jobs, and a Park to keep people happy."; }
        else if (!Has(Tool.Police) && !Has(Tool.Fire)) { step = 6; title = "Protect your city"; body = "Services, then Police or Fire. Safe streets let buildings grow bigger."; }
        else if (pop < 2000) { step = 7; title = "Reach 2,000 residents"; body = "Clinics unlock at 800 residents and schools at 1,500."; }
        else return;
        cards.Add(new[] { "Goal " + step + " of 7: " + title, body });
    }

    // ---------- advisor cards ----------
    void RefreshCards()
    {
        cards.Clear();
        if (Time.unscaledTime < GameState.hintUntil) cards.Add(new[] { "Hint", GameState.hintText });
        if (Eras.On)
        {
            var era = Eras.List[Eras.Current];
            string miss = Eras.Missing();
            cards.Add(new[] { Eras.Year + " · " + era.name, Eras.Current >= Eras.List.Length - 1 ? "Today and beyond: keep growing. " + Town.Name + " has stood by its river for " + (Eras.Year - 1066) + " years." + (Future.Next.Length > 0 ? " Coming: " + Future.Next + "." : "")
                : "Next era (" + Eras.List[Eras.Current + 1].start + ") needs: " + (miss.Length > 0 ? miss : "ready!") + ". Watch out for: " + era.problem.ToLowerInvariant() + "." });
        }
        else AddGoalCard();
        if (GameState.floodState == 1) cards.Add(new[] { "Flood warning!", "The river is rising. Pumps (Utilities) protect the buildings around them." });
        if (GameState.floodState == 2) cards.Add(new[] { "Flood!", "Low ground by the river is under water. Unprotected buildings will be damaged." });
        if (GameState.pollutedPct > 12f) cards.Add(new[] { "Health office", Mathf.RoundToInt(GameState.pollutedPct) + "% of homes sit in factory smog. They stay small and people are unhappy. Keep Industry away from Housing." });
        if (GameState.blackout) cards.Add(new[] { "Power company", "Power cut! The grid is down for a moment: no taxes, no growth." });
        if (GameState.powerPct < 99f && !GameState.blackout) cards.Add(new[] { "Power company", "Some buildings have no power and pay no taxes. Build more power on a road connected to them (Utilities)." });
        if (GameState.waterPct < 99f) cards.Add(new[] { "Water works", "Some buildings have no water. Build a water tower or a pumping station on a road connected to them (Utilities)." });
        if (GameState.sewagePct < 95f && GameState.population > 100) cards.Add(new[] { "Drains", "Without sewage, buildings can't grow past the first level. Build a sewage works on a connected road (Utilities)." });
        if (GameState.rubbishPct < 95f && GameState.population > 300) cards.Add(new[] { "Bin collection", "Rubbish is piling up: people are unhappy and buildings stay small. Build a recycling centre (Utilities)." });
        if (GameState.netPerDay < 0f && GameState.population > 0) cards.Add(new[] { "Treasurer", "The city is losing " + Mathf.RoundToInt(-GameState.netPerDay) + " a day. Grow shops and factories, or build fewer services." });
        if (GameState.approval < 55f && GameState.population > 0) cards.Add(new[] { "Citizens", "People are unhappy. Police, fire, clinics and schools raise approval." });
        int worst = Goods.WorstShortage(out float share);
        if (worst >= 0 && share > 0.5f)
            cards.Add(new[] { "Trade office", "Shops import most of their " + Goods.Names[worst].ToLowerInvariant() + " (imports cost " + Money.Format(Goods.importCost) + " a day). Zone Industry: new firms make what the shops lack." });
        if (Eras.On && ZoneSystem.TopMissingNeed.Length > 0)
        {
            var parts = ZoneSystem.TopMissingNeed.Split('|');
            cards.Add(new[] { "Townsfolk want " + parts[0].ToLowerInvariant(), "Homes can't grow until their needs are met (" + Mathf.RoundToInt(ZoneSystem.NeedsAverage * 100f) + "% met). Provide " + parts[1] + ". Hover a home to see what it wants." });
        }
        if (GameState.population > 300 && !GameState.HasService(Tool.TownHall) && !Eras.On)
            cards.Add(new[] { "Mayor's office", "Build a Town hall (Services): it raises approval and lets you set taxes for homes, shops and industry separately." });
        if (GameState.demandR > 0.45f) cards.Add(new[] { "Landlords", "People want homes. Zone more Housing." });
        else if (GameState.demandC > 0.45f) cards.Add(new[] { "Shopkeepers", "The shops are short of customers. Zone more Shops." });
        else if (GameState.demandI > 0.45f) cards.Add(new[] { "Factory owners", "We need workers' jobs. Zone more Industry." });
        if (cards.Count > 3) cards.RemoveRange(3, cards.Count - 3);
    }

    // ---------- drawing ----------
    static string Fmt(int n) { return n.ToString("N0"); }

    void Stat(Rect r, string big_, string caption)
    {
        GUI.Label(new Rect(r.x, r.y + 4, r.width, 28), big_, big);
        GUI.Label(new Rect(r.x, r.y + 30, r.width, 16), caption, cap);
    }

    // ---------- start menu, restarting, results ----------
    static void Reload()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void StartGame(int mode, bool cont)
    {
        int newSeed = GameState.seed;
        if (cont) newSeed = SaveSystem.PeekSeed();
        else if (int.TryParse(seedText, out int sd)) newSeed = sd;
        else newSeed = mode == 1 ? Random.Range(1000, 9999) : 0;

        GameState.mode = mode;
        // set before a possible map reload, so the new map starts right
        if (!cont)
        {
            SiteLedger.Reset();
            Decisions.Reset();
            if (mode == Eras.Mode) { Eras.Reset(); Materials.StartNew(); History.Done = 0; Laws.Active = 0; Charters.Chosen = 0; Charters.offerFirst = true; }
            if (mode == 1) Land.Owned = 0; else Land.StartNew();       // the challenge owns everything; sandbox and 1,000 Years start small
        }
        GameState.challengeLeft = Challenge.Length;
        GameState.challengeDone = false;
        if (newSeed != GameState.seed)
        {
            GameState.seed = newSeed; GameState.pendingLoad = cont; GameState.skipMenu = true;
            Reload();
            return;
        }
        GameState.menuOpen = false;
        Time.timeScale = 1f;
        if (RoadTool.Instance != null) RoadTool.Instance.ReskinForEra();
        GameState.money = GameState.StartMoney;
        if (cont && SaveSystem.Instance != null) SaveSystem.Instance.Load("city");
    }

    static void Dim(float vw, float vh)
    {
        GUI.color = new Color(0.04f, 0.06f, 0.09f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void DrawMenu(float vw, float vh)
    {
        Dim(vw, vh);
        var r = new Rect(vw / 2f - 300, vh / 2f - 380, 600, 760);
        GUI.Box(r, "", panel);
        GUI.Label(new Rect(r.x, r.y + 16, r.width, 46), "City Builder", new GUIStyle(big) { fontSize = 36 });
        GUI.Label(new Rect(r.x, r.y + 62, r.width, 20), "early prototype", cap);
        var small = new GUIStyle(cap) { wordWrap = true, fontSize = 12 };
        float x = r.x + 40, w = r.width - 80;

        float y = r.y + 96;
        if (GUI.Button(new Rect(x, y, w, 52), "20-minute challenge", btn)) StartGame(1, false);
        GUI.Label(new Rect(x, y + 54, w, 30), "Build the best city before time runs out. Same map, same rules: compare scores.", small);
        y += 92;
        if (GUI.Button(new Rect(x, y, w, 52), "Sandbox", btn)) StartGame(0, false);
        GUI.Label(new Rect(x, y + 54, w, 20), "No timer. Build for as long as you like.", small);
        y += 88;
        if (GUI.Button(new Rect(x, y, w, 52), "1,000 Years", btn)) StartGame(Eras.Mode, false);
        GUI.Label(new Rect(x, y + 54, w, 20), "Grow one river town from a Norman village in 1066 to today.", small);
        y += 88;

        GUI.Label(new Rect(x, y, 100, 32), "Map seed", label);
        string t = GUI.TextField(new Rect(x + 110, y + 1, 170, 30), seedText, 8, field);
        var digits = new System.Text.StringBuilder();
        foreach (char ch in t) if (char.IsDigit(ch)) digits.Append(ch);
        seedText = digits.ToString();
        if (GUI.Button(new Rect(x + 296, y, 110, 32), "Random", btn)) seedText = Random.Range(1000, 9999).ToString();
        GUI.Label(new Rect(x, y + 36, w, 20), "Empty = the classic map. Share a seed so a friend plays the same valley.", small);
        y += 66;

        GUI.Label(new Rect(x, y, 100, 32), "Difficulty", label);
        string[] dn = { "Easy  €100k", "Normal  €50k", "Hard  €25k" };
        for (int i = 0; i < 3; i++)
            if (GUI.Button(new Rect(x + 110 + i * 150, y, 144, 32), dn[i], GameState.difficulty == i ? btnActive : btn)) GameState.difficulty = i;
        y += 46;

        if (GUI.Button(new Rect(x, y, w, 36), "Natural disasters:  " + (GameState.disasters ? "ON  (fires, floods, power cuts)" : "OFF"), GameState.disasters ? btnActive : btn))
            GameState.disasters = !GameState.disasters;
        y += 42;
        if (GUI.Button(new Rect(x, y, w, 36), "Starter help:  " + (GameState.starterHelp ? "ON  (first power plant and water tower free)" : "OFF"), GameState.starterHelp ? btnActive : btn))
            GameState.starterHelp = !GameState.starterHelp;
        y += 42;
        if (GUI.Button(new Rect(x, y, w, 36), "Pause when a disaster hits:  " + (GameState.pauseOnDisaster ? "ON" : "OFF"), GameState.pauseOnDisaster ? btnActive : btn))
            GameState.pauseOnDisaster = !GameState.pauseOnDisaster;
        GUI.Label(new Rect(x, y + 38, w, 20), "You can change all of these later in Options.", small);
        y += 66;

        if (SaveSystem.HasSave && GUI.Button(new Rect(x, y, w, 44), "Continue saved city", btn)) StartGame(0, true);
    }

    void DrawOptions(Rect r)
    {
        GUI.Box(r, "", panel); blockers.Add(r);
        float x = r.x + 18, w = r.width - 36, y = r.y + 12;
        GUI.Label(new Rect(x, y, w, 22), "Options", cardTitle); y += 28;

        GUI.Label(new Rect(x, y, 140, 24), "Interface size", label);
        GameState.uiScale = GUI.HorizontalSlider(new Rect(x + 150, y + 8, w - 150, 18), GameState.uiScale, 0.8f, 1.6f); y += 30;
        GUI.Label(new Rect(x, y, 140, 24), "Sound volume", label);
        GameState.volume = GUI.HorizontalSlider(new Rect(x + 150, y + 8, w - 150, 18), GameState.volume, 0f, 1f); y += 30;
        GUI.Label(new Rect(x, y, 140, 24), "Music volume", label);
        GameState.musicVolume = GUI.HorizontalSlider(new Rect(x + 150, y + 8, w - 150, 18), GameState.musicVolume, 0f, 1f); y += 30;
        if (Music.NowPlaying.Length > 0)
        {
            GUI.Label(new Rect(x, y, w - 90, 36), "Now playing: " + Music.NowPlaying + "\nKevin MacLeod, incompetech.com (CC BY 4.0)", new GUIStyle(cap) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 11 });
            if (GUI.Button(new Rect(x + w - 80, y, 80, 30), "Next", btn) && Music.Instance != null) Music.Instance.Next(false);
        }
        y += 42;

        if (GUI.Button(new Rect(x, y, w, 32), "Colour-blind colours:  " + (GameState.colorBlind ? "ON" : "OFF"), GameState.colorBlind ? btnActive : btn)) GameState.colorBlind = !GameState.colorBlind;
        y += 38;
        if (GUI.Button(new Rect(x, y, w, 32), "Natural disasters:  " + (GameState.disasters ? "ON" : "OFF"), GameState.disasters ? btnActive : btn)) GameState.disasters = !GameState.disasters;
        y += 38;
        if (GUI.Button(new Rect(x, y, w, 32), "Pause when a disaster hits:  " + (GameState.pauseOnDisaster ? "ON" : "OFF"), GameState.pauseOnDisaster ? btnActive : btn)) GameState.pauseOnDisaster = !GameState.pauseOnDisaster;
        y += 38;
        if (GUI.Button(new Rect(x, y, w, 32), "Buildings:  " + (GameState.ownStyle ? "hand-built (new ones)" : "asset packs"), GameState.ownStyle ? btnActive : btn)) GameState.ownStyle = !GameState.ownStyle;
        y += 38;
        if (GUI.Button(new Rect(x, y, w, 32), "Miniature look (F2):  " + (MiniatureLook.On ? "ON" : "OFF"), MiniatureLook.On ? btnActive : btn)) MiniatureLook.On = !MiniatureLook.On;
        y += 38;
        if (GameState.mode == 0 && GUI.Button(new Rect(x, y, w, 32), "Own all land:  " + (Land.OwnEverything ? "ON" : "OFF  (buy map squares as you grow)"), Land.OwnEverything ? btnActive : btn)) Land.OwnEverything = !Land.OwnEverything;
        y += 44;

        GUI.Label(new Rect(x, y, w, 22), "Recent events", cardTitle); y += 24;
        var ev = new GUIStyle(cap) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 12 };
        int n = GameState.eventLog.Count;
        if (n == 0) GUI.Label(new Rect(x, y, w, 20), "Nothing has happened yet.", ev);
        for (int i = 0; i < Mathf.Min(5, n); i++)
            GUI.Label(new Rect(x, y + i * 34, w, 34), GameState.eventLog[n - 1 - i], ev);
    }

    void DrawResults(float vw, float vh)
    {
        Dim(vw, vh);
        var r = new Rect(vw / 2f - 280, vh / 2f - 250, 560, 500);
        GUI.Box(r, "", panel);
        int score = Mathf.RoundToInt(GameState.finalScore);
        string rank = score < 3000 ? "Village mayor" : score < 8000 ? "Town mayor" : score < 15000 ? "City mayor" : score < 25000 ? "Metropolis mayor" : "Legendary mayor";
        GUI.Label(new Rect(r.x, r.y + 16, r.width, 44), "Time's up!", new GUIStyle(big) { fontSize = 34 });
        GUI.Label(new Rect(r.x, r.y + 62, r.width, 20), "your city scored", cap);
        GUI.Label(new Rect(r.x, r.y + 82, r.width, 70), Fmt(score), new GUIStyle(big) { fontSize = 56 });
        GUI.Label(new Rect(r.x, r.y + 152, r.width, 24), rank, new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
        var line = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
        GUI.Label(new Rect(r.x, r.y + 184, r.width, 22), Fmt(GameState.population) + " residents   " + Mathf.RoundToInt(GameState.approval) + "% approval   €" + Fmt(Mathf.RoundToInt(GameState.money)), line);
        GUI.Label(new Rect(r.x, r.y + 208, r.width, 22), GameState.burned + " buildings burned   " + GameState.floodDamaged + " flood damage   seed " + GameState.seed, line);

        string share = "City Builder, 20-minute challenge, seed " + GameState.seed + ": " + Fmt(score) + " points (" + Fmt(GameState.population) + " residents, " + Mathf.RoundToInt(GameState.approval) + "% approval)" + (GameState.disasters ? "" : " [disasters off]") + (GameState.difficulty == 1 ? "" : GameState.difficulty == 0 ? " [easy]" : " [hard]") + ". Can you beat it?";
        float y = r.y + 250;
        if (GUI.Button(new Rect(r.x + 40, y, r.width - 80, 44), "Copy my result", btn)) { GUIUtility.systemCopyBuffer = share; GameState.Toast("Result copied"); }
        y += 54;
        if (GUI.Button(new Rect(r.x + 40, y, (r.width - 90) / 2f, 44), "Same map again", btn)) { GameState.mode = 1; GameState.skipMenu = true; Reload(); }
        if (GUI.Button(new Rect(r.x + 50 + (r.width - 90) / 2f, y, (r.width - 90) / 2f, 44), "New map", btn)) { GameState.mode = 1; GameState.seed = Random.Range(1000, 9999); GameState.skipMenu = true; Reload(); }
        y += 54;
        if (GUI.Button(new Rect(r.x + 40, y, r.width - 80, 44), "Keep playing (sandbox)", btn)) { GameState.mode = 0; resultsHidden = true; Time.timeScale = 1f; }
        GUI.Label(new Rect(r.x + 40, y + 52, r.width - 80, 36), share, new GUIStyle(cap) { wordWrap = true, fontSize = 11 });
    }

    void DrawBudget(Rect r)
    {
        GUI.Box(r, "", panel); blockers.Add(r);
        float y = r.y + 10;
        GUI.Label(new Rect(r.x + 16, y, 280, 22), "Budget (per day)", cardTitle); y += 24;
        var small = new GUIStyle(label) { fontSize = 13 };
        var smallR = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
        void Line(string name, float v, bool cost)
        {
            GUI.Label(new Rect(r.x + 16, y, 180, 18), name, small);
            GUI.Label(new Rect(r.x + 180, y, 110, 18), (cost ? "-" : "+") + Money.Format(v), smallR);
            y += 18;
        }
        Line("Residents' taxes", GameState.incomeRes, false);
        Line("Shop taxes", GameState.incomeShops, false);
        Line("Industry taxes", GameState.incomeInd, false);
        if (GameState.incomeTrade > 0.5f) Line("Exports", GameState.incomeTrade, false);
        if (GameState.incomeTickets > 0.5f) Line("Match tickets", GameState.incomeTickets, false);
        Line("Roads", GameState.costRoads, true);
        Line("Services", GameState.costServices, true);
        if (GameState.costImports > 0.5f) Line("Imported goods", GameState.costImports, true);
        if (GameState.costLoan > 0.5f) Line("Loan interest", GameState.costLoan, true);
        if (GameState.costLand > 0.5f) Line(Eras.On ? "Land rates and laws" : "Land rates", GameState.costLand, true);
        y += 6;
        void TaxRow(string name, ref float v)
        {
            GUI.Label(new Rect(r.x + 16, y, 120, 26), name, label);
            if (GUI.Button(new Rect(r.x + 150, y, 34, 26), "-", btn)) v = Mathf.Max(4f, v - 1f);
            GUI.Label(new Rect(r.x + 186, y, 50, 26), Mathf.RoundToInt(v) + " %", new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
            if (GUI.Button(new Rect(r.x + 238, y, 34, 26), "+", btn)) v = Mathf.Min(20f, v + 1f);
            y += 30;
        }
        if (GameState.HasService(Tool.TownHall))
        {
            TaxRow("Homes tax", ref GameState.taxR);
            TaxRow("Shops tax", ref GameState.taxC);
            TaxRow("Industry tax", ref GameState.taxI);
            GameState.taxRate = (GameState.taxR + GameState.taxC + GameState.taxI) / 3f;
        }
        else
        {
            float before = GameState.taxRate;
            TaxRow("Tax rate", ref GameState.taxRate);
            if (GameState.taxRate != before) GameState.taxR = GameState.taxC = GameState.taxI = GameState.taxRate;
            GUI.Label(new Rect(r.x + 16, y - 4, 290, 18), "A town hall lets you tax each zone separately.", new GUIStyle(cap) { alignment = TextAnchor.MiddleLeft });
            y += 16;
        }
        y += 4;
        GUI.Label(new Rect(r.x + 16, y, 280, 22), "Loan   " + Money.Format(GameState.loan) + "   (0.2% a day)", label); y += 28;
        if (GUI.Button(new Rect(r.x + 16, y, 135, 30), "Borrow 10,000", btn) && GameState.loan < 100000f) { GameState.loan += 10000f; GameState.money += 10000f; }
        if (GUI.Button(new Rect(r.x + 158, y, 135, 30), "Repay 10,000", btn))
        {
            float pay = Mathf.Min(10000f, GameState.loan);
            if (pay <= 0f) GameState.Toast("No loan to repay");
            else if (GameState.money < pay) GameState.Toast("Not enough money");
            else { GameState.loan -= pay; GameState.money -= pay; }
        }
    }

    void OnGUI()
    {
        Init();
        blockers.Clear();
        if (GameState.photoMode) return;
        float s = Scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float vw = VW, vh = VH;

        if (GameState.menuOpen) { DrawMenu(vw, vh); blockers.Add(new Rect(0, 0, vw, vh)); return; }
        if (ResultsOpen) { DrawResults(vw, vh); blockers.Add(new Rect(0, 0, vw, vh)); return; }
        if (TimeLapse.Active) { DrawHistory(vw, vh); return; }

        // ---- top left: name + city size ----
        Rect logo = new Rect(10, 8, 250, 56);
        GUI.Box(logo, "", panel); blockers.Add(logo);
        string size; int next;
        int pop = GameState.population;
        if (pop < 500) { size = "hamlet"; next = 500; }
        else if (pop < 2000) { size = "village"; next = 2000; }
        else if (pop < 6000) { size = "town"; next = 6000; }
        else if (pop < 20000) { size = "city"; next = 20000; }
        else { size = "metropolis"; next = 100000; }
        GUI.Label(new Rect(logo.x + 14, logo.y + 5, 220, 26), Town.Name, new GUIStyle(big) { alignment = TextAnchor.MiddleLeft, fontSize = 20 });
        GUI.Label(new Rect(logo.x + 14, logo.y + 32, 70, 16), size, new GUIStyle(cap) { alignment = TextAnchor.MiddleLeft });
        float prog = Mathf.Clamp01(pop / (float)next);
        GUI.color = new Color(0.8f, 0.72f, 0.6f);
        GUI.DrawTexture(new Rect(logo.x + 86, logo.y + 37, 90, 7), texBar);
        GUI.color = new Color(0.93f, 0.47f, 0.3f);
        GUI.DrawTexture(new Rect(logo.x + 86, logo.y + 37, 90 * prog, 7), texBar);
        GUI.color = Color.white;
        GUI.Label(new Rect(logo.x + 180, logo.y + 32, 66, 16), "next: " + Fmt(next), new GUIStyle(cap) { alignment = TextAnchor.MiddleLeft });

        // ---- top centre: stats + clock + speed ----
        float cw = 760;
        Rect centre = new Rect((vw - cw) / 2f, 8, cw, 56);
        GUI.Box(centre, "", panel); blockers.Add(centre);
        float x = centre.x + 10;
        Stat(new Rect(x, centre.y, 130, 50), Fmt(GameState.population), "residents"); x += 130;
        string net = (GameState.netPerDay >= 0 ? "+" : "") + Money.Format(GameState.netPerDay) + "/day";
        Stat(new Rect(x, centre.y, 170, 50), Money.Format(GameState.money), net); x += 170;
        Stat(new Rect(x, centre.y, 120, 50), Mathf.RoundToInt(GameState.approval) + " %", "approval"); x += 120;
        int hh = Mathf.FloorToInt(DayNight.Hour), mm = Mathf.FloorToInt((DayNight.Hour - hh) * 60f);
        Stat(new Rect(x, centre.y, 100, 50), hh.ToString("00") + ":" + mm.ToString("00"), (Eras.On ? Eras.Year.ToString() : "day " + GameState.day) + " · " + Seasons.Names[GameState.season] + (GameState.weather > 0 ? " · " + WeatherSystem.Names[GameState.weather] : "")); x += 105;
        for (int i = 0; i < 4; i++)
        {
            var br = new Rect(x + i * 40, centre.y + 12, 36, 30);
            if (GUI.Button(br, i == 0 ? "II" : new string('>', i), GameState.speed == i ? btnActive : btn)) SetSpeed(i);
        }

        // ---- top right: utilities ----
        Rect right = new Rect(vw - 340, 8, 330, 56);
        GUI.Box(right, "", panel); blockers.Add(right);
        float[] pct = { GameState.powerPct, GameState.waterPct, GameState.sewagePct, GameState.rubbishPct, GameState.servicePct };
        string[] names = { "power", "water", "sewage", "rubbish", "services" };
        for (int i = 0; i < pct.Length; i++)
        {
            // a utility that falls short turns the number red, so it's noticed without reading
            Color keepInk = big.normal.textColor;
            if (i < 4 && pct[i] < 95f && GameState.population > 0) big.normal.textColor = new Color(0.78f, 0.16f, 0.12f);
            Stat(new Rect(right.x + 6 + i * 64, right.y, 64, 50), Mathf.RoundToInt(pct[i]) + "%", names[i]);
            big.normal.textColor = keepInk;
        }

        // ---- menu buttons: budget, save, load, options ----
        float mx = vw - 280;
        blockers.Add(new Rect(mx, 68, 270, 30));
        if (GUI.Button(new Rect(mx, 68, 64, 30), "Budget", showBudget ? btnActive : btn)) { showBudget = !showBudget; showOptions = false; showGoods = false; }
        if (GUI.Button(new Rect(mx + 68, 68, 64, 30), "Save", btn) && SaveSystem.Instance != null) SaveSystem.Instance.Save("city");
        if (GUI.Button(new Rect(mx + 136, 68, 64, 30), "Load", btn) && SaveSystem.Instance != null) SaveSystem.Instance.Load("city");
        if (GUI.Button(new Rect(mx + 204, 68, 66, 30), "Options", showOptions ? btnActive : btn)) { showOptions = !showOptions; showBudget = false; }
        if (GUI.Button(new Rect(mx - 72, 68, 66, 30), "Goods", showGoods ? btnActive : btn)) { showGoods = !showGoods; showBudget = false; showOptions = false; showChronicle = false; }
        blockers.Add(new Rect(mx - 72, 68, 66, 30));
        if (Eras.On)
        {
            if (GUI.Button(new Rect(mx - 252, 68, 72, 30), "Laws", showLaws ? btnActive : btn)) { showLaws = !showLaws; showTown = false; showChronicle = false; showGoods = false; showBudget = false; showOptions = false; }
            if (GUI.Button(new Rect(mx - 330, 68, 74, 30), new GUIContent("Town", "The town's families and its heritage"), showTown ? btnActive : btn)) { showTown = !showTown; showLaws = false; showChronicle = false; showGoods = false; showBudget = false; showOptions = false; townCountedAt = -99f; }
            blockers.Add(new Rect(mx - 330, 68, 74, 30));
            if (GUI.Button(new Rect(mx - 410, 68, 76, 30), new GUIContent("History", "See the town as it stood in any year"), btn) && TimeLapse.Instance != null)
            { inspecting = false; showTown = false; showLaws = false; showChronicle = false; TimeLapse.Instance.Open(); }
            blockers.Add(new Rect(mx - 410, 68, 76, 30));
            if (showTown) DrawTown(new Rect(vw - 560, 104, 540, Mathf.Min(600, vh - 200)));
            blockers.Add(new Rect(mx - 252, 68, 72, 30));
            if (showLaws) DrawLaws(new Rect(vw - 520, 104, 500, Mathf.Min(600, vh - 200)));
        }
        string chronLabel = Chronicle.unread > 0 && !showChronicle ? "Chronicle •" : "Chronicle";
        if (GUI.Button(new Rect(mx - 176, 68, 98, 30), chronLabel, showChronicle ? btnActive : btn))
        {
            showChronicle = !showChronicle; showGoods = false; showBudget = false; showOptions = false;
            if (showChronicle) Chronicle.unread = 0;
        }
        blockers.Add(new Rect(mx - 176, 68, 98, 30));
        if (showChronicle) DrawChronicle(new Rect(vw - 470, 104, 450, Mathf.Min(560, vh - 200)));
        if (showBudget) DrawBudget(new Rect(vw - 330, 104, 310, 400));
        if (showGoods) DrawGoods(new Rect(vw - 400, 104, 380, Materials.On ? Mathf.Min(624, vh - 200) : 380));
        if (showOptions) DrawOptions(new Rect(vw - 360, 104, 340, 640));

        // ---- challenge strip ----
        if (GameState.mode == 1 && !GameState.challengeDone)
        {
            int left = Mathf.CeilToInt(GameState.challengeLeft);
            var cs = new Rect(vw / 2f - 260, 68, 520, 30);
            GUI.Box(cs, "", panel); blockers.Add(cs);
            GUI.Label(new Rect(cs.x, cs.y + 3, cs.width, 24),
                "20-minute challenge   " + (left / 60) + ":" + (left % 60).ToString("00") + " left   score " + Fmt(Mathf.RoundToInt(GameState.Score())) + "   seed " + GameState.seed,
                new GUIStyle(cap) { fontSize = 13, alignment = TextAnchor.MiddleCenter });
        }

        // ---- left: advisor cards ----
        float cy = 78;
        for (int i = 0; i < cards.Count; i++)
        {
            Rect card = new Rect(10, cy, 310, 78);
            GUI.Box(card, "", panel); blockers.Add(card);
            GUI.Label(new Rect(card.x + 14, card.y + 8, 280, 18), cards[i][0], cardTitle);
            GUI.Label(new Rect(card.x + 14, card.y + 28, 284, 48), cards[i][1], cardBody);
            cy += 86;
        }

        // ---- bottom: categories ----
        float bw = CatNames.Length * 104 + 16;
        Rect bar = new Rect((vw - bw) / 2f, vh - 74, bw, 64);
        GUI.Box(bar, "", panel); blockers.Add(bar);
        int activeCat = CatOf(GameState.tool);
        for (int i = 0; i < CatNames.Length; i++)
        {
            var r = new Rect(bar.x + 8 + i * 104, bar.y + 8, 100, 48);
            bool sel = activeCat == i;
            // coloured tab strip so categories read at a glance
            GUI.color = CatColours[i];
            GUI.DrawTexture(new Rect(r.x + 12, r.yMax - 6, r.width - 24, 3), texBar);
            GUI.color = Color.white;
            var cs = new GUIStyle(sel ? btnActive : btn); cs.padding.left += 20;
            bool hit = GUI.Button(r, CatNames[i], cs);
            var icon = UiIcons.For(i);
            if (icon != null)
            {
                Color c = CatColours[i]; GUI.color = sel ? Color.white : new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f, 1f);
                GUI.DrawTexture(new Rect(r.x + 9, r.y + 15, 18, 18), icon);
                GUI.color = Color.white;
            }
            if (hit)
            {
                if (sel) Back();
                else
                {
                    GameState.tool = Tool.None;
                    foreach (var ct in CatTools[i]) if (Eras.Unlocked(ct)) { GameState.tool = ct; break; }
                    if (GameState.tool == Tool.None) GameState.Toast("Nothing here yet in the " + Eras.List[Eras.Current].name.ToLowerInvariant() + " era");
                }
            }
        }

        // ---- undo and hint ----
        var ub = new Rect(bar.xMax + 8, bar.y + 4, 74, 28);
        var hb = new Rect(bar.xMax + 8, bar.y + 34, 74, 28);
        blockers.Add(new Rect(ub.x, ub.y, ub.width, hb.yMax - ub.y));
        if (GUI.Button(ub, "Undo", btn)) DoUndo();
        if (GUI.Button(hb, "Hint", btn)) ShowHint();

        // ---- sub-palette for the active category ----
        if (activeCat >= 0 && CatTools[activeCat].Length > 1)
        {
            var items = CatTools[activeCat];
            float iw = items.Length >= 8 ? 140 : 124;          // long menus get wider buttons so names and prices fit
            float pw = items.Length * iw + 16;
            Rect pal = new Rect((vw - pw) / 2f, bar.y - 62, pw, 54);
            GUI.Box(pal, "", panel); blockers.Add(pal);
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rect(pal.x + 8 + i * iw, pal.y + 7, iw - 4, 40);
                bool sel = GameState.tool == items[i];
                string txt = ToolLabel(items[i]);
                if (items[i] == Tool.Residential || items[i] == Tool.Commercial || items[i] == Tool.Industrial)
                {
                    float dem = items[i] == Tool.Residential ? GameState.demandR : items[i] == Tool.Commercial ? GameState.demandC : GameState.demandI;
                    txt += dem > 0.35f ? "\n<size=10>wanted!</size>" : dem < -0.2f ? "\n<size=10>enough</size>" : "";
                }
                if (GameState.IsService(items[i]))
                {
                    int req = ServiceSystem.RequiredPop(items[i]);
                    txt += " <size=10>" + Money.Format(ServiceSystem.Get(items[i]).cost) + "</size>";
                    if (req > GameState.population && !GameState.demo) txt += "\n<size=10>needs " + Fmt(req) + " residents</size>";
                }
                GUI.color = ToolColour(items[i]);
                GUI.DrawTexture(new Rect(r.x + 8, r.y + 15, 10, 10), texBar);
                GUI.color = Color.white;
                // locked tools are shown greyed out, with the requirement, before you try to place them
                bool locked = (GameState.IsService(items[i]) && !GameState.demo && ServiceSystem.RequiredPop(items[i]) > GameState.population) || !Eras.Unlocked(items[i]);
                if (!Eras.Unlocked(items[i])) { int a = Eras.ArrivesIn(items[i]); txt = ToolLabel(items[i]) + "\n<size=10>from " + (a >= 0 ? Eras.List[a].start.ToString() : "?") + "</size>"; }
                GUI.enabled = !locked;
                if (GUI.Button(r, "      " + txt, sel ? btnActive : btn)) Toggle(items[i]);
                GUI.enabled = true;
            }
        }

        DrawToolPanel(vw, vh, bar);
        DrawInspector(vw);
        DrawBanner(vw);

        // ---- toast + hint ----
        if (Time.unscaledTime < GameState.toastUntil)
        {
            var tr = new Rect(vw / 2f - 260, 76, 520, 38);
            GUI.color = new Color(0, 0, 0, 0.35f);
            GUI.Label(new Rect(tr.x + 1.5f, tr.y + 1.5f, tr.width, tr.height), GameState.toast, toast);
            GUI.color = Color.white;
            GUI.Label(tr, GameState.toast, toast);
        }
        // the keys, kept clear of the tool bar: the long list when there is room, else the essentials
        string keys = "WASD move   Q/E rotate   wheel zoom   right-click cancel   space pause   C curves   G grid snap   F5 save   F9 load";
        float room = (vw - (CatNames.Length * 104 + 16)) / 2f - 16f;
        if (hint.CalcSize(new GUIContent(keys)).x > room) keys = "WASD move · Q/E rotate · wheel zoom · space pause";
        if (hint.CalcSize(new GUIContent(keys)).x > room) keys = "WASD · Q/E · wheel · space";
        GUI.color = new Color(0, 0, 0, 0.5f);
        GUI.Label(new Rect(13, vh - 25, room, 20), keys, hint);
        GUI.color = Color.white;
        GUI.Label(new Rect(12, vh - 26, room, 20), keys, hint);
        DrawHoverInfo();
    }
}
