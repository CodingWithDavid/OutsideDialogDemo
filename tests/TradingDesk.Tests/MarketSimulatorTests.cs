using TradingDesk.Core;

namespace TradingDesk.Tests;

public class MarketSimulatorTests
{
    [Fact]
    public void DefaultSeed_HasUniqueSymbols()
    {
        var seed = MarketSimulator.DefaultSeed();

        Assert.Equal(8, seed.Count);
        Assert.Equal(seed.Count, seed.Select(q => q.Symbol).Distinct().Count());
    }

    [Fact]
    public void Tick_KeepsOpen_AndRecordsPreviousPrice()
    {
        var simulator = new MarketSimulator(MarketSimulator.DefaultSeed(), new Random(42));
        var before = simulator.Quotes;

        var after = simulator.Tick();

        for (var i = 0; i < before.Count; i++)
        {
            Assert.Equal(before[i].Open, after[i].Open);
            Assert.Equal(before[i].Last, after[i].Previous);
        }
    }

    [Fact]
    public void SameSeed_ProducesSamePrices()
    {
        var a = new MarketSimulator(MarketSimulator.DefaultSeed(), new Random(7));
        var b = new MarketSimulator(MarketSimulator.DefaultSeed(), new Random(7));

        for (var i = 0; i < 50; i++)
        {
            a.Tick();
            b.Tick();
        }

        Assert.Equal(a.Quotes.Select(q => q.Last), b.Quotes.Select(q => q.Last));
    }

    [Fact]
    public void Prices_NeverFallBelowOne()
    {
        var floor = new Quote("LOW", "Low price", 1m, 1m, 1m);
        var simulator = new MarketSimulator([floor], new Random(1));

        for (var i = 0; i < 2_000; i++)
        {
            Assert.True(simulator.Tick()[0].Last >= 1m);
        }
    }
}
