using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace TradingDesk.Web.Services;

public sealed record PanelDefinition(string Id, string Title, int Width, int Height, bool PreferPictureInPicture, int Offset);

public enum PopOutMode
{
    Auto,
    PictureInPicture,
    Popup
}

public sealed class PopOutOptions
{
    public PopOutMode Mode { get; set; } = PopOutMode.Auto;

    public bool OtherScreen { get; set; }
}

public sealed record PopOutRequest(
    string Id,
    string Title,
    string Route,
    int Width,
    int Height,
    bool PreferPictureInPicture,
    int Offset,
    string Mode,
    bool OtherScreen);

public sealed record PopOutResult(bool Ok, string? Kind, string? Error);

public sealed record WindowCapabilities(bool PictureInPicture, bool MultiScreen, bool SecureContext);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(PopOutRequest))]
[JsonSerializable(typeof(PopOutResult))]
[JsonSerializable(typeof(WindowCapabilities))]
public partial class WindowJsonContext : JsonSerializerContext
{
}

/// <summary>Opens, tracks and closes the browser windows that host detached panels.</summary>
public sealed class PanelWindowManager(IJSRuntime js) : IAsyncDisposable
{
    public static readonly PanelDefinition Watchlist = new("watch", "Watchlist", 360, 460, false, 0);
    public static readonly PanelDefinition Alerts = new("alerts", "Risk alerts", 400, 480, true, 60);

    private readonly Dictionary<string, string> _open = new(StringComparer.Ordinal);
    private IJSObjectReference? _module;
    private DotNetObjectReference<PanelWindowManager>? _self;

    public event Action? Changed;

    public WindowCapabilities Capabilities { get; private set; } = new(false, false, false);

    public bool IsDetached(string panelId) => _open.ContainsKey(panelId);

    public async Task InitializeAsync()
    {
        var module = await ModuleAsync();
        var json = await module.InvokeAsync<string>("capabilities");
        Capabilities = JsonSerializer.Deserialize(json, WindowJsonContext.Default.WindowCapabilities) ?? Capabilities;
        Changed?.Invoke();
    }

    public async Task<PopOutResult> OpenAsync(PanelDefinition panel, PopOutOptions options)
    {
        var module = await ModuleAsync();
        var request = new PopOutRequest(
            panel.Id,
            panel.Title,
            $"panel/{panel.Id}",
            panel.Width,
            panel.Height,
            panel.PreferPictureInPicture,
            panel.Offset,
            options.Mode switch
            {
                PopOutMode.PictureInPicture => "pip",
                PopOutMode.Popup => "popup",
                _ => "auto"
            },
            options.OtherScreen);

        var requestJson = JsonSerializer.Serialize(request, WindowJsonContext.Default.PopOutRequest);
        var resultJson = await module.InvokeAsync<string>("open", requestJson, _self);
        var result = JsonSerializer.Deserialize(resultJson, WindowJsonContext.Default.PopOutResult)
                     ?? new PopOutResult(false, null, "No response from the window host.");

        if (result is { Ok: true, Kind: { } kind })
        {
            _open[panel.Id] = kind;
            Changed?.Invoke();
        }

        return result;
    }

    public async Task CloseAsync(string panelId)
    {
        var module = await ModuleAsync();
        await module.InvokeVoidAsync("close", panelId);
    }

    /// <summary>Called from JavaScript when a detached window is closed, by the user or by us.</summary>
    [JSInvokable]
    public void OnPanelClosed(string panelId)
    {
        if (_open.Remove(panelId))
        {
            Changed?.Invoke();
        }
    }

    private async Task<IJSObjectReference> ModuleAsync()
    {
        _self ??= DotNetObjectReference.Create(this);
        return _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/windowHost.js");
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("closeAll");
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
