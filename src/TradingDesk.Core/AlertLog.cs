namespace TradingDesk.Core;

/// <summary>Keeps the most recent alerts, newest first, and tracks acknowledgement.</summary>
public sealed class AlertLog
{
    private readonly List<RiskAlert> _items = [];
    private readonly int _capacity;
    private int _nextId;

    public AlertLog(int capacity = 40)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
    }

    public IReadOnlyList<RiskAlert> Items => _items.ToArray();

    public int ActiveCount => _items.Count(a => !a.Acknowledged);

    public RiskAlert Add(RiskAlertDraft draft, DateTimeOffset at)
    {
        var alert = new RiskAlert(++_nextId, draft.Key, draft.Severity, draft.Title, draft.Detail, at, false);
        _items.Insert(0, alert);
        if (_items.Count > _capacity)
        {
            _items.RemoveAt(_items.Count - 1);
        }

        return alert;
    }

    /// <summary>Marks an alert acknowledged. Returns false if the id is unknown or already acknowledged.</summary>
    public bool Acknowledge(int id)
    {
        var index = _items.FindIndex(a => a.Id == id);
        if (index < 0 || _items[index].Acknowledged) return false;

        _items[index] = _items[index] with { Acknowledged = true };
        return true;
    }
}
