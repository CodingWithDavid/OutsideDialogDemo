using Microsoft.AspNetCore.Components;

namespace TradingDesk.Web.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTradingDesk(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new RiskLimits());
        services.AddSingleton<IDeskChannel, BroadcastDeskChannel>();
        services.AddSingleton<PanelWindowManager>();

        services.AddSingleton<PrimaryDeskState>();
        services.AddSingleton<IPrimaryDesk>(sp => sp.GetRequiredService<PrimaryDeskState>());
        services.AddSingleton<MirrorDeskState>();

        // Each browser window runs its own copy of the app. A window opened on /panel/... is a detached panel and
        // mirrors the main window. Every other window is the main window and owns the live desk.
        services.AddSingleton<IDeskState>(sp =>
        {
            var navigation = sp.GetRequiredService<NavigationManager>();
            var isPanelWindow = navigation.ToBaseRelativePath(navigation.Uri)
                .StartsWith("panel/", StringComparison.OrdinalIgnoreCase);

            return isPanelWindow
                ? sp.GetRequiredService<MirrorDeskState>()
                : sp.GetRequiredService<PrimaryDeskState>();
        });

        return services;
    }
}
