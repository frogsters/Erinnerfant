using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Default <see cref="IHomeWidgetMigrationService"/> transferring legacy Preferences
/// (<c>dashboard.sectionOrder</c>, <c>dashboard.showAppointments</c>, <c>dashboard.showLists</c>,
/// <c>dashboard.showPlaces</c>, <c>dashboard.showGalleryPhotos</c>, <c>dashboard.showPhoneTile</c>,
/// <c>dashboard.contactIds</c>) into <see cref="HomeWidgetInstance"/> rows while keeping the legacy keys untouched
/// as a downgrade safety net (issues #149, #96).
/// </summary>
public sealed class HomeWidgetMigrationService : IHomeWidgetMigrationService
{
    private readonly IHomeWidgetLayoutRepository _repository;
    private readonly IDashboardSectionOrderService _sectionOrder;
    private readonly IDashboardWidgetSettingsService _widgetSettings;
    private readonly TimeProvider _time;
    private readonly ILogger<HomeWidgetMigrationService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetMigrationService"/> class.
    /// </summary>
    public HomeWidgetMigrationService(
        IHomeWidgetLayoutRepository repository,
        IDashboardSectionOrderService sectionOrder,
        IDashboardWidgetSettingsService widgetSettings,
        ILogger<HomeWidgetMigrationService> logger,
        TimeProvider? time = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _sectionOrder = sectionOrder ?? throw new ArgumentNullException(nameof(sectionOrder));
        _widgetSettings = widgetSettings ?? throw new ArgumentNullException(nameof(widgetSettings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _time = time ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task EnsureMigratedAsync(CancellationToken ct = default)
    {
        if (await _repository.HasAnyAsync(ct).ConfigureAwait(false))
        {
            return;
        }

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (await _repository.HasAnyAsync(ct).ConfigureAwait(false))
            {
                return;
            }

            var migrated = BuildFromLegacy(_sectionOrder.Current, _widgetSettings.Current, _time.GetUtcNow().UtcDateTime);
            await _repository.ReplaceAllAsync(migrated, ct).ConfigureAwait(false);
            _logger.LogInformation("Migrated {Count} legacy start-page sections into HomeWidgetInstance", migrated.Count);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Pure conversion from legacy Preferences into <see cref="HomeWidgetInstance"/> rows.
    /// </summary>
    public static IReadOnlyList<HomeWidgetInstance> BuildFromLegacy(
        IReadOnlyList<DashboardSection> sectionOrder,
        DashboardWidgetSettings settings,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(sectionOrder);
        ArgumentNullException.ThrowIfNull(settings);

        var result = new List<HomeWidgetInstance>
        {
            // Keep "Weiterspielen" right below the fixed Today area as before (visible only when a game is open).
            new()
            {
                Id = Guid.NewGuid(),
                TypeKey = HomeWidgetTypes.GamesContinue,
                Position = 0,
                Size = HomeWidgetSize.Wide,
                IsVisible = true,
                ConfigJson = "{}",
                UpdatedAtUtc = utcNow
            }
        };

        var normalizedOrder = Dashboard.DashboardSectionOrder.Normalize(sectionOrder);
        var pos = 1;
        foreach (var section in normalizedOrder)
        {
            var (typeKey, size, isVisible, configJson) = section switch
            {
                DashboardSection.Contacts => (
                    HomeWidgetTypes.ContactsFavorites,
                    HomeWidgetSize.Wide,
                    true,
                    HomeWidgetConfigSerializer.Serialize(new FavoritesWidgetConfig
                    {
                        ManualOrder = false,
                        OrderedContactIds = settings.SelectedContactIds.Order().ToList(),
                        ShowPhoneTile = settings.ShowPhoneTile
                    })),
                DashboardSection.Places => (
                    HomeWidgetTypes.PlacesMyPlaces,
                    HomeWidgetSize.Wide,
                    settings.ShowPlacesSection,
                    "{}"),
                DashboardSection.Lists => (
                    HomeWidgetTypes.ListsOpen,
                    HomeWidgetSize.Wide,
                    settings.ShowListsSection,
                    "{}"),
                DashboardSection.Appointments => (
                    HomeWidgetTypes.AppointmentsUpcoming,
                    HomeWidgetSize.Wide,
                    settings.ShowAppointmentsWidget,
                    "{}"),
                DashboardSection.GalleryPhotos => (
                    HomeWidgetTypes.GalleriesRotatingPhotos,
                    HomeWidgetSize.Large,
                    settings.ShowGalleryWidget,
                    "{}"),
                DashboardSection.Apps => (
                    HomeWidgetTypes.AppsQuickLaunch,
                    HomeWidgetSize.Wide,
                    true,
                    "{}"),
                _ => (string.Empty, HomeWidgetSize.Wide, false, "{}")
            };

            if (string.IsNullOrEmpty(typeKey))
            {
                continue;
            }

            result.Add(new HomeWidgetInstance
            {
                Id = Guid.NewGuid(),
                TypeKey = typeKey,
                Position = pos++,
                Size = size,
                IsVisible = isVisible,
                ConfigJson = configJson,
                UpdatedAtUtc = utcNow
            });
        }

        return result;
    }
}
