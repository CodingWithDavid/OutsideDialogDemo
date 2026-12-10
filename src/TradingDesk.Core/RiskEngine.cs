namespace TradingDesk.Core;

/// <summary>
/// Turns market and position state into alerts. An alert is raised when a condition becomes true and is not
/// raised again until the condition has cleared, so a persistent breach does not flood the alert panel.
/// </summary>
public sealed class RiskEngine
{
    private readonly RiskLimits _limits;
    private readonly HashSet<string> _firing = new(StringComparer.Ordinal);

    public RiskEngine(RiskLimits limits) => _limits = limits;

    public IReadOnlyList<RiskAlertDraft> Evaluate(IReadOnlyList<Quote> quotes, PositionBook book)
    {
        var drafts = new List<RiskAlertDraft>();
        var prices = quotes.ToDictionary(q => q.Symbol, q => q.Last, StringComparer.OrdinalIgnoreCase);
        var gross = book.GrossExposure(prices);
        var percent = _limits.GrossLimit > 0m ? gross / _limits.GrossLimit * 100m : 0m;

        void Condition(string key, bool active, AlertSeverity severity, string title, string detail)
        {
            if (active && _firing.Add(key))
            {
                drafts.Add(new RiskAlertDraft(key, severity, title, detail));
            }
            else if (!active)
            {
                _firing.Remove(key);
            }
        }

        Condition("limit-breach", percent >= 100m, AlertSeverity.Critical,
            "Gross exposure limit breached",
            $"{Fmt.Money(gross)} against a {Fmt.Money(_limits.GrossLimit)} limit ({Fmt.PctPlain(percent)}).");

        Condition("limit-warn", percent >= _limits.WarnPercent && percent < 100m, AlertSeverity.Warning,
            $"Gross exposure above {Fmt.PctPlain(_limits.WarnPercent)} of limit",
            $"{Fmt.Money(gross)} of {Fmt.Money(_limits.GrossLimit)} used.");

        foreach (var position in book.Open)
        {
            var value = Math.Abs(position.Quantity) * (prices.TryGetValue(position.Symbol, out var p) ? p : position.AverageCost);
            var share = gross > 0m ? value / gross * 100m : 0m;
            Condition($"conc-{position.Symbol}", share >= _limits.ConcentrationPercent, AlertSeverity.Warning,
                $"Concentration in {position.Symbol}",
                $"{Fmt.PctPlain(share)} of gross exposure in one name.");
        }

        foreach (var quote in quotes)
        {
            var key = $"move-{quote.Symbol}";
            var change = quote.ChangePercent;
            var size = Math.Abs(change);
            if (size >= _limits.MovePercent)
            {
                var held = book.QuantityOf(quote.Symbol);
                Condition(key, true, held != 0 ? AlertSeverity.Critical : AlertSeverity.Info,
                    $"{quote.Symbol} moved {Fmt.Pct(change)} from open",
                    held != 0 ? $"You hold {Fmt.Qty(held)} shares." : "Not in your positions.");
            }
            else if (size < _limits.MoveRearmPercent)
            {
                _firing.Remove(key);
            }
            // Between the re-arm and alert thresholds the previous state is kept (hysteresis).
        }

        return drafts;
    }
}
