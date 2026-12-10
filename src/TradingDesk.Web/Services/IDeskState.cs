namespace TradingDesk.Web.Services;

/// <summary>
/// What the panels need from the desk. In the main window this is the live engine. In a detached window it is a
/// mirror fed by messages from the main window, because each browser window runs its own copy of the app.
/// </summary>
public interface IDeskState
{
    DeskSnapshot Current { get; }

    /// <summary>False when no state has arrived recently, for example after the main window closes.</summary>
    bool IsConnected { get; }

    event Action? Changed;

    Task StartAsync();

    Task AcknowledgeAlertAsync(int alertId);

    Task SelectSymbolAsync(string symbol);
}

/// <summary>Extra capabilities that exist only in the main window, which owns the market feed and positions.</summary>
public interface IPrimaryDesk : IDeskState
{
    bool Paused { get; set; }

    string SelectedSymbol { get; }

    event Action<string>? SymbolSelected;

    IReadOnlyList<Position> Positions { get; }

    IReadOnlyList<BlotterEntry> Blotter { get; }

    decimal UnrealizedPnl { get; }

    decimal LastPrice(string symbol);

    Task SubmitOrderAsync(string symbol, int side, int quantity);
}
