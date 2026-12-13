using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the settings start page: one compact tile per settings area. Areas of disabled features
/// are hidden, and every area opens only while the admin tier is unlocked.
/// </summary>
public partial class SettingsViewModel : AdminViewModelBase
{
    private const int TilesPerRow = 2;

    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IReadOnlyList<SettingsTileViewModel> _allTiles;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    public SettingsViewModel(
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<SettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _features = features;
        _navigation = navigation;
        _allTiles = new[]
        {
            Tile(Routes.AppearanceSettings, AppResources.SettingsTileAppearance, AppResources.SettingsTileAppearanceHint, Icons.Settings),
            Tile(Routes.DashboardWidgetSettings, AppResources.SettingsTileDashboard, AppResources.SettingsTileDashboardHint, Icons.Home),
            Tile(Routes.SecuritySettings, AppResources.SettingsTileSecurity, AppResources.SettingsTileSecurityHint, Icons.Security),
            Tile(Routes.EmergencySettings, AppResources.SettingsTileEmergency, AppResources.SettingsTileEmergencyHint, Icons.Emergency),
            Tile(Routes.Contacts, AppResources.SettingsTileContacts, AppResources.SettingsTileContactsHint, Icons.Contacts),
            Tile(Routes.Places, AppResources.SettingsTilePlaces, AppResources.SettingsTilePlacesHint, Icons.Place),
            Tile(Routes.ProactiveSettings, AppResources.SettingsTileProactive, AppResources.SettingsTileProactiveHint, Icons.Notifications),
            Tile(Routes.FeatureSettings, AppResources.SettingsTileFeatures, AppResources.SettingsTileFeaturesHint, Icons.Features),
            Tile(Routes.PhotoSettings, AppResources.SettingsTilePhotos, AppResources.SettingsTilePhotosHint, Icons.PhotoLibrary),
            Tile(Routes.KioskSettings, AppResources.SettingsTileKiosk, AppResources.SettingsTileKioskHint, Icons.Kiosk),
            Tile(Routes.QuickLaunchSettings, AppResources.SettingsTileQuickLaunch, AppResources.SettingsTileQuickLaunchHint, Icons.Apps),
            Tile(Routes.DemoSettings, AppResources.SettingsTileDemo, AppResources.SettingsTileDemoHint, Icons.PlayCircle),
            Tile(Routes.AdminDashboard, AppResources.SettingsTileMetrics, AppResources.SettingsTileMetricsHint, Icons.Metrics),
            Tile(Routes.Setup, AppResources.SettingsTileSetup, AppResources.SettingsTileSetupHint, Icons.Setup)
        };
    }

    /// <summary>Gets the tiles of the available settings areas.</summary>
    public ObservableCollection<SettingsTileViewModel> Tiles { get; } = new();

    /// <summary>Gets the <see cref="Tiles"/> arranged in rows of two, which is what the page shows.</summary>
    public ObservableCollection<SettingsTileRowViewModel> TileRows { get; } = new();

    /// <summary>Shows the tiles of all areas whose feature is enabled; called whenever the page appears.</summary>
    [RelayCommand]
    private void Load()
    {
        ErrorMessage = null;
        try
        {
            var available = _allTiles.Where(t => FeatureRoutes.IsAvailable(t.Route, _features)).ToList();
            Tiles.Clear();
            TileRows.Clear();
            foreach (var tile in available)
            {
                Tiles.Add(tile);
            }

            foreach (var pair in available.Chunk(TilesPerRow))
            {
                TileRows.Add(new SettingsTileRowViewModel(pair[0], pair.Length > 1 ? pair[1] : null));
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Loading the settings areas failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private SettingsTileViewModel Tile(string route, string title, string description, string glyph) =>
        new(route, title, description, glyph, OpenAsync);

    private Task OpenAsync(string route) => RunAdminAsync(() => _navigation.PushAsync(route), nameof(OpenAsync));
}
