using TradingDesk.Core;

namespace TradingDesk.Tests;

public class AlertLogTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    private static RiskAlertDraft Draft(string key) => new(key, AlertSeverity.Warning, key, "detail");

    [Fact]
    public void Add_AssignsIncreasingIds_NewestFirst()
    {
        var log = new AlertLog();

        log.Add(Draft("a"), Now);
        log.Add(Draft("b"), Now);

        Assert.Equal([2, 1], log.Items.Select(a => a.Id));
    }

    [Fact]
    public void Acknowledge_ReducesActiveCount()
    {
        var log = new AlertLog();
        var first = log.Add(Draft("a"), Now);
        log.Add(Draft("b"), Now);

        var changed = log.Acknowledge(first.Id);

        Assert.True(changed);
        Assert.Equal(1, log.ActiveCount);
        Assert.True(log.Items.Single(a => a.Id == first.Id).Acknowledged);
    }

    [Fact]
    public void Acknowledge_UnknownOrRepeatedId_ReturnsFalse()
    {
        var log = new AlertLog();
        var alert = log.Add(Draft("a"), Now);

        Assert.False(log.Acknowledge(999));
        Assert.True(log.Acknowledge(alert.Id));
        Assert.False(log.Acknowledge(alert.Id));
    }

    [Fact]
    public void Capacity_DropsOldestAlerts()
    {
        var log = new AlertLog(capacity: 3);

        for (var i = 0; i < 5; i++) log.Add(Draft($"k{i}"), Now);

        Assert.Equal([5, 4, 3], log.Items.Select(a => a.Id));
    }

    [Fact]
    public void ZeroCapacity_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AlertLog(0));
    }
}
