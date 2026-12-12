using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The quick-launch apps of the start page (issue #38): the apps chosen by the admin as tiles in the same text-size
/// dependent columns as the contacts (5/5/4/3/2), and an app drawer over the start page that keeps them reachable in the simple view and when Erinnerfant is the home
/// app (issue #30). While the kiosk mode is active (<see cref="IExternalAppPolicy"/>, issue #52), no other app is offered at all.
/// </summary>
public sealed partial class DashboardAppsViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>
    /// Number of tile rows shown on the start page itself. Decision: two rows keep the start page calm; more apps are
    /// always one tap away in the app drawer.
    /// </summary>
    public const int MaxInlineRows = 2;

    private readonly IQuickLaunchAppSettingsService _quickLaunch;
    private readonly ISettingsService _settings;
    private readonly IInstalledAppCatalog _catalog;
    private readonly IExternalAppLauncher _launcher;
    private readonly IKioskService _kiosk;
    private readonly IExternalAppPolicy _policy;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IUiDispatcher _dispatcher;
    private bool _isActive;
    private int _columns;

    [ObservableProperty]
    private bool isSimpleView;

    [ObservableProperty]
    private bool isHomeApp;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSectionVisible))]
    private bool areExternalAppsAllowed = true;

    [ObservableProperty]
    private bool showTiles;

    [ObservableProperty]
    private bool showDrawerButton;

    [ObservableProperty]
    private bool isDrawerOpen;

    [ObservableProperty]
    private bool showSetupHint;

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
        IExternalAppPolicy policy,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IUiDispatcher dispatcher,
        ILogger<DashboardAppsViewModel> logger)
        : base(logger)
    {
        _quickLaunch = quickLaunch;
        _settings = settings;
        _catalog = catalog;
        _launcher = launcher;
        _kiosk = kiosk;
        _policy = policy;
        _navigation = navigation;
        _adminSession = adminSession;
        _dispatcher = dispatcher;
        _columns = ResponsiveGridColumns.Apps.GetColumns(settings.Current.TextScale);
    }

    /// <summary>Gets every chosen app that is installed, in the order the admin set.</summary>
    public ObservableCollection<DashboardAppTileViewModel> Apps { get; } = new();

    /// <summary>Gets the first <see cref="MaxInlineRows"/> rows of apps for the start page, in the columns of the text size.</summary>
    public ObservableCollection<AppWidgetRow> Rows { get; } = new();

    /// <summary>Gets all apps in rows of the same columns for the app drawer.</summary>
    public ObservableCollection<AppWidgetRow> DrawerRows { get; } = new();

    /// <summary>Gets the number of apps shown on the start page itself: <see cref="MaxInlineRows"/> full rows.</summary>
    public int MaxInlineApps => _columns * MaxInlineRows;

    /// <summary>
    /// Gets a value indicating whether the section is shown: with apps, or with the hint for the admin to choose some, and
    /// never while the kiosk mode is active.
    /// </summary>
    public bool IsSectionVisible => AreExternalAppsAllowed && (IsAvailable || ShowSetupHint);

    /// <summary>Gets a value indicating whether a calm notice about the last tap is shown.</summary>
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    /// <summary>Reads the text size again and follows later changes of the text size and the kiosk mode until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        RefreshColumns();
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _settings.Changed += OnSettingsChanged;
        _policy.Changed += OnPolicyChanged;
    }

    /// <summary>Stops following changes of the text size and the kiosk mode.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _settings.Changed -= OnSettingsChanged;
        _policy.Changed -= OnPolicyChanged;
    }

    /// <summary>
    /// Loads the chosen apps; apps uninstalled meanwhile are left out. Without a choice the section stays hidden, except
    /// that an unlocked admin sees a hint where to choose the apps, so the missing tiles are never a mystery. While the kiosk
    /// mode is active nothing is loaded and the whole section stays hidden.
    /// </summary>
    /// <remarks>Only what changed is updated, so unchanged tiles keep their instances when the start page appears again (issue #54).</remarks>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var configured = _quickLaunch.PackageNames;
        IsSimpleView = _settings.Current.SimpleView;
        IsHomeApp = _kiosk.IsDefaultHomeApp;
        if (!RefreshPolicy())
        {
            return;
        }

        if (configured.Count == 0 || !_catalog.IsSupported)
        {
            Show([]);
            UpdateVisibility(offerSetup: _catalog.IsSupported && _adminSession.IsAdminUnlocked);
            return;
        }

        var installed = await _catalog.GetLaunchableAppsAsync(configured);

        // The kiosk mode may have started while the apps were read.
        if (!RefreshPolicy())
        {
            return;
        }

        var entries = QuickLaunchEntry.Resolve(configured, installed);
        var candidates = entries
            .Where(e => e.App is not null)
            .Select(e => new DashboardAppTileViewModel(e.App!, LaunchAsync))
            .ToList();
        Show(DashboardCollectionReconciler.KeepUnchanged(Apps, candidates, (shown, fresh) => shown.ShowsSameAs(fresh)));

        var missing = entries.Count - Apps.Count;
        if (missing > 0)
        {
            Logger.LogInformation("{Count} chosen quick-launch apps are no longer installed and are left out", missing);
        }

        UpdateVisibility();
    });

    /// <summary>Opens the admin settings where the quick-launch apps are chosen.</summary>
    [RelayCommand]
    private Task OpenSettingsAsync() => RunSafeAsync(() => _navigation.GoToAsync(Routes.QuickLaunchSettings));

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
        if (!RefreshPolicy())
        {
            // A tap that was already on its way when the kiosk mode started must not leave the app.
            Logger.LogInformation("Quick-launch app {Package} not started: the kiosk mode is active", tile.PackageName);
            return;
        }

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

    private void OnSettingsChanged(object? sender, AppSettings e) => _dispatcher.Post(RefreshColumns);

    private void OnPolicyChanged(object? sender, EventArgs e) => _dispatcher.Post(() =>
    {
        if (RefreshPolicy())
        {
            LoadCommand.Execute(null);
        }
    });

    /// <summary>Reads the kiosk state; while other apps are not allowed, empties and hides the section and the drawer.</summary>
    /// <returns><c>true</c> if other apps may be offered.</returns>
    private bool RefreshPolicy()
    {
        AreExternalAppsAllowed = _policy.AreExternalAppsAllowed;
        if (AreExternalAppsAllowed)
        {
            return true;
        }

        Show([]);
        UpdateVisibility();
        return false;
    }

    private void RefreshColumns()
    {
        var columns = ResponsiveGridColumns.Apps.GetColumns(_settings.Current.TextScale);
        if (columns == _columns)
        {
            return;
        }

        _columns = columns;
        FillGridRows();
        UpdateVisibility(ShowSetupHint);
    }

    private void Show(IReadOnlyList<DashboardAppTileViewModel> apps)
    {
        DashboardCollectionReconciler.Reconcile(Apps, apps);
        FillGridRows();
    }

    private void FillGridRows()
    {
        FillColumnRows(Rows, Apps.Take(MaxInlineApps), _columns, (chunk, columns) => new AppWidgetRow(chunk, columns));
        FillColumnRows(DrawerRows, Apps, _columns, (chunk, columns) => new AppWidgetRow(chunk, columns));
    }

    private void UpdateVisibility(bool offerSetup = false)
    {
        IsAvailable = Apps.Count > 0;
        ShowSetupHint = !IsAvailable && offerSetup;
        OnPropertyChanged(nameof(IsSectionVisible));

        // Decision: the simple view shows one large "Apps" button instead of tiles, so the start page stays reduced; the
        // drawer is always offered when Erinnerfant is the home app, because the system app drawer is out of reach there.
        ShowTiles = IsAvailable && !IsSimpleView;
        ShowDrawerButton = IsAvailable && (IsSimpleView || IsHomeApp || Apps.Count > MaxInlineApps);
        if (!IsAvailable)
        {
            IsDrawerOpen = false;
        }
    }
}
