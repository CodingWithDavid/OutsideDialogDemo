using TradingDesk.Core;

namespace TradingDesk.Tests;

public class RiskEngineTests
{
    // Concentration is switched off (101%) in tests that are about something else.
    private static readonly RiskLimits GrossOnly = new(GrossLimit: 1_000m, ConcentrationPercent: 101m);
    private static readonly RiskLimits MovesOnly = new(GrossLimit: 1_000_000m, ConcentrationPercent: 101m);
    private static readonly RiskLimits ConcentrationOnly = new(GrossLimit: 1_000_000m);

    private static Quote Q(string symbol, decimal open, decimal last) => new(symbol, symbol, open, last, open);

    private static PositionBook Book(string symbol, int quantity) => new([new Position(symbol, quantity, 100m)]);

    [Fact]
    public void BelowWarningThreshold_RaisesNothing()
    {
        var engine = new RiskEngine(GrossOnly);

        var drafts = engine.Evaluate([Q("AAA", 100m, 100m)], Book("AAA", 7)); // 700 of 1000

        Assert.Empty(drafts);
    }

    [Fact]
    public void WarningLevel_RaisesWarningOnlyOnce()
    {
        var engine = new RiskEngine(GrossOnly);
        var quotes = new[] { Q("AAA", 100m, 100m) };

        var first = engine.Evaluate(quotes, Book("AAA", 8)); // 800 = 80%
        var second = engine.Evaluate(quotes, Book("AAA", 8));

        var draft = Assert.Single(first);
        Assert.Equal("limit-warn", draft.Key);
        Assert.Equal(AlertSeverity.Warning, draft.Severity);
        Assert.Empty(second);
    }

    [Fact]
    public void BreachLevel_RaisesCriticalAndNoWarning()
    {
        var engine = new RiskEngine(GrossOnly);

        var drafts = engine.Evaluate([Q("AAA", 100m, 100m)], Book("AAA", 11)); // 1100 = 110%

        var draft = Assert.Single(drafts);
        Assert.Equal("limit-breach", draft.Key);
        Assert.Equal(AlertSeverity.Critical, draft.Severity);
    }

    [Fact]
    public void ConditionThatClears_CanRaiseAgain()
    {
        var engine = new RiskEngine(GrossOnly);
        var quotes = new[] { Q("AAA", 100m, 100m) };

        Assert.Single(engine.Evaluate(quotes, Book("AAA", 8)));
        Assert.Empty(engine.Evaluate(quotes, Book("AAA", 5)));   // cleared
        var again = engine.Evaluate(quotes, Book("AAA", 8));     // back above 80%

        Assert.Single(again);
    }

    [Fact]
    public void LargeShareOfExposure_RaisesConcentrationWarning()
    {
        var engine = new RiskEngine(ConcentrationOnly);
        var quotes = new[] { Q("AAA", 100m, 100m), Q("BBB", 100m, 100m) };
        var book = new PositionBook([new Position("AAA", 8, 100m), new Position("BBB", 2, 100m)]);

        var drafts = engine.Evaluate(quotes, book);

        var draft = Assert.Single(drafts);
        Assert.Equal("conc-AAA", draft.Key);
        Assert.Equal(AlertSeverity.Warning, draft.Severity);
    }

    [Fact]
    public void BigMoveInHeldSymbol_IsCritical()
    {
        var engine = new RiskEngine(MovesOnly);

        var drafts = engine.Evaluate([Q("AAA", 100m, 103m)], Book("AAA", 1));

        Assert.Contains(drafts, d => d.Key == "move-AAA" && d.Severity == AlertSeverity.Critical);
    }

    [Fact]
    public void BigMoveInSymbolNotHeld_IsInfo()
    {
        var engine = new RiskEngine(MovesOnly);

        var drafts = engine.Evaluate([Q("AAA", 100m, 97m), Q("BBB", 100m, 100m)], Book("BBB", 1));

        Assert.Contains(drafts, d => d.Key == "move-AAA" && d.Severity == AlertSeverity.Info);
    }

    [Fact]
    public void MoveAlert_RearmsOnlyAfterPriceReturnsBelowRearmThreshold()
    {
        var engine = new RiskEngine(MovesOnly);
        var book = Book("AAA", 1);

        Assert.Contains(engine.Evaluate([Q("AAA", 100m, 103m)], book), d => d.Key == "move-AAA");
        // 2% is between the re-arm (1.5%) and alert (2.5%) thresholds: still firing, so nothing new.
        Assert.DoesNotContain(engine.Evaluate([Q("AAA", 100m, 102m)], book), d => d.Key == "move-AAA");
        Assert.DoesNotContain(engine.Evaluate([Q("AAA", 100m, 103m)], book), d => d.Key == "move-AAA");
        // 1% is below the re-arm threshold, which clears the condition.
        Assert.DoesNotContain(engine.Evaluate([Q("AAA", 100m, 101m)], book), d => d.Key == "move-AAA");
        Assert.Contains(engine.Evaluate([Q("AAA", 100m, 103m)], book), d => d.Key == "move-AAA");
    }
}
