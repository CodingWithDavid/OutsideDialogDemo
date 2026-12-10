using System.Globalization;

namespace TradingDesk.Core;

/// <summary>Culture-independent formatting so output is identical in the browser, in tests and in every window.</summary>
public static class Fmt
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string Money(decimal value) =>
        (value < 0m ? "-$" : "$") + Math.Abs(value).ToString("N0", Culture);

    public static string Price(decimal value) => value.ToString("N2", Culture);

    public static string Qty(int value) => value.ToString("N0", Culture);

    public static string Pct(decimal value) => (value > 0m ? "+" : "") + value.ToString("N2", Culture) + "%";

    public static string PctPlain(decimal value) => value.ToString("N0", Culture) + "%";
}
