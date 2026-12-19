using Erinnerfant.Data;
using Erinnerfant.Services.HomeWidgets.Providers;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.DependencyInjection;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Registers the start-page widget repository, catalog, migration service and all 21 built-in widget providers (issue #149).
/// </summary>
public static class HomeWidgetRegistration
{
    /// <summary>Adds all start-page widget services and providers to <paramref name="services"/>.</summary>
    public static IServiceCollection AddHomeWidgets(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IHomeWidgetLayoutRepository, HomeWidgetLayoutRepository>();
        services.AddSingleton<IHomeWidgetMigrationService, HomeWidgetMigrationService>();
        services.AddSingleton<IHomeWidgetCatalog, HomeWidgetCatalog>();
        services.AddSingleton<HomeWidgetsSectionViewModel>();
        services.AddSingleton<IShortcutLauncher, ShortcutLauncher>();
        services.AddSingleton<IHomeShortcutSaver, HomeShortcutSaver>();
        services.AddSingleton<IPendingSharedLinkStore, PendingSharedLinkStore>();
        services.AddSingleton<ISharedLinkCoordinator, SharedLinkCoordinator>();
        services.AddTransient<WebShortcutViewModel>();
        services.AddTransient<SaveWebShortcutViewModel>();
        services.AddTransient<HomeWidgetEditorViewModel>();

        // Classic sections
        services.AddHomeWidget<ContactsFavoritesWidgetProvider>();
        services.AddHomeWidget<PlacesMyPlacesWidgetProvider>();
        services.AddHomeWidget<ListsOpenWidgetProvider>();
        services.AddHomeWidget<AppointmentsUpcomingWidgetProvider>();
        services.AddHomeWidget<GalleriesRotatingPhotosWidgetProvider>();
        services.AddHomeWidget<AppsQuickLaunchWidgetProvider>();
        services.AddHomeWidget<GamesContinueWidgetProvider>();

        // New internal-app widgets & kiosk icon widgets
        services.AddHomeWidget<ClockTimeDateWidgetProvider>();
        services.AddHomeWidget<ClockNextAlarmWidgetProvider>();
        services.AddHomeWidget<WeatherCurrentWidgetProvider>();
        services.AddHomeWidget<PhoneRecentCallsWidgetProvider>();
        services.AddHomeWidget<PhoneDialWidgetProvider>();
        services.AddHomeWidget<TasksOpenWidgetProvider>();
        services.AddHomeWidget<DiaryRecentWidgetProvider>();
        services.AddHomeWidget<AppointmentsNextWidgetProvider>();
        services.AddHomeWidget<ListsSingleWidgetProvider>();
        services.AddHomeWidget<GalleriesSingleWidgetProvider>();
        services.AddHomeWidget<GamesLaunchWidgetProvider>();
        services.AddHomeWidget<GamesOverviewWidgetProvider>();
        services.AddHomeWidget<NewsHeadlinesWidgetProvider>();
        services.AddHomeWidget<IconAppWidgetProvider>();
        services.AddHomeWidget<ShortcutsAppIconsWidgetProvider>();

        return services;
    }
}
