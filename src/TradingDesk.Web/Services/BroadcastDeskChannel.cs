using System.Text.Json;
using Microsoft.JSInterop;
using TradingDesk.Core.Messaging;

namespace TradingDesk.Web.Services;

/// <summary>IDeskChannel backed by the browser's BroadcastChannel API.</summary>
public sealed class BroadcastDeskChannel(IJSRuntime js) : IDeskChannel, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private DotNetObjectReference<BroadcastDeskChannel>? _self;
    private Task? _starting;

    public event Func<DeskMessage, Task>? MessageReceived;

    public Task StartAsync() => _starting ??= StartCoreAsync();

    private async Task StartCoreAsync()
    {
        _module = await js.InvokeAsync<IJSObjectReference>("import", "./js/deskChannel.js");
        _self = DotNetObjectReference.Create(this);
        await _module.InvokeVoidAsync("start", _self);
    }

    public async Task SendAsync(DeskMessage message)
    {
        if (_starting is null) return;
        await _starting;
        var json = JsonSerializer.Serialize(message, DeskJsonContext.Default.DeskMessage);
        await _module!.InvokeVoidAsync("post", json);
    }

    [JSInvokable]
    public async Task OnMessage(string json)
    {
        DeskMessage? message;
        try
        {
            message = JsonSerializer.Deserialize(json, DeskJsonContext.Default.DeskMessage);
        }
        catch (JsonException)
        {
            return; // Ignore anything that is not a desk message.
        }

        if (message is null || MessageReceived is not { } handlers) return;

        foreach (var handler in handlers.GetInvocationList().Cast<Func<DeskMessage, Task>>())
        {
            await handler(message);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("stop");
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The page is already gone.
            }
        }

        _self?.Dispose();
    }
}
