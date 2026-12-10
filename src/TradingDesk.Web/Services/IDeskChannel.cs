using TradingDesk.Core.Messaging;

namespace TradingDesk.Web.Services;

/// <summary>Message pipe between the app's browser windows.</summary>
public interface IDeskChannel
{
    event Func<DeskMessage, Task>? MessageReceived;

    Task StartAsync();

    Task SendAsync(DeskMessage message);
}
