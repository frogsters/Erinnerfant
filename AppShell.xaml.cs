using Erinnerfant.Controls;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Navigation;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;
using Microsoft.Extensions.Logging;

namespace Erinnerfant;

/// <summary>
/// Shell with the bottom navigation bar of the daily main destinations and a flyout menu for all top-level pages. Start is
/// the fixed first tab; the admin chooses and orders up to four more (issue #98).
/// </summary>
public partial class AppShell : Shell
{
    private readonly IFeatureFlagService _features;
    private readonly IBackNavigationCoordinator _back;
    private readonly IBottomNavigationService _bottomNavigation;
    private readonly IExternalAppPolicy _externalApps;
    private readonly IDeviceDialerLauncher _dialer;
    private readonly ILogger<AppShell> _logger;
    private readonly Dictionary<string, ShellSection> _selectableTabs = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="AppShell"/> class.
    /// </summary>
    public AppShell(
        FlyoutViewModel flyout,
        IFeatureFlagService features,
        IHomeNavigationService home,
        IBackNavigationCoordinator back,
        IBottomNavigationService bottomNavigation,
        IExternalAppPolicy externalApps,
        IDeviceDialerLauncher dialer,
        ILogger<AppShell> logger)
    {
        InitializeComponent();
        _features = features;
        _back = back;
        _bottomNavigation = bottomNavigation;
        _externalApps = externalApps;
        _dialer = dialer;
        _logger = logger;

        // Every settings area is a sub-page of the settings start page, so the back button leads to its tiles.
        Routing.RegisterRoute(Routes.SettingsGroup, typeof(SettingsGroupPage));
        Routing.RegisterRoute(Routes.AppearanceSettings, typeof(AppearanceSettingsPage));
        Routing.RegisterRoute(Routes.DashboardWidgetSettings, typeof(DashboardWidgetSettingsPage));
        Routing.RegisterRoute(Routes.Setup, typeof(SetupPage));
        Routing.RegisterRoute(Routes.SecuritySettings, typeof(SecuritySettingsPage));
        Routing.RegisterRoute(Routes.Places, typeof(PlacesPage));
        Routing.RegisterRoute(Routes.PlaceAdd, typeof(PlaceEditPage));
        Routing.RegisterRoute(Routes.Contacts, typeof(ContactsPage));
        Routing.RegisterRoute(Routes.FeatureSettings, typeof(FeatureSettingsPage));
        Routing.RegisterRoute(Routes.KioskSettings, typeof(KioskSettingsPage));
        Routing.RegisterRoute(Routes.QuickLaunchSettings, typeof(QuickLaunchSettingsPage));
        Routing.RegisterRoute(Routes.PhotoSettings, typeof(PhotoSettingsPage));
        Routing.RegisterRoute(Routes.AdminDashboard, typeof(AdminDashboardPage));
        Routing.RegisterRoute(Routes.AdminProfile, typeof(AdminProfilePage));

        Routing.RegisterRoute(Routes.CreateList, typeof(CreateListPage));
        Routing.RegisterRoute(Routes.ListDetail, typeof(ListDetailPage));
        Routing.RegisterRoute(Routes.Clock, typeof(ClockPage));
        Routing.RegisterRoute(Routes.AlarmEdit, typeof(AlarmEditPage));
        Routing.RegisterRoute(Routes.PinEntry, typeof(PinEntryPage));
        Routing.RegisterRoute(Routes.PersonEdit, typeof(PersonEditPage));
        Routing.RegisterRoute(Routes.EmergencySettings, typeof(EmergencySettingsPage));
        Routing.RegisterRoute(Routes.CallNote, typeof(CallNotePage));
        Routing.RegisterRoute(Routes.PlaceEdit, typeof(PlaceEditPage));
        Routing.RegisterRoute(Routes.VehicleEdit, typeof(VehicleEditPage));
        Routing.RegisterRoute(Routes.ContactEdit, typeof(ContactEditPage));
        Routing.RegisterRoute(Routes.PhoneContactEdit, typeof(PhoneContactEditPage));
        Routing.RegisterRoute(Routes.ProactiveSettings, typeof(ProactiveSettingsPage));
        Routing.RegisterRoute(Routes.DemoSettings, typeof(DemoSettingsPage));
        Routing.RegisterRoute(Routes.ScoringRecords, typeof(ScoringRecordsPage));
        Routing.RegisterRoute(Routes.ImagePuzzle, typeof(ImagePuzzlePage));
        Routing.RegisterRoute(Routes.FindHugo, typeof(FindHugoPage));
        Routing.RegisterRoute(Routes.DiceQuiz, typeof(DiceQuizPage));
        Routing.RegisterRoute(Routes.Stroop, typeof(StroopPage));
        Routing.RegisterRoute(Routes.SimonSays, typeof(SimonSaysPage));
        Routing.RegisterRoute(Routes.ReactionTest, typeof(ReactionTestPage));
        Routing.RegisterRoute(Routes.Drawing, typeof(DrawingPage));
        Routing.RegisterRoute(Routes.MorningRoutine, typeof(MorningRoutinePage));
        Routing.RegisterRoute(Routes.MemoryQuiz, typeof(RecallQuizPage));

        FlyoutContent = new FlyoutMenu { BindingContext = flyout };
        Navigated += (_, e) =>
        {
            // The phone entry cannot be cancelled in every case; then the phone app opens and the start page shows again.
            if (IsPhoneTab(e.Current?.Location?.OriginalString))
            {
                _ = OpenPhoneAsync();
                _ = home.GoHomeAsync();
                return;
            }

            flyout.UpdateSelection(CurrentState?.Location?.OriginalString);
            _back.OnNavigated(e.Current?.Location?.OriginalString);

            // Issue #52: choosing the "Start" tab always shows the start page itself, not a sub-page left open earlier.
            if (IsTabSwitch(e.Source) && HomeRoute.IsInStartTab(e.Current?.Location?.OriginalString))
            {
                _ = home.GoHomeAsync();
            }
        };

        Navigating += OnNavigating;

        CollectSelectableTabs();
        ApplyBottomNavigation();

        // The shell lives as long as the app, so the subscriptions do not outlive it.
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(UpdateTabVisibility);
        _bottomNavigation.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(ApplyBottomNavigation);
        _externalApps.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(ApplyBottomNavigation);
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The visible page closes its overlays first and the shell pops a sub-page; only on a top-level page does the
        // back button return to the page the user came from instead of leaving the app (issue #59).
        if (base.OnBackButtonPressed())
        {
            return true;
        }

        return Navigation.ModalStack.Count == 0 && _back.TryHandleBack(CurrentState?.Location?.OriginalString);
    }

    private static bool IsTabSwitch(ShellNavigationSource source) =>
        source is ShellNavigationSource.ShellItemChanged
            or ShellNavigationSource.ShellSectionChanged
            or ShellNavigationSource.ShellContentChanged;

    /// <summary>
    /// Gathers the sections the admin can put into the bottom navigation: the ones declared in the markup, the games page and
    /// the placeholder of the phone entry.
    /// </summary>
    private void CollectSelectableTabs()
    {
        foreach (var item in BottomNavigationMenu.AllItems)
        {
            var route = BottomNavigationMenu.GetRoute(item);
            var section = item == BottomNavigationItem.Phone
                ? CreatePhoneSection()
                : Items.SelectMany(i => i.Items).FirstOrDefault(s => s.Items.Any(c => c.Route == route));
            if (section is null)
            {
                _logger.LogError("The page {Route} for the bottom navigation was not found", route);
                continue;
            }

            _selectableTabs[route] = section;
        }
    }

    private static ShellSection CreatePhoneSection() => new ShellContent
    {
        Title = AppResources.NavPhone,
        Route = Routes.PhoneTab,
        ContentTemplate = new DataTemplate(typeof(PhoneTabPage)),
        Icon = new FontImageSource { FontFamily = Icons.FontAlias, Glyph = Icons.Call }
    };

    /// <summary>
    /// Puts the chosen entries after the start tab in their order. Entries that are not chosen stay reachable as pages without
    /// the bar (the phone entry is left out completely, and in the kiosk mode too); the start tab and the tab the user is on
    /// are left alone as far as possible. A failure is logged and keeps the bar as it is.
    /// </summary>
    private void ApplyBottomNavigation()
    {
        try
        {
            var wanted = BottomNavigationMenu.GetRoutes(_bottomNavigation.Current, _externalApps.AreExternalAppsAllowed)
                .Skip(1)
                .Where(_selectableTabs.ContainsKey)
                .ToList();

            foreach (var (route, section) in _selectableTabs)
            {
                if (wanted.Contains(route))
                {
                    continue;
                }

                if (!ReferenceEquals(section.Parent, MainTabs))
                {
                    // Already a page of its own, or the detached phone entry.
                    if (section.Parent is null && route != Routes.PhoneTab)
                    {
                        Items.Add(section);
                    }

                    continue;
                }

                MainTabs.Items.Remove(section);
                if (route != Routes.PhoneTab)
                {
                    Items.Add(section);
                }
            }

            for (var i = 0; i < wanted.Count; i++)
            {
                var section = _selectableTabs[wanted[i]];
                var position = i + 1;
                if (position < MainTabs.Items.Count && ReferenceEquals(MainTabs.Items[position], section))
                {
                    continue;
                }

                DetachFromShell(section);
                MainTabs.Items.Insert(Math.Min(position, MainTabs.Items.Count), section);
            }

            UpdateTabVisibility();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Applying the bottom navigation failed");
        }
    }

    private void DetachFromShell(ShellSection section)
    {
        switch (section.Parent)
        {
            case ShellItem parent when ReferenceEquals(parent, MainTabs):
                MainTabs.Items.Remove(section);
                break;
            case ShellItem parent:
                Items.Remove(parent);
                parent.Items.Remove(section);
                break;
        }
    }

    /// <summary>The phone entry opens the phone app instead of a page: its navigation is cancelled and the bar keeps its tab.</summary>
    private void OnNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        if (!IsPhoneTab(e.Target?.Location?.OriginalString))
        {
            return;
        }

        if (e.CanCancel)
        {
            e.Cancel();
        }

        _ = OpenPhoneAsync();
    }

    private async Task OpenPhoneAsync()
    {
        if (!_externalApps.AreExternalAppsAllowed)
        {
            return;
        }

        if (!await _dialer.OpenDialerAsync())
        {
            _logger.LogWarning("The phone entry of the bottom navigation could not open the phone app");
        }
    }

    private static bool IsPhoneTab(string? location) =>
        location is not null && location.Trim('/').Split('/', '?')[0] == Routes.PhoneTab;

    /// <summary>Hides the tabs of disabled features; leaving such a page is up to the access coordinator.</summary>
    private void UpdateTabVisibility()
    {
        foreach (var tab in MainTabs.Items)
        {
            tab.IsVisible = tab.Items.All(content => FeatureRoutes.IsAvailable(content.Route, _features));
        }
    }
}
