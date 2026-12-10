using Microsoft.AspNetCore.Components;
using TradingDesk.Web.Services;

namespace TradingDesk.Web.Components;

/// <summary>Base class for components that redraw whenever the desk state changes.</summary>
public abstract class DeskComponentBase : ComponentBase, IDisposable
{
    [Inject] protected IDeskState Desk { get; set; } = default!;

    protected override void OnInitialized() => Desk.Changed += OnDeskChanged;

    protected virtual void OnDeskChanged() => _ = InvokeAsync(StateHasChanged);

    public virtual void Dispose() => Desk.Changed -= OnDeskChanged;
}
