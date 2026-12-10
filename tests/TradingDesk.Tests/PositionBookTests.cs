using TradingDesk.Core;

namespace TradingDesk.Tests;

public class PositionBookTests
{
    [Fact]
    public void Buy_OpensPositionAtFillPrice()
    {
        var book = new PositionBook();

        book.Apply("AAA", 1, 100, 10m);

        var position = Assert.Single(book.Open);
        Assert.Equal(100, position.Quantity);
        Assert.Equal(10m, position.AverageCost);
    }

    [Fact]
    public void Buy_AddingToLong_AveragesCost()
    {
        var book = new PositionBook();
        book.Apply("AAA", 1, 100, 10m);

        book.Apply("AAA", 1, 100, 20m);

        var position = Assert.Single(book.Open);
        Assert.Equal(200, position.Quantity);
        Assert.Equal(15m, position.AverageCost);
    }

    [Fact]
    public void Sell_AddingToShort_AveragesCost()
    {
        var book = new PositionBook();
        book.Apply("AAA", -1, 100, 10m);

        book.Apply("AAA", -1, 100, 20m);

        var position = Assert.Single(book.Open);
        Assert.Equal(-200, position.Quantity);
        Assert.Equal(15m, position.AverageCost);
    }

    [Fact]
    public void PartialSell_KeepsAverageCost()
    {
        var book = new PositionBook();
        book.Apply("AAA", 1, 100, 10m);

        book.Apply("AAA", -1, 40, 20m);

        var position = Assert.Single(book.Open);
        Assert.Equal(60, position.Quantity);
        Assert.Equal(10m, position.AverageCost);
    }

    [Fact]
    public void SellingMoreThanHeld_FlipsToShortAtFillPrice()
    {
        var book = new PositionBook();
        book.Apply("AAA", 1, 100, 10m);

        book.Apply("AAA", -1, 150, 20m);

        var position = Assert.Single(book.Open);
        Assert.Equal(-50, position.Quantity);
        Assert.Equal(20m, position.AverageCost);
    }

    [Fact]
    public void ClosingPosition_RemovesItFromOpen()
    {
        var book = new PositionBook();
        book.Apply("AAA", 1, 100, 10m);

        book.Apply("AAA", -1, 100, 12m);

        Assert.Empty(book.Open);
        Assert.Equal(0, book.QuantityOf("AAA"));
    }

    [Theory]
    [InlineData(0, 100, 10)]
    [InlineData(2, 100, 10)]
    [InlineData(1, 0, 10)]
    [InlineData(1, -5, 10)]
    [InlineData(1, 100, 0)]
    public void InvalidOrders_Throw(int side, int quantity, int price)
    {
        var book = new PositionBook();

        Assert.Throws<ArgumentOutOfRangeException>(() => book.Apply("AAA", side, quantity, price));
    }

    [Fact]
    public void GrossExposure_SumsAbsoluteValues()
    {
        var book = new PositionBook([new Position("AAA", 100, 10m), new Position("BBB", -50, 20m)]);
        var prices = new Dictionary<string, decimal> { ["AAA"] = 10m, ["BBB"] = 20m };

        Assert.Equal(2000m, book.GrossExposure(prices));
    }

    [Fact]
    public void UnrealizedPnl_CountsLongsAndShorts()
    {
        var book = new PositionBook([new Position("AAA", 100, 10m), new Position("BBB", -50, 20m)]);
        var prices = new Dictionary<string, decimal> { ["AAA"] = 12m, ["BBB"] = 18m };

        // Long gains 100 * 2 = 200, short gains 50 * 2 = 100.
        Assert.Equal(300m, book.UnrealizedPnl(prices));
    }
}
