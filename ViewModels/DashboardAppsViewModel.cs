using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The quick-launch apps of the start page (issues #38, #65): the favorites chosen by the admin as tiles in the same
/// text-size dependent columns as the contacts (5/5/4/3/2), as many rows as needed, and the plain button "Alle Apps" that
/// opens the full-screen app drawer with a live search, the row "Zuletzt genutzt" and every approved app from A to Z. The
/// drawer keeps the apps reachable in the simple view and when Erinnerfant is the home app (issue #30). While the kiosk mode
/// is active (<see cref="IExternalAppPolicy"/>, issue #52), no other app is offered at all. Every tile shows the number of
/// new notifications of its app as a badge while the admin did not switch the badges off (issue #65).
/// </summary>
public sealed partial class DashboardAppsViewModel : DashboardWidgetSectionViewModel
{
    /// <summary>Number of recently started apps in the first row of the app drawer (issue #65).</summary>
    public const int RecentAppCount = 4;

    private readonly IQuickLaunchAppSettingsService _quickLaunch;
    private readonly ISettingsService _settings;
    private readonly IInstalledAppCatalog _catalog;
    private readonly IExternalAppLauncher _launcher;
    private readonly IAppUsageHistoryService _usageHistory;
    private readonly IKioskService _kiosk;
    private readonly IExternalAppPolicy _policy;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IUiDispatcher _dispatcher;
    private readonly IAppNotificationBadgeService _badges;
    private HashSet<string> _favorites = new(StringComparer.Ordinal);
    private bool _followsPolicy;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDrawerSearch))]
    [NotifyPropertyChangedFor(nameof(ShowRecentApps))]
    private string drawerSearchText = string.Empty;

    [ObservableProperty]
    private bool hasNoDrawerMatches;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardAppsViewModel"/> class.
    /// </summary>
    public DashboardAppsViewModel(
        IQuickLaunchAppSettingsService quickLaunch,
        ISettingsService settings,
        IInstalledAppCatalog catalog,
        IExternalAppLauncher launcher,
        IAppUsageHistoryService usageHistory,
        IKioskService kiosk,
        IExternalAppPolicy policy,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IUiDispatcher dispatcher,
        IAppNotificationBadgeService badges,
        ILogger<DashboardAppsViewModel> logger)
        : base(logger, settings, dispatcher, ResponsiveGridColumns.Apps)
    {
        _quickLaunch = quickLaunch;
        _settings = settings;
        _catalog = catalog;
        _launcher = launcher;
        _usageHistory = usageHistory;
        _kiosk = kiosk;
        _policy = policy;
        _navigation = navigation;
        _adminSession = adminSession;
        _dispatcher = dispatcher;
        _badges = badges;
    }

    /// <summary>Gets every approved app that is installed, in the order the admin set.</summary>
    public ObservableCollection<DashboardAppTileViewModel> Apps { get; } = new();

    /// <summary>
    /// Gets the favorites of the start page in the order the admin set, in rows of the columns of the text size; there is
    /// no limit, the grid grows by as many rows as needed (issue #65).
    /// </summary>
    public ObservableCollection<AppWidgetRow> Rows { get; } = new();

    /// <summary>Gets the last started approved apps, most recent first, for the row "Zuletzt genutzt" of the app drawer.</summary>
    public ObservableCollection<AppWidgetRow> RecentRows { get; } = new();

    /// <summary>
    /// Gets every approved app matching <see cref="DrawerSearchText"/>, sorted from A to Z, in rows of the same columns for
    /// the app drawer "Alle Apps"; never an app the admin did not approve.
    /// </summary>
    public ObservableCollection<AppWidgetRow> DrawerRows { get; } = new();

    /// <summary>Gets a value indicating whether the app drawer is filtered by a typed name.</summary>
    public bool HasDrawerSearch => !string.IsNullOrWhiteSpace(DrawerSearchText);

    /// <summary>Gets a value indicating whether the row "Zuletzt genutzt" is shown: with a history and while nothing is searched.</summary>
    public bool ShowRecentApps => !HasDrawerSearch && RecentRows.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the section is shown: with apps, or with the hint for the admin to choose some, and
    /// never while the kiosk mode is active.
    /// </summary>
    public bool IsSectionVisible => AreExternalAppsAllowed && (IsAvailable || ShowSetupHint);

    /// <summary>Gets a value indicating whether a calm notice about the last tap is shown.</summary>
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    /// <summary>
    /// Reads the text size again and follows later changes of the text size, the kiosk mode and the notification badges until
    /// <see cref="Deactivate"/>.
    /// </summary>
    public override void Activate()
    {
        base.Activate();
        if (_followsPolicy)
        {
            return;
        }

        _followsPolicy = true;
        _policy.Changed += OnPolicyChanged;
        _badges.BadgesChanged += OnBadgesChanged;
        ApplyBadges();
    }

    /// <summary>Stops following changes of the text size, the kiosk mode and the notification badges.</summary>
    public override void Deactivate()
    {
        base.Deactivate();
        if (!_followsPolicy)
        {
            return;
        }

        _followsPolicy = false;
        _policy.Changed -= OnPolicyChanged;
        _badges.BadgesChanged -= OnBadgesChanged;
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
        _favorites = _quickLaunch.FavoritePackageNames.ToHashSet(StringComparer.Ordinal);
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
        ApplyBadges();

        var missing = entries.Count - Apps.Count;
        if (missing > 0)
        {
            Logger.LogInformation("{Count} chosen quick-launch apps are no longer installed and are left out", missing);
        }

        UpdateVisibility();
    });

    /// <summary>Opens the admin settings where the quick-launch apps are chosen.</summary>
    [RelayCommand]
    private Task OpenSettingsAsync() => RunSafeAsync(() => _navigation.GoToAsync(Routes.SettingsQuickLaunch));

    /// <summary>Hides the app drawer and clears its search, e.g. when the start page is left.</summary>
    public void DismissDrawer()
    {
        IsDrawerOpen = false;
        Notice = null;
        DrawerSearchText = string.Empty;
    }

    /// <summary>Opens the full-screen app drawer "Alle Apps" over the start page, with an empty search.</summary>
    [RelayCommand]
    private void OpenDrawer()
    {
        Notice = null;
        DrawerSearchText = string.Empty;
        IsDrawerOpen = IsAvailable;
    }

    /// <summary>
    /// Follows a swipe on the start page (issue #78): to the left opens the app drawer, to the right closes it. Nothing happens
    /// where the other direction would be needed, or while no app is offered, e.g. in the kiosk mode.
    /// </summary>
    public void HandleSwipe(HorizontalSwipeDirection direction)
    {
        if (direction == HorizontalSwipeDirection.Left && !IsDrawerOpen && IsAvailable)
        {
            OpenDrawer();
        }
        else if (direction == HorizontalSwipeDirection.Right && IsDrawerOpen)
        {
            DismissDrawer();
        }
    }

    /// <summary>Empties the search of the app drawer, so every approved app is shown again.</summary>
    [RelayCommand]
    private void ClearDrawerSearch() => DrawerSearchText = string.Empty;

    partial void OnDrawerSearchTextChanged(string value) => FillDrawerRows();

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
                _usageHistory.RecordLaunch(tile.PackageName);
                FillRecentRows();
                DismissDrawer();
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

    private void OnBadgesChanged(object? sender, EventArgs e) => _dispatcher.Post(ApplyBadges);

    /// <summary>Sets the badge of every tile from the live counts; all 0 while the admin switched the badges off.</summary>
    private void ApplyBadges()
    {
        var counts = _quickLaunch.ShowBadges ? _badges.Counts : null;
        foreach (var tile in Apps)
        {
            tile.BadgeCount = counts?.GetValueOrDefault(tile.PackageName) ?? 0;
        }
    }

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

    /// <inheritdoc />
    protected override void ArrangeRows()
    {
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
        FillColumnRows(Rows, Apps.Where(a => _favorites.Contains(a.PackageName)), GridColumnCount, CreateRow);
        FillRecentRows();
        FillDrawerRows();
    }

    private void FillRecentRows()
    {
        var byPackage = Apps.ToDictionary(a => a.PackageName, StringComparer.Ordinal);
        var recent = AppUsageHistory.SelectRecent(_usageHistory.RecentPackageNames, byPackage.Keys, RecentAppCount);
        FillColumnRows(RecentRows, recent.Select(p => byPackage[p]), GridColumnCount, CreateRow);
        OnPropertyChanged(nameof(ShowRecentApps));
    }

    private void FillDrawerRows()
    {
        var comparer = QuickLaunchPresentation.NameComparer;
        var matches = Apps
            .Where(a => QuickLaunchPresentation.MatchesName(a.Name, DrawerSearchText))
            .OrderBy(a => a.Name, comparer)
            .ThenBy(a => a.PackageName, StringComparer.Ordinal);
        FillColumnRows(DrawerRows, matches, GridColumnCount, CreateRow);
        HasNoDrawerMatches = Apps.Count > 0 && DrawerRows.Count == 0;
    }

    private static AppWidgetRow CreateRow(DashboardAppTileViewModel[] chunk, int columns) => new(chunk, columns);

    private void UpdateVisibility(bool offerSetup = false)
    {
        IsAvailable = Apps.Count > 0;
        ShowSetupHint = !IsAvailable && offerSetup;
        OnPropertyChanged(nameof(IsSectionVisible));

        // Decision (issue #65): the start page shows only the favorites, the simple view none of them; the plain button
        // "Alle Apps" beneath is the only way to the drawer with every approved app and is offered whenever there is one.
        ShowTiles = IsAvailable && !IsSimpleView && Rows.Count > 0;
        ShowDrawerButton = IsAvailable;
        if (!IsAvailable)
        {
            IsDrawerOpen = false;
        }
    }
}
