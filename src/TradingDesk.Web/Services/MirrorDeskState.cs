using TradingDesk.Core.Messaging;

namespace TradingDesk.Web.Services;

/// <summary>
/// The desk as seen from a detached panel window. It holds no market logic: it shows the latest snapshot sent by
/// the main window and forwards the user's actions back to it.
/// </summary>
public sealed class MirrorDeskState(IDeskChannel channel, TimeProvider time) : IDeskState
{
    private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(5);
    private DateTimeOffset _lastReceived = DateTimeOffset.MinValue;
    private bool _started;

    public DeskSnapshot Current { get; private set; } = DeskSnapshot.Empty;

    public bool IsConnected => time.GetUtcNow() - _lastReceived < StaleAfter;

    public event Action? Changed;

    public async Task StartAsync()
    {
        if (_started) return;
        _started = true;

        channel.MessageReceived += OnMessageAsync;
        await channel.StartAsync();
        await channel.SendAsync(new DeskMessage(DeskMessageTypes.Hello));
    }

    public Task AcknowledgeAlertAsync(int alertId) =>
        channel.SendAsync(new DeskMessage(DeskMessageTypes.Acknowledge, AlertId: alertId));

    public Task SelectSymbolAsync(string symbol) =>
        channel.SendAsync(new DeskMessage(DeskMessageTypes.SelectSymbol, Symbol: symbol));

    private Task OnMessageAsync(DeskMessage message)
    {
        if (message is { Type: DeskMessageTypes.Snapshot, Snapshot: { } snapshot })
        {
            Current = snapshot;
            _lastReceived = time.GetUtcNow();
            Changed?.Invoke();
        }

        return Task.CompletedTask;
    }
}
