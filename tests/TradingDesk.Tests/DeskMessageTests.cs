using System.Text.Json;
using TradingDesk.Core;
using TradingDesk.Core.Messaging;

namespace TradingDesk.Tests;

public class DeskMessageTests
{
    [Fact]
    public void SnapshotMessage_SurvivesJsonRoundTrip()
    {
        var at = new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero);
        var snapshot = new DeskSnapshot(
            [new Quote("AAA", "Alpha", 100m, 102.5m, 102m)],
            [new RiskAlert(3, "limit-breach", AlertSeverity.Critical, "Breach", "detail", at, false)],
            850_000m,
            900_000m,
            at);
        var message = new DeskMessage(DeskMessageTypes.Snapshot, Snapshot: snapshot);

        var json = JsonSerializer.Serialize(message, DeskJsonContext.Default.DeskMessage);
        var copy = JsonSerializer.Deserialize(json, DeskJsonContext.Default.DeskMessage);

        Assert.NotNull(copy);
        Assert.Equal(DeskMessageTypes.Snapshot, copy.Type);
        var quote = Assert.Single(copy.Snapshot!.Quotes);
        Assert.Equal(102.5m, quote.Last);
        Assert.Equal(2.5m, quote.ChangePercent);
        var alert = Assert.Single(copy.Snapshot.Alerts);
        Assert.Equal(AlertSeverity.Critical, alert.Severity);
        Assert.Equal(at, alert.At);
        Assert.Equal(1, copy.Snapshot.ActiveAlerts);
    }

    [Fact]
    public void CommandMessage_UsesCamelCaseNames()
    {
        var json = JsonSerializer.Serialize(
            new DeskMessage(DeskMessageTypes.Acknowledge, AlertId: 5), DeskJsonContext.Default.DeskMessage);

        Assert.Contains("\"type\":\"ack\"", json);
        Assert.Contains("\"alertId\":5", json);
    }
}
