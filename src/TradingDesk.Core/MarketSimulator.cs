namespace TradingDesk.Core;

/// <summary>Random-walk price feed for fictional tickers. Not real market data.</summary>
public sealed class MarketSimulator
{
    private readonly List<Quote> _quotes;
    private readonly Random _random;

    public MarketSimulator(IEnumerable<Quote> seed, Random random)
    {
        _quotes = seed.ToList();
        _random = random;
    }

    public IReadOnlyList<Quote> Quotes => _quotes.ToArray();

    /// <summary>Moves every price once and returns the new quotes.</summary>
    public IReadOnlyList<Quote> Tick()
    {
        for (var i = 0; i < _quotes.Count; i++)
        {
            var quote = _quotes[i];
            var move = (_random.NextDouble() - 0.5) * 0.004;
            if (_random.NextDouble() < 0.015)
            {
                move += (_random.NextDouble() < 0.5 ? -1 : 1) * 0.02; // occasional larger jump
            }

            var next = Math.Max(1m, Math.Round(quote.Last * (1m + (decimal)move), 2));
            _quotes[i] = quote with { Previous = quote.Last, Last = next };
        }

        return Quotes;
    }

    public static IReadOnlyList<Quote> DefaultSeed() =>
    [
        Seed("NVLX", "Novalux Systems", 142.30m),
        Seed("ORBT", "Orbit Freight", 58.40m),
        Seed("HRZN", "Horizon Grid", 31.15m),
        Seed("KLRY", "Kilary Biotech", 215.80m),
        Seed("PNDX", "Pandex Retail", 88.60m),
        Seed("LMNR", "Lumenar Optics", 12.75m),
        Seed("TRVN", "Traven Cloud", 304.10m),
        Seed("QSTR", "Questar Energy", 47.90m)
    ];

    public static IReadOnlyList<Position> DefaultPositions() =>
    [
        new("NVLX", 1200, 139.10m),
        new("ORBT", -800, 59.20m),
        new("HRZN", 2500, 30.40m),
        new("KLRY", 600, 211.50m),
        new("PNDX", -1500, 90.10m)
    ];

    private static Quote Seed(string symbol, string name, decimal price) => new(symbol, name, price, price, price);
}
