using System.Globalization;

/// <summary>
/// Culture-invariant compact number formatting (1.25K, 3.40M, 1.02B).
/// Invariant culture keeps the English UI consistent on devices set to comma-decimal locales.
/// </summary>
public static class NumberFormatter
{
    private const long BILLION = 1000000000L;
    private const long MILLION = 1000000L;
    private const long COMPACT_FROM = 10000L;

    public static string FormatCompact(long num)
    {
        if (num < 0) return "-" + FormatCompact(-num);
        if (num >= BILLION) return ((double)num / BILLION).ToString("0.00", CultureInfo.InvariantCulture) + "B";
        if (num >= MILLION) return ((double)num / MILLION).ToString("0.00", CultureInfo.InvariantCulture) + "M";
        if (num >= COMPACT_FROM) return (num / 1000d).ToString("0.0", CultureInfo.InvariantCulture) + "K";
        return num.ToString("N0", CultureInfo.InvariantCulture);
    }

    public static string FormatPercent(float ratio)
    {
        return (ratio * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
    }
}
