using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.ViewModels.HomeWidgets;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Start page (dashboard) view model: the header with clock and weather, the help strip beneath it, the Today panel
/// (summary of today with the buttons for a note and the diary, issues #53, #60), the task bar (issue #71), the location
/// tracking indicator, a game left in the middle, the favorite contacts and the places (issue #29). The full diary and the
/// open tasks have their own pages in the bottom navigation.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IFeatureFlagService _features;
    private readonly IQuizInvitationService _quizInvitations;
    private readonly WidgetActionMenuViewModel _menus;
    private readonly IDemoHintCycler _demoHints;
    private readonly IHorizontalSwipeSource _swipes;
    private readonly IDrawerDragInput _drawerDrag;
    private readonly ISetupRequirementService _setupRequirement;

    [ObservableProperty]
    private bool isEmergencyHelpAvailable;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        ISetupRequirementService setupRequirement,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        TrackingIndicatorViewModel trackingIndicator,
        EmergencyHelpViewModel emergencyHelp,
        DashboardTodayCardViewModel todayCard,
        OpenGameCardViewModel openGame,
        IQuizInvitationService quizInvitations,
        DashboardHeaderViewModel header,
        DashboardAppearanceViewModel appearance,
        DashboardTaskBarViewModel taskBar,
        DashboardMissedCallsViewModel missedCalls,
        OngoingCallBannerViewModel ongoingCallBanner,
        DashboardSectionLayoutViewModel sectionLayout,
        DashboardContactsViewModel contacts,
        DashboardPlacesViewModel places,
        DashboardListsViewModel lists,
        DashboardAppointmentsViewModel appointments,
        DashboardGalleryWidgetViewModel galleryPhotos,
        DashboardAppsViewModel apps,
        DashboardTamagotchiViewModel tamagotchi,
        DashboardEngagementViewModel engagement,
        HomeWidgetsSectionViewModel homeWidgets,
        WidgetActionMenuViewModel menus,
        IDemoHintCycler demoHints,
        IHorizontalSwipeSource swipes,
        IDrawerDragInput drawerDrag,
        ILogger<MainViewModel> logger)
        : base(logger)
    {
        _demoHints = demoHints;
        _swipes = swipes;
        _drawerDrag = drawerDrag;

        // The start page lives as long as the shell, so the subscription does not outlive it.
        _demoHints.Pulse += (_, _) => MainThread.BeginInvokeOnMainThread(async () => await RefreshDemoAsync());
        TrackingIndicator = trackingIndicator;
        EmergencyHelp = emergencyHelp;
        TodayCard = todayCard;
        OpenGame = openGame;
        Header = header;
        Appearance = appearance;
        TaskBar = taskBar;
        MissedCalls = missedCalls;
        OngoingCallBanner = ongoingCallBanner;
        SectionLayout = sectionLayout;
        Contacts = contacts;
        Places = places;
        Lists = lists;
        Appointments = appointments;
        GalleryPhotos = galleryPhotos;
        Apps = apps;
        TrackSectionVisibility(contacts, places, lists, appointments, galleryPhotos, apps);
        Tamagotchi = tamagotchi;
        Engagement = engagement;
        HomeWidgets = homeWidgets;
        _menus = menus;
        _quizInvitations = quizInvitations;
        _setupRequirement = setupRequirement;
        _navigation = navigation;
        _adminSession = adminSession;
        _features = features;

        // The start page lives as long as the shell, so the subscription does not outlive it.
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(RefreshFeatures);
        RefreshFeatures();

        TaskBar.VisibilityChanged += (_, _) => UpdateEngagementCues();
        OpenGame.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(OpenGameCardViewModel.HasOpenGame))
            {
                UpdateEngagementCues();
            }
        };
        Lists.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DashboardListsViewModel.HasNoOpenLists))
            {
                UpdateEngagementCues();
            }
        };
        Header.ModeChanged += (_, _) => UpdateTamagotchiLayout();

        Appearance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DashboardAppearanceViewModel.Appearance))
            {
                UpdateTamagotchiLayout();
                UpdateEngagementCues();
            }
        };
        UpdateTamagotchiLayout();
    }

    /// <summary>Keeps the section dividers in step with which sections are shown; the sections must already be assigned.</summary>
    private void TrackSectionVisibility(params ObservableObject[] sections)
    {
        SectionLayout.TrackVisibility(IsSectionVisible);
        foreach (var section in sections)
        {
            section.PropertyChanged += (_, _) => SectionLayout.Refresh();
        }
    }

    private bool IsSectionVisible(DashboardSection section) => section switch
    {
        DashboardSection.Contacts => Contacts.IsAvailable,
        DashboardSection.Places => Places.IsAvailable,
        DashboardSection.Lists => Lists.IsAvailable,
        DashboardSection.Appointments => Appointments.IsAvailable,
        DashboardSection.GalleryPhotos => GalleryPhotos.IsAvailable,
        DashboardSection.Apps => Apps.IsSectionVisible,
        _ => false
    };

    /// <summary>Gets the one action sheet of the start page, shared by contacts, places and lists (issue #64).</summary>
    public WidgetActionMenuViewModel Menus => _menus;

    /// <summary>Gets the location tracking indicator, shown while positions are recorded.</summary>
    public TrackingIndicatorViewModel TrackingIndicator { get; }

    /// <summary>Gets the red help button with its undo countdown and confirmation.</summary>
    public EmergencyHelpViewModel EmergencyHelp { get; }

    /// <summary>Gets the Today panel with the summary of today and the buttons for a note and the diary (issues #53, #60).</summary>
    public DashboardTodayCardViewModel TodayCard { get; }

    /// <summary>Gets the card of a game left in the middle.</summary>
    public OpenGameCardViewModel OpenGame { get; }

    /// <summary>Gets the header with clock, date and weather that collapses while scrolling.</summary>
    public DashboardHeaderViewModel Header { get; }

    /// <summary>Gets the decorations, the help strip style and whether animations run.</summary>
    public DashboardAppearanceViewModel Appearance { get; }

    /// <summary>Gets the task bar beneath the Today panel with the open tasks and the progress of today (issue #71).</summary>
    public DashboardTaskBarViewModel TaskBar { get; }

    /// <summary>Gets the missed-call hint at the top of the start page (issue #116).</summary>
    public DashboardMissedCallsViewModel MissedCalls { get; }

    /// <summary>Gets the green status banner shown while a phone call is running (issue #134).</summary>
    public OngoingCallBannerViewModel OngoingCallBanner { get; }

    /// <summary>Gets the rows of the sections in the order chosen by the admin (issue #72).</summary>
    public DashboardSectionLayoutViewModel SectionLayout { get; }

    /// <summary>Gets the favorite contacts as round avatars.</summary>
    public DashboardContactsViewModel Contacts { get; }

    /// <summary>Gets the place tiles.</summary>
    public DashboardPlacesViewModel Places { get; }

    /// <summary>Gets the open lists section of the start page (issue #11).</summary>
    public DashboardListsViewModel Lists { get; }

    /// <summary>Gets the optional appointments widget of the start page (issue #100).</summary>
    public DashboardAppointmentsViewModel Appointments { get; }

    /// <summary>Gets the configurable rotating memory photos widget of the start page (issue #128).</summary>
    public DashboardGalleryWidgetViewModel GalleryPhotos { get; }

    /// <summary>Gets the quick-launch apps with their drawer (issue #38).</summary>
    public DashboardAppsViewModel Apps { get; }

    /// <summary>Gets the elephant in the header with its feed overview.</summary>
    public DashboardTamagotchiViewModel Tamagotchi { get; }

    /// <summary>Gets the gentle impulses of the start page (issue #37).</summary>
    public DashboardEngagementViewModel Engagement { get; }

    /// <summary>Gets the configurable dynamic start-page widgets and classic section toggles (issue #149).</summary>
    public HomeWidgetsSectionViewModel HomeWidgets { get; }

    /// <summary>Starts the clock and follows settings and hints while the start page is shown.</summary>
    public void Activate()
    {
        SectionLayout.Refresh();
        Appearance.Activate();
        _swipes.Swiped -= OnSwiped;
        _swipes.Swiped += OnSwiped;
        Contacts.Activate();
        Places.Activate();
        Lists.Activate();
        Appointments.Activate();
        GalleryPhotos.Activate();
        Apps.Activate();
        HomeWidgets.Activate();
        UpdateTamagotchiLayout();
        TaskBar.Activate();
        MissedCalls.Activate();
        Header.Start();
        _demoHints.Start();
    }

    /// <summary>Stops the clock, closes open menus and stops following changes when the start page is left.</summary>
    public void Deactivate()
    {
        _swipes.Swiped -= OnSwiped;
        _menus.CloseAll();
        _demoHints.Stop();
        Tamagotchi.CloseFeedCommand.Execute(null);
        Header.Stop();
        TaskBar.Deactivate();
        MissedCalls.Deactivate();
        Lists.DismissOverlay();
        Apps.DismissDrawer();
        Engagement.Deactivate();
        Contacts.Deactivate();
        Places.Deactivate();
        Lists.Deactivate();
        Appointments.Deactivate();
        GalleryPhotos.Deactivate();
        Apps.Deactivate();
        HomeWidgets.Deactivate();
        Appearance.Deactivate();
    }

    /// <summary>Loads the sections, the Today panel and the task bar and delivers help requests kept offline.</summary>
    /// <summary>Opens the own clock with the alarms; a tap on the start page clock (issue #106).</summary>
    [RelayCommand]
    private Task OpenClockAsync() => _navigation.PushAsync(Routes.Clock);

    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var setupOffer = await _setupRequirement.GetOfferAsync();
        if (setupOffer != SetupOffer.None)
        {
            // Setup belongs to the admin tier: the caregiver unlocks it, or creates the admin PIN first.
            // The one-time re-run after an update opens the assistant prefilled, with "keep previous settings".
            var setupRoute = setupOffer == SetupOffer.Reonboarding
                ? $"{Routes.SettingsSetup}?{SetupViewModel.ModeQueryKey}={SetupViewModel.ReonboardingMode}"
                : Routes.SettingsSetup;
            if (_adminSession.IsAdminUnlocked)
            {
                await _navigation.GoToAsync(setupRoute);
            }
            else
            {
                await _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, setupRoute));
            }

            return;
        }

        RefreshFeatures();

        // The weather may wait for a position fix, so it starts first and never holds up the rest of the page.
        var weather = Header.RefreshWeatherAsync();

        // Help requests kept offline are delivered as soon as the start page is opened again with internet.
        if (IsEmergencyHelpAvailable)
        {
            await EmergencyHelp.RetryQueuedAsync();
        }

        // The Today panel and the open game card handle their own errors and stay hidden while their feature is off.
        await TodayCard.LoadCommand.ExecuteAsync(null);
        await OpenGame.LoadCommand.ExecuteAsync(null);
        await Task.WhenAll(
            TaskBar.LoadCommand.ExecuteAsync(null),
            Contacts.LoadCommand.ExecuteAsync(null),
            Places.LoadCommand.ExecuteAsync(null),
            Lists.LoadCommand.ExecuteAsync(null),
            Appointments.LoadCommand.ExecuteAsync(null),
            GalleryPhotos.LoadCommand.ExecuteAsync(null),
            Apps.LoadCommand.ExecuteAsync(null),
            Tamagotchi.LoadCommand.ExecuteAsync(null),
            HomeWidgets.LoadAsync(),
            weather);
        await RefreshQuizInvitationAsync();
        UpdateEngagementCues();
    });

    /// <summary>
    /// Follows a swipe of the window while the start page is shown (issue #78): to the left opens the app drawer, to the right
    /// closes it. Does nothing while the action sheet or a list overlay is open. While the start page lets the drawer follow
    /// the finger (issue #156), the drag decides on release and the finished swipe is ignored here.
    /// </summary>
    private void OnSwiped(object? sender, HorizontalSwipeDirection direction)
    {
        if (_drawerDrag.HasHost || _menus.IsOpen || Lists.IsOverlayOpen)
        {
            return;
        }

        Apps.HandleSwipe(direction);
    }

    /// <summary>Greets softly after a longer pause (issue #37); call once the page is loaded.</summary>
    public Task GreetAsync() => Engagement.GreetAsync();

    private void UpdateEngagementCues() => Engagement.UpdateCues(
        Appearance.Appearance.ShowAttentionCues,
        OpenGame.HasOpenGame,
        Lists.IsAvailable && Lists.Lists.Count > 0,
        TaskBar.IsVisible);

    private async Task RefreshQuizInvitationAsync()
    {
        try
        {
            await _quizInvitations.RefreshAsync();
        }
        catch (Exception ex)
        {
            // The invitation is a friendly extra; the start page stays usable without it.
            Logger.LogError(ex, "Refreshing the game invitation failed");
        }
    }

    /// <summary>Reads the elephant, its visitors and the task bar again on a pulse of the demo mode (issue #33).</summary>
    private async Task RefreshDemoAsync()
    {
        try
        {
            await Task.WhenAll(Tamagotchi.LoadCommand.ExecuteAsync(null), TaskBar.LoadCommand.ExecuteAsync(null));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Refreshing the start page in the demo mode failed");
        }
    }

    private void UpdateTamagotchiLayout()
    {
        Tamagotchi.UpdateLayout(Appearance.Appearance, Header.Mode);
        Header.IsWeatherBesideClock = Tamagotchi.WeatherBesideClock;
    }

    private void RefreshFeatures()
    {
        IsEmergencyHelpAvailable = _features.IsEnabled(FeatureNames.EmergencyHelp);
        TodayCard.RefreshAvailability();
    }
}
