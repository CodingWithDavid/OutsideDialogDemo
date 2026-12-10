using TradingDesk.Core.Messaging;

namespace TradingDesk.Web.Services;

/// <summary>
/// The live desk, owned by the main window: market feed, positions, risk rules and alert log. It publishes a
/// snapshot on every change so detached panel windows can mirror it, and it executes commands they send back.
/// </summary>
public sealed class PrimaryDeskState : IPrimaryDesk, IDisposable
{
    private readonly IDeskChannel _channel;
    private readonly TimeProvider _time;
    private readonly RiskLimits _limits;
    private readonly MarketSimulator _market;
    private readonly PositionBook _book;
    private readonly RiskEngine _risk;
    private readonly AlertLog _alerts = new();
    private readonly List<BlotterEntry> _blotter = [];
    private readonly CancellationTokenSource _cts = new();
    private bool _started;

    public PrimaryDeskState(IDeskChannel channel, TimeProvider time, RiskLimits limits)
    {
        _channel = channel;
        _time = time;
        _limits = limits;
        _market = new MarketSimulator(MarketSimulator.DefaultSeed(), Random.Shared);
        _book = new PositionBook(MarketSimulator.DefaultPositions());
        _risk = new RiskEngine(limits);
        SelectedSymbol = _market.Quotes[0].Symbol;
        EvaluateRisk();
        Current = BuildSnapshot();
    }

    public DeskSnapshot Current { get; private set; }

    public bool IsConnected => true;

    public bool Paused { get; set; }

    public string SelectedSymbol { get; private set; }

    public IReadOnlyList<Position> Positions => _book.Open;

    public IReadOnlyList<BlotterEntry> Blotter => _blotter;

    public decimal UnrealizedPnl => _book.UnrealizedPnl(Prices());

    public event Action? Changed;

    public event Action<string>? SymbolSelected;

    public async Task StartAsync()
    {
        if (_started) return;
        _started = true;

        _channel.MessageReceived += OnMessageAsync;
        await _channel.StartAsync();
        _ = RunFeedAsync(_cts.Token);
    }

    public decimal LastPrice(string symbol) =>
        _market.Quotes.FirstOrDefault(q => string.Equals(q.Symbol, symbol, StringComparison.OrdinalIgnoreCase))?.Last ?? 0m;

    public async Task SubmitOrderAsync(string symbol, int side, int quantity)
    {
        var price = LastPrice(symbol);
        if (price <= 0m || side is not (1 or -1) || quantity <= 0) return;

        _book.Apply(symbol, side, quantity, price);
        _blotter.Insert(0, new BlotterEntry(_time.GetUtcNow(), side, symbol, quantity, price));
        if (_blotter.Count > 200) _blotter.RemoveAt(_blotter.Count - 1);

        EvaluateRisk();
        await PublishAsync();
    }

    public async Task AcknowledgeAlertAsync(int alertId)
    {
        if (_alerts.Acknowledge(alertId))
        {
            await PublishAsync();
        }
    }

    public Task SelectSymbolAsync(string symbol)
    {
        var known = _market.Quotes.FirstOrDefault(q => string.Equals(q.Symbol, symbol, StringComparison.OrdinalIgnoreCase));
        if (known is not null)
        {
            SelectedSymbol = known.Symbol;
            SymbolSelected?.Invoke(known.Symbol);
        }

        return Task.CompletedTask;
    }

    private async Task RunFeedAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), _time);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                if (Paused) continue;
                _market.Tick();
                EvaluateRisk();
                await PublishAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
    }

    private Task OnMessageAsync(DeskMessage message) => message.Type switch
    {
        DeskMessageTypes.Hello => SendSnapshotAsync(),
        DeskMessageTypes.Acknowledge when message.AlertId is { } id => AcknowledgeAlertAsync(id),
        DeskMessageTypes.SelectSymbol when message.Symbol is { } symbol => SelectSymbolAsync(symbol),
        _ => Task.CompletedTask
    };

    private void EvaluateRisk()
    {
        foreach (var draft in _risk.Evaluate(_market.Quotes, _book))
        {
            _alerts.Add(draft, _time.GetUtcNow());
        }
    }

    private async Task PublishAsync()
    {
        Current = BuildSnapshot();
        Changed?.Invoke();
        await SendSnapshotAsync();
    }

    private Task SendSnapshotAsync() =>
        _channel.SendAsync(new DeskMessage(DeskMessageTypes.Snapshot, Snapshot: Current));

    private DeskSnapshot BuildSnapshot() =>
        new(_market.Quotes, _alerts.Items, _book.GrossExposure(Prices()), _limits.GrossLimit, _time.GetUtcNow());

    private Dictionary<string, decimal> Prices() =>
        _market.Quotes.ToDictionary(q => q.Symbol, q => q.Last, StringComparer.OrdinalIgnoreCase);

    public void Dispose()
    {
        _channel.MessageReceived -= OnMessageAsync;
        _cts.Cancel();
        _cts.Dispose();
    }
}
