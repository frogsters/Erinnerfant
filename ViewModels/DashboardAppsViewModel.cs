using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The quick-launch apps of the start page (issue #38): the apps chosen by the admin as tiles of two, and an app drawer
/// over the start page that keeps them reachable in the simple view and in the kiosk mode (issue #30), where the
/// system app drawer is out of reach.
/// </summary>
public sealed partial class DashboardAppsViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>
    /// Number of app tiles shown on the start page itself. Decision: four tiles (two rows) keep the start page calm;
    /// more apps are always one tap away in the app drawer.
    /// </summary>
    public const int MaxInlineApps = 4;

    private readonly IQuickLaunchAppSettingsService _quickLaunch;
    private readonly ISettingsService _settings;
    private readonly IInstalledAppCatalog _catalog;
    private readonly IExternalAppLauncher _launcher;
    private readonly IKioskService _kiosk;

    [ObservableProperty]
    private bool isSimpleView;

    [ObservableProperty]
    private bool isKioskMode;

    [ObservableProperty]
    private bool showTiles;

    [ObservableProperty]
    private bool showDrawerButton;

    [ObservableProperty]
    private bool isDrawerOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string? notice;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardAppsViewModel"/> class.
    /// </summary>
    public DashboardAppsViewModel(
        IQuickLaunchAppSettingsService quickLaunch,
        ISettingsService settings,
        IInstalledAppCatalog catalog,
        IExternalAppLauncher launcher,
        IKioskService kiosk,
        ILogger<DashboardAppsViewModel> logger)
        : base(logger)
    {
        _quickLaunch = quickLaunch;
        _settings = settings;
        _catalog = catalog;
        _launcher = launcher;
        _kiosk = kiosk;
    }

    /// <summary>Gets every chosen app that is installed, in the order the admin set.</summary>
    public ObservableCollection<DashboardAppTileViewModel> Apps { get; } = new();

    /// <summary>Gets the first <see cref="MaxInlineApps"/> apps in rows of two for the start page.</summary>
    public ObservableCollection<AppWidgetRow> Rows { get; } = new();

    /// <summary>Gets all apps in rows of two for the app drawer.</summary>
    public ObservableCollection<AppWidgetRow> DrawerRows { get; } = new();

    /// <summary>Gets a value indicating whether a calm notice about the last tap is shown.</summary>
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    /// <summary>Loads the chosen apps; apps uninstalled meanwhile are left out, and no choice hides the section.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var configured = _quickLaunch.PackageNames;
        Apps.Clear();
        Rows.Clear();
        DrawerRows.Clear();
        IsSimpleView = _settings.Current.SimpleView;
        IsKioskMode = _kiosk.IsActive || _kiosk.IsDefaultHomeApp;
        if (configured.Count == 0 || !_catalog.IsSupported)
        {
            UpdateVisibility();
            return;
        }

        var installed = await _catalog.GetLaunchableAppsAsync(configured);
        var entries = QuickLaunchEntry.Resolve(configured, installed);
        foreach (var entry in entries)
        {
            if (entry.App is { } app)
            {
                Apps.Add(new DashboardAppTileViewModel(app, LaunchAsync));
            }
        }

        var missing = entries.Count - Apps.Count;
        if (missing > 0)
        {
            Logger.LogInformation("{Count} chosen quick-launch apps are no longer installed and are left out", missing);
        }

        FillRows(Rows, Apps.Take(MaxInlineApps), (left, right) => new AppWidgetRow(left, right));
        FillRows(DrawerRows, Apps, (left, right) => new AppWidgetRow(left, right));
        UpdateVisibility();
    });

    /// <summary>Hides the app drawer, e.g. when the start page is left.</summary>
    public void DismissDrawer()
    {
        IsDrawerOpen = false;
        Notice = null;
    }

    /// <summary>Opens the app drawer over the start page.</summary>
    [RelayCommand]
    private void OpenDrawer()
    {
        Notice = null;
        IsDrawerOpen = IsAvailable;
    }

    /// <summary>Closes the app drawer.</summary>
    [RelayCommand]
    private void CloseDrawer() => DismissDrawer();

    private async Task LaunchAsync(DashboardAppTileViewModel tile)
    {
        Notice = null;
        var result = _launcher.Launch(tile.PackageName);
        switch (result)
        {
            case ExternalAppLaunchResult.Launched:
                IsDrawerOpen = false;
                break;
            case ExternalAppLaunchResult.BlockedByScreenPinning:
                Notice = AppResources.DashboardAppPinnedNotice;
                break;
            case ExternalAppLaunchResult.NotInstalled:
                await LoadAsync();
                Notice = AppResources.DashboardAppNotInstalledNotice;
                break;
            default:
                Notice = AppResources.DashboardAppFailedNotice;
                break;
        }
    }

    private void UpdateVisibility()
    {
        IsAvailable = Apps.Count > 0;

        // Decision: the simple view shows one large "Apps" button instead of tiles, so the start page stays reduced; the
        // kiosk mode always offers the drawer as well, because the system app drawer is out of reach there.
        ShowTiles = IsAvailable && !IsSimpleView;
        ShowDrawerButton = IsAvailable && (IsSimpleView || IsKioskMode || Apps.Count > MaxInlineApps);
        if (!IsAvailable)
        {
            IsDrawerOpen = false;
        }
    }
}
