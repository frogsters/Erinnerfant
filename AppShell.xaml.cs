using Erinnerfant.Controls;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Home;
using Erinnerfant.Services.Navigation;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;

namespace Erinnerfant;

/// <summary>
/// Shell with the bottom navigation bar of the daily main destinations and a flyout menu for all top-level pages.
/// </summary>
public partial class AppShell : Shell
{
    private readonly IFeatureFlagService _features;
    private readonly IBackNavigationCoordinator _back;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppShell"/> class.
    /// </summary>
    public AppShell(FlyoutViewModel flyout, IFeatureFlagService features, IHomeNavigationService home, IBackNavigationCoordinator back)
    {
        InitializeComponent();
        _features = features;
        _back = back;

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
        Routing.RegisterRoute(Routes.PinEntry, typeof(PinEntryPage));
        Routing.RegisterRoute(Routes.PersonEdit, typeof(PersonEditPage));
        Routing.RegisterRoute(Routes.EmergencySettings, typeof(EmergencySettingsPage));
        Routing.RegisterRoute(Routes.CallNote, typeof(CallNotePage));
        Routing.RegisterRoute(Routes.PlaceEdit, typeof(PlaceEditPage));
        Routing.RegisterRoute(Routes.VehicleEdit, typeof(VehicleEditPage));
        Routing.RegisterRoute(Routes.ContactEdit, typeof(ContactEditPage));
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
            flyout.UpdateSelection(CurrentState?.Location?.OriginalString);
            _back.OnNavigated(e.Current?.Location?.OriginalString);

            // Issue #52: choosing the "Start" tab always shows the start page itself, not a sub-page left open earlier.
            if (IsTabSwitch(e.Source) && HomeRoute.IsInStartTab(e.Current?.Location?.OriginalString))
            {
                _ = home.GoHomeAsync();
            }
        };

        // The shell lives as long as the app, so the subscription does not outlive it.
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(UpdateTabVisibility);
        UpdateTabVisibility();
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

    /// <summary>Hides the tabs of disabled features; leaving such a page is up to the access coordinator.</summary>
    private void UpdateTabVisibility()
    {
        foreach (var tab in MainTabs.Items)
        {
            tab.IsVisible = tab.Items.All(content => FeatureRoutes.IsAvailable(content.Route, _features));
        }
    }
}
