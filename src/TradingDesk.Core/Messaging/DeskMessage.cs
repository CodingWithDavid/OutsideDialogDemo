using System.Text.Json.Serialization;

namespace TradingDesk.Core.Messaging;

/// <summary>
/// A message sent between the main trading desk window and a detached panel window over a BroadcastChannel.
/// </summary>
public sealed record DeskMessage(
    string Type,
    DeskSnapshot? Snapshot = null,
    int? AlertId = null,
    string? Symbol = null,
    string? Panel = null);

public static class DeskMessageTypes
{
    /// <summary>Main window to panels: the latest desk state.</summary>
    public const string Snapshot = "snapshot";

    /// <summary>Panel to main window: a panel has opened and wants the current state now.</summary>
    public const string Hello = "hello";

    /// <summary>Panel to main window: acknowledge the alert with the given id.</summary>
    public const string Acknowledge = "ack";

    /// <summary>Panel to main window: the user picked a symbol in the watchlist.</summary>
    public const string SelectSymbol = "select";
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(DeskMessage))]
public partial class DeskJsonContext : JsonSerializerContext
{
}
