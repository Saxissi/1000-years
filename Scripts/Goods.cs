using UnityEngine;

/// <summary>
/// Goods and supply chains. Industry makes five kinds of goods; each kind of shop needs some of them.
/// What the town can't make itself is imported (it costs money every day); what it makes too much of
/// is exported (it earns money). New industry specialises in whatever the shops are shortest of.
/// </summary>
public static class Goods
{
    public const int Food = 0, Drinks = 1, Bread = 2, Wares = 3, Fuel = 4, N = 5;
    public static readonly string[] Names = { "Food", "Drinks", "Bread & cakes", "Goods", "Fuel" };
    public static readonly string[] Makers = { "Food plant", "Brewery", "Bakery works", "Factory", "Fuel depot" };
    static readonly float[] Price = { 0.10f, 0.13f, 0.11f, 0.15f, 0.16f };      // € per unit, per day

    // kinds of shop (the building's seed % 8 says which; 6 and 7 are offices)
    public const int Supermarket = 0, Pub = 1, Cafe = 2, Bakery = 3, Petrol = 4, Store = 5, Office = 6;
    public static readonly string[] ShopNames = { "Supermarket", "Pub", "Café", "Bakery", "Petrol & EV station", "Shop", "Offices" };

    public static readonly float[] produced = new float[N], needed = new float[N];
    public static float importCost, exportIncome, localShare = 1f;
    public static readonly int[] shopCount = new int[7], industryCount = new int[N];

    /// <summary>What a business was called in its time (supermarket, pub, cafe, bakery, petrol, store, office).</summary>
    public static string PeriodShopName(int kind, int era)
    {
        kind = Mathf.Clamp(kind, 0, ShopNames.Length - 1);
        if (era <= 2) return new[] { "Chandler's", "Alehouse", "Cookshop", "Bakehouse", "Woodmonger", "Shop", "Scrivener's" }[kind];
        if (era == 3) return new[] { "Grocer's", "Inn", "Coffee house", "Baker's", "Coal merchant", "Shop", "Bank" }[kind];
        if (era == 4) return new[] { "Grocer's", "Public house", "Tea room", "Baker's", "Coal merchant", "Shop", "Bank" }[kind];
        return ShopNames[kind];
    }

    public static int ShopKind(int seed) { int k = Mathf.Abs(seed) % 8; return k >= 6 ? Office : k; }
    public static int IndustryKind(int seed) { return Mathf.Abs(seed) % N; }

    /// <summary>A seed that encodes a kind (seed % mod == kind), so saves need no extra field.</summary>
    public static int SeedFor(int kind, int mod) { return Random.Range(0, 100000) * mod + kind; }

    /// <summary>How much of each good one job in this kind of shop sells a day.</summary>
    public static float Need(int shopKind, int good)
    {
        switch (shopKind)
        {
            case Supermarket: return good == Food ? 1.0f : good == Wares ? 0.4f : 0f;
            case Pub: return good == Drinks ? 1.2f : good == Food ? 0.2f : 0f;
            case Cafe: return good == Bread ? 0.7f : good == Drinks ? 0.4f : 0f;
            case Bakery: return good == Bread ? 1.2f : 0f;
            case Petrol: return good == Fuel ? 1.4f : 0f;
            case Store: return good == Wares ? 1.0f : 0f;
            default: return 0f;   // offices sell services, not goods
        }
    }

    /// <summary>Kind of shop for a new lot: a mix that suits the district.</summary>
    public static int PickShop(int district, bool nearOthers)
    {
        // weights: supermarket, pub, cafe, bakery, petrol, store, office
        float[] w = district == 0 ? new[] { 1.2f, 1.6f, 1.8f, 1.4f, 0.3f, 1.6f, 0.6f }    // old town: pubs, cafés, little shops
                  : district == 1 ? new[] { 1.6f, 1.0f, 1.0f, 1.2f, 0.9f, 1.0f, 0.4f }    // garden quarter: everyday needs
                  : district == 2 ? new[] { 1.4f, 1.6f, 1.6f, 1.6f, 0.5f, 2.0f, 0.5f }    // market quarter: lots of shops
                  : new[] { 1.0f, 0.6f, 1.2f, 0.6f, 0.8f, 1.0f, 2.6f };                   // modern quarter: offices
        float sum = 0f; foreach (var x in w) sum += x;
        float pick = Random.value * sum;
        for (int i = 0; i < w.Length; i++) { pick -= w[i]; if (pick <= 0f) return i; }
        return Store;
    }

    /// <summary>New industry makes what is most lacking (with a little randomness).</summary>
    public static int PickIndustry()
    {
        int best = Random.Range(0, N); float bestGap = -1e9f;
        for (int g = 0; g < N; g++)
        {
            float gap = needed[g] - produced[g] + Random.value * 4f;
            if (gap > bestGap) { bestGap = gap; best = g; }
        }
        return best;
    }

    /// <summary>Called by the zone system once a day with the totals it counted.</summary>
    public static void Settle()
    {
        importCost = exportIncome = 0f;
        float need = 0f, local = 0f;
        for (int g = 0; g < N; g++)
        {
            float gap = needed[g] - produced[g];
            if (gap > 0f) importCost += gap * Price[g];
            else exportIncome += -gap * Price[g] * 0.5f;          // selling to other towns pays less
            need += needed[g];
            local += Mathf.Min(needed[g], produced[g]);
        }
        localShare = need <= 0f ? 1f : local / need;
    }

    /// <summary>The good with the biggest import share (for the trade advisor), or -1.</summary>
    public static int WorstShortage(out float share)
    {
        int worst = -1; share = 0f;
        for (int g = 0; g < N; g++)
        {
            if (needed[g] < 8f) continue;
            float s = Mathf.Clamp01((needed[g] - produced[g]) / needed[g]);
            if (s > share) { share = s; worst = g; }
        }
        return worst;
    }

    public static void Clear()
    {
        for (int g = 0; g < N; g++) { produced[g] = needed[g] = 0f; industryCount[g] = 0; }
        for (int i = 0; i < shopCount.Length; i++) shopCount[i] = 0;
    }
}
