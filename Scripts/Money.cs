using UnityEngine;

/// <summary>
/// How money is shown. The economy runs in one steady unit (today's value). In the 1,000 Years game every amount is
/// shown at the prices of the year — about £2 for a cottage in 1100, £150 for a Victorian terrace — and, before
/// Decimal Day (15 February 1971), in pounds, shillings and pence (12d = 1s, 20s = £1). Other modes show euros as before.
/// </summary>
public static class Money
{
    // price level by year (today = 1). Rounded from wage and price history and tuned for play; see docs/DESIGN_1000_YEARS.md
    static readonly float[] Years = { 1066, 1300, 1450, 1600, 1700, 1800, 1850, 1900, 1914, 1950, 1971, 1990, 2026 };
    static readonly float[] Level = { 0.00015f, 0.0002f, 0.0003f, 0.0007f, 0.0012f, 0.002f, 0.0025f, 0.0035f, 0.004f, 0.012f, 0.04f, 0.35f, 1f };

    public static float PriceLevel(int year)
    {
        if (year <= Years[0]) return Level[0];
        for (int i = 1; i < Years.Length; i++)
            if (year <= Years[i])
            {
                // prices grow geometrically between the points
                float t = (year - Years[i - 1]) / (Years[i] - Years[i - 1]);
                return Level[i - 1] * Mathf.Pow(Level[i] / Level[i - 1], t);
            }
        return 1f;
    }

    /// <summary>An amount as it would be written at the time.</summary>
    public static string Format(float value)
    {
        if (!Eras.On) return (value < 0f ? "-€" : "€") + Mathf.Abs(Mathf.Round(value)).ToString("N0");
        int year = Eras.Year;
        double v = System.Math.Abs((double)value * PriceLevel(year));
        string sign = value < 0f ? "-" : "";
        if (year >= 1971) return sign + "£" + (v >= 100 ? v.ToString("N0") : v.ToString("N2"));
        // pounds, shillings and pence
        long pence = (long)System.Math.Round(v * 240.0);
        long pounds = pence / 240, shillings = (pence % 240) / 12, d = pence % 12;
        if (pounds >= 1000) return sign + "£" + pounds.ToString("N0");
        if (pounds > 0) return sign + "£" + pounds + (shillings > 0 || d > 0 ? " " + shillings + "s" + (d > 0 ? " " + d + "d" : "") : "");
        if (shillings > 0) return sign + shillings + "s" + (d > 0 ? " " + d + "d" : "");
        return sign + d + "d";
    }

    /// <summary>The currency word for help texts ("€2 a metre" becomes "2d a metre" in Norman times).</summary>
    public static string Per(float value, string unit) { return Format(value) + " " + unit; }
}
