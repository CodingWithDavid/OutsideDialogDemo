using System.Text.Json.Serialization;

namespace TradingDesk.Core;

/// <summary>A simulated market quote. Open is the reference price for the day.</summary>
public sealed record Quote(string Symbol, string Name, decimal Open, decimal Last, decimal Previous)
{
    [JsonIgnore] public decimal ChangePercent => Open == 0m ? 0m : (Last / Open - 1m) * 100m;
    [JsonIgnore] public decimal Delta => Last - Previous;
}

/// <summary>A signed position. Positive quantity is long, negative is short.</summary>
public sealed record Position(string Symbol, int Quantity, decimal AverageCost);

public enum AlertSeverity
{
    Info,
    Warning,
    Critical
}

/// <summary>An alert the risk engine wants raised. The alert log assigns the id and timestamp.</summary>
public sealed record RiskAlertDraft(string Key, AlertSeverity Severity, string Title, string Detail);

public sealed record RiskAlert(
    int Id,
    string Key,
    AlertSeverity Severity,
    string Title,
    string Detail,
    DateTimeOffset At,
    bool Acknowledged);

/// <summary>Thresholds used by the risk engine.</summary>
public sealed record RiskLimits(
    decimal GrossLimit = 900_000m,
    decimal WarnPercent = 80m,
    decimal ConcentrationPercent = 40m,
    decimal MovePercent = 2.5m,
    decimal MoveRearmPercent = 1.5m);

public sealed record BlotterEntry(DateTimeOffset At, int Side, string Symbol, int Quantity, decimal Price);

/// <summary>Everything a detached panel needs to draw itself. The main window publishes one per tick.</summary>
public sealed record DeskSnapshot(
    IReadOnlyList<Quote> Quotes,
    IReadOnlyList<RiskAlert> Alerts,
    decimal GrossExposure,
    decimal GrossLimit,
    DateTimeOffset At)
{
    [JsonIgnore] public decimal ExposurePercent => GrossLimit == 0m ? 0m : GrossExposure / GrossLimit * 100m;
    [JsonIgnore] public int ActiveAlerts => Alerts.Count(a => !a.Acknowledged);

    public static DeskSnapshot Empty { get; } = new([], [], 0m, 0m, DateTimeOffset.MinValue);
}
