using Microsoft.Extensions.DependencyInjection;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// DI registration helpers for start-page widget providers (issue #149).
/// </summary>
public static class HomeWidgetServiceCollectionExtensions
{
    /// <summary>Registers a start-page widget provider in the <see cref="IHomeWidgetCatalog"/>.</summary>
    public static IServiceCollection AddHomeWidget<TProvider>(this IServiceCollection services)
        where TProvider : class, IHomeWidgetProvider
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IHomeWidgetProvider, TProvider>();
        return services;
    }
}
