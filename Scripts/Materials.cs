using UnityEngine;

/// <summary>
/// Building materials in the 1,000 Years game. Every new building and every upgrade uses its era's recipe (timber and
/// thatch for a Norman cottage, brick, slate and glass for a Victorian terrace, concrete and steel today). The town's
/// own woodcutters, quarries, clay pits, reed beds, kilns and works make them; whatever is short is bought in from
/// outside at a higher price, and if the town can't afford that the building waits. Woodcutters fell the trees around
/// them, quarries need hills and clay pits and reed beds need the river. Other game modes don't use materials.
/// </summary>
public static class Materials
{
    public enum M { Timber, Thatch, Clay, Stone, Lime, Tiles, Brick, Glass, Iron, Slate, Cement, Steel, Coal }
    public const int Count = 13;
    public static readonly string[] Names = { "Timber", "Thatch", "Clay & daub", "Stone", "Lime", "Clay tiles", "Brick", "Glass", "Iron", "Slate", "Cement", "Steel", "Coal" };
    // value of one unit in today's money; imports cost half as much again
    static readonly float[] Value = { 40f, 15f, 10f, 60f, 30f, 35f, 30f, 80f, 90f, 50f, 60f, 120f, 20f };
    const float ImportMarkup = 1.5f, StockCap = 400f;

    public static bool On { get { return Eras.On; } }
    public static readonly float[] stock = new float[Count];
    public static readonly float[] madeToday = new float[Count], usedToday = new float[Count], importedToday = new float[Count];
    public static float importSpend;

    /// <summary>What a building needs, by the era it is built in. Level multiplies; shops and workshops need a bit more.</summary>
    public static float[] Recipe(int era, Tool zone, int level)
    {
        var r = new float[Count];
        void S(M m, float n) { r[(int)m] = n; }
        switch (Mathf.Clamp(era, 0, Eras.Modern))
        {
            case 0: S(M.Timber, 2); S(M.Thatch, 1); S(M.Clay, 1); break;                                       // Norman: wattle and daub, thatch
            case 1: S(M.Timber, 3); S(M.Clay, 2); S(M.Thatch, 1); S(M.Tiles, 1); break;                         // medieval timber frame
            case 2: S(M.Timber, 4); S(M.Clay, 1); S(M.Tiles, 2); S(M.Lime, 1); S(M.Brick, 1); break;            // Tudor: brick chimney, tiles
            case 3: S(M.Brick, 6); S(M.Lime, 2); S(M.Glass, 2); S(M.Tiles, 2); S(M.Stone, 1); break;            // Georgian brick and stone
            case 4: S(M.Brick, 6); S(M.Slate, 2); S(M.Glass, 2); S(M.Iron, 1); break;                           // Victorian terraces
            case 5: S(M.Brick, 5); S(M.Tiles, 2); S(M.Glass, 2); S(M.Cement, 2); break;                         // 20th century
            default:
                if (Future.Timber) { S(M.Timber, 5); S(M.Glass, 4); S(M.Steel, 1); S(M.Cement, 1); }              // engineered timber (2050 on)
                else { S(M.Cement, 5); S(M.Steel, 3); S(M.Glass, 4); }                                              // modern
                break;
        }
        float k = Mathf.Max(1, level) * (zone == Tool.Industrial ? 1.3f : zone == Tool.Commercial ? 1.1f : 1f);
        for (int i = 0; i < Count; i++) r[i] *= k;
        return r;
    }

    /// <summary>Materials for a public building, by its size.</summary>
    public static float[] ServiceRecipe(Tool t)
    {
        var r = Recipe(Eras.Current, Tool.Residential, 1);
        float k = t == Tool.Cathedral ? 20f : ServiceSystem.IsLandmark(t) || t == Tool.TownHall ? 10f : t == Tool.Bridge ? 0f : 4f;
        if (t == Tool.Cathedral) { r[(int)M.Stone] += 40f; r[(int)M.Lime] += 10f; }
        for (int i = 0; i < Count; i++) r[i] *= k;
        return r;
    }

    /// <summary>The cost of buying in what the stores lack, in today's money.</summary>
    public static float ShortfallCost(float[] need)
    {
        float c = 0f;
        for (int i = 0; i < Count; i++) c += Mathf.Max(0f, need[i] - stock[i]) * UnitValue(i) * ImportMarkup * Charters.ImportMult * (i == (int)M.Stone && Charters.Has("Stone town") ? 0.5f : 1f);
        return c;
    }

    /// <summary>The value of a unit, with history: the brick tax (1784-1850) and slate that is dear until the railway brings it.</summary>
    static float UnitValue(int i)
    {
        float v = Value[i];
        if (i == (int)M.Brick && History.BrickTax) v *= 1.35f;
        if (i == (int)M.Slate && !History.Railway) v *= 3f;
        if (i == (int)M.Coal && !History.Railway) v *= 2f;
        return v;
    }

    /// <summary>Takes a recipe from the stores, buying in any shortfall. False (and nothing used) when the town can't pay.</summary>
    public static bool Use(float[] need)
    {
        if (!On) return true;
        float cost = ShortfallCost(need);
        if (cost > GameState.money) return false;
        GameState.money -= cost;
        importSpend += cost;
        for (int i = 0; i < Count; i++)
        {
            float fromStock = Mathf.Min(stock[i], need[i]);
            stock[i] -= fromStock;
            usedToday[i] += need[i];
            importedToday[i] += need[i] - fromStock;
        }
        return true;
    }

    /// <summary>One day's production from the town's yards. Called by the zone system.</summary>
    public static void Produce()
    {
        for (int i = 0; i < Count; i++) { madeToday[i] = 0f; usedToday[i] *= 0.5f; importedToday[i] *= 0.5f; }
        if (!On) return;
        foreach (var s in GameState.services)
        {
            if (!Makes(s.kind, out M a, out M b, out float rate)) continue;
            float f = 1f;
            if (s.kind == Tool.Woodcutter && TreeSystem.Instance != null)
            {
                // fells the trees around it; with none left nearby it runs out of work
                int trees = TreeSystem.Instance.CountNear(s.pos, 70f);
                f = Mathf.Clamp01(trees / 40f) * Laws.TimberMult;
                if (trees > 0) TreeSystem.Instance.FellOne(s.pos, 70f);
            }
            Add(a, rate * f);
            if (b != a) Add(b, rate * 0.6f * f);
        }
        Coal();
        if (Future.Recycling)
            foreach (var s in GameState.services) if (s.kind == Tool.Recycling) { Add(M.Glass, 3f); Add(M.Steel, 2f); }
    }

    /// <summary>
    /// Coal and steam. F: from the 18th century England's kilns, glassworks and foundries were fired with coal, and
    /// from the 1880s coal raised the steam in the generating stations; towns away from the coalfields had it brought
    /// by barge and then by rail. G: from the Georgian era the fired works and (Victorian to 1989) the power station
    /// burn coal each day; a wharf or the railway's coal yard brings it in, and whatever is short is bought at the
    /// import price. Coal is dear before the railway.
    /// </summary>
    static void Coal()
    {
        int era = Eras.Current;
        if (era < Eras.Georgian) return;
        int c = (int)M.Coal;
        foreach (var s in GameState.services)
        {
            if (s.kind == Tool.Wharf && era < Eras.Modern) Add(M.Coal, 8f);
            if (s.kind == Tool.Station && History.Railway) Add(M.Coal, 12f);
        }
        float need = 0f;
        foreach (var s in GameState.services)
        {
            if (s.kind == Tool.Brickworks || s.kind == Tool.Glassworks || s.kind == Tool.Foundry || s.kind == Tool.CementWorks || s.kind == Tool.Kiln) need += 3f;
            if (s.kind == Tool.Power && era >= Eras.Victorian && Eras.Year < 1990) need += 10f;
        }
        if (need <= 0f) return;
        float fromStock = Mathf.Min(stock[c], need);
        stock[c] -= fromStock;
        usedToday[c] += need;
        float shortfall = need - fromStock;
        if (shortfall > 0f)
        {
            float cost = shortfall * UnitValue(c) * ImportMarkup * Charters.ImportMult;
            GameState.money -= cost;
            importSpend += cost;
            importedToday[c] += shortfall;
        }
    }

    static void Add(M m, float n) { stock[(int)m] = Mathf.Min(StockCap, stock[(int)m] + n); madeToday[(int)m] += n; }

    /// <summary>What a yard makes: one main material, sometimes a second.</summary>
    public static bool Makes(Tool t, out M a, out M b, out float rate)
    {
        a = b = M.Timber; rate = 0f;
        switch (t)
        {
            case Tool.Woodcutter: a = b = M.Timber; rate = 6f; return true;
            case Tool.ReedBed: a = b = M.Thatch; rate = 5f; return true;
            case Tool.ClayPit: a = b = M.Clay; rate = 6f; return true;
            case Tool.Quarry: a = b = M.Stone; rate = 5f; return true;
            case Tool.Kiln: a = M.Lime; b = M.Tiles; rate = 5f; return true;
            case Tool.Brickworks: a = M.Brick; b = M.Tiles; rate = 8f; return true;
            case Tool.Glassworks: a = b = M.Glass; rate = 5f; return true;
            case Tool.Foundry: a = M.Iron; b = M.Steel; rate = 5f; return true;
            case Tool.CementWorks: a = M.Cement; b = M.Lime; rate = 7f; return true;
            default: return false;
        }
    }

    public static bool IsYard(Tool t) { return Makes(t, out _, out _, out _); }

    /// <summary>Where a yard can go, beyond the usual rules.</summary>
    public static string SiteProblem(Tool t, Vector3 p)
    {
        if ((t == Tool.ClayPit || t == Tool.ReedBed) && Terra.RiverDist(p.x, p.z) > 80f) return "Must be near the river";
        if (t == Tool.Quarry && Terra.Height(p.x, p.z) < 4f) return "Needs high ground: put it on a hillside";
        if (t == Tool.Woodcutter && TreeSystem.Instance != null && TreeSystem.Instance.CountNear(p, 70f) < 10) return "Needs woodland around it";
        return null;
    }

    public static void Clear()
    {
        for (int i = 0; i < Count; i++) { stock[i] = madeToday[i] = usedToday[i] = importedToday[i] = 0f; }
        importSpend = 0f;
    }

    /// <summary>A new 1,000 Years game starts with a little timber, thatch and clay for the first cottages.</summary>
    public static void StartNew()
    {
        Clear();
        stock[(int)M.Timber] = 30f; stock[(int)M.Thatch] = 15f; stock[(int)M.Clay] = 15f;
    }

    /// <summary>Which materials matter in the current era (for the panel).</summary>
    public static bool InUse(int i)
    {
        var r = Recipe(Eras.Current, Tool.Residential, 1);
        return r[i] > 0f || stock[i] > 0.5f || madeToday[i] > 0f;
    }
}
