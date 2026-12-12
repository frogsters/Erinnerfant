using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Start page (dashboard) view model: the header with clock and weather, the help strip beneath it, the Today card
/// (diary widget with the invitation to log what happened, issue #53), the stacked hints, the greeting, the location
/// tracking indicator, a game left in the middle, the favorite contacts and the places (issue #29). The full diary has its own page in the
/// bottom navigation.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IFeatureFlagService _features;
    private readonly IQuizInvitationService _quizInvitations;
    private readonly AnchoredMenuCoordinator _menus;
    private readonly IDemoHintCycler _demoHints;
    private readonly TimeProvider _timeProvider;
    private string? _greetingName;
    private bool _setupOffered;

    [ObservableProperty]
    private bool isEmergencyHelpAvailable;

    [ObservableProperty]
    private string greeting = DashboardGreeting.For(DateTime.Now, null);

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        IPersonRepository people,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        TrackingIndicatorViewModel trackingIndicator,
        EmergencyHelpViewModel emergencyHelp,
        DiaryWidgetViewModel diaryWidget,
        DashboardTodayCardViewModel todayCard,
        OpenGameCardViewModel openGame,
        IQuizInvitationService quizInvitations,
        DashboardHeaderViewModel header,
        DashboardAppearanceViewModel appearance,
        HeadsUpStackViewModel headsUp,
        DashboardContactsViewModel contacts,
        DashboardPlacesViewModel places,
        DashboardListsViewModel lists,
        DashboardAppsViewModel apps,
        DashboardTamagotchiViewModel tamagotchi,
        DashboardEngagementViewModel engagement,
        AnchoredMenuCoordinator menus,
        IDemoHintCycler demoHints,
        TimeProvider timeProvider,
        ILogger<MainViewModel> logger)
        : base(logger)
    {
        _demoHints = demoHints;

        // The start page lives as long as the shell, so the subscription does not outlive it.
        _demoHints.Pulse += (_, _) => MainThread.BeginInvokeOnMainThread(async () => await RefreshDemoAsync());
        TrackingIndicator = trackingIndicator;
        EmergencyHelp = emergencyHelp;
        DiaryWidget = diaryWidget;
        TodayCard = todayCard;
        OpenGame = openGame;
        Header = header;
        Appearance = appearance;
        HeadsUp = headsUp;
        Contacts = contacts;
        Places = places;
        Lists = lists;
        Apps = apps;
        Tamagotchi = tamagotchi;
        Engagement = engagement;
        _menus = menus;
        _quizInvitations = quizInvitations;
        _people = people;
        _navigation = navigation;
        _adminSession = adminSession;
        _features = features;
        _timeProvider = timeProvider;

        // The start page lives as long as the shell, so the subscription does not outlive it.
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(RefreshFeatures);
        RefreshFeatures();

        HeadsUp.HasNoticesChanged += (_, hasNotices) =>
        {
            Header.UpdateNotices(hasNotices);
            UpdateEngagementCues();
        };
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
        Tamagotchi.InvitationAccepted += async (_, invitation) => await Engagement.AcceptAsync(invitation);
        Header.ModeChanged += (_, _) => UpdateTamagotchiLayout();

        // The header clock ticks every minute, so the greeting follows the time of day while the page stays open.
        Header.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DashboardHeaderViewModel.TimeText))
            {
                UpdateGreeting();
            }
        };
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

    /// <summary>Gets the location tracking indicator, shown while positions are recorded.</summary>
    public TrackingIndicatorViewModel TrackingIndicator { get; }

    /// <summary>Gets the red help button with its undo countdown and confirmation.</summary>
    public EmergencyHelpViewModel EmergencyHelp { get; }

    /// <summary>Gets the optional diary widget with the summary of one day.</summary>
    public DiaryWidgetViewModel DiaryWidget { get; }

    /// <summary>Gets the invitation of the Today card, which joins the diary widget beneath the help strip (issue #53).</summary>
    public DashboardTodayCardViewModel TodayCard { get; }

    /// <summary>Gets the card of a game left in the middle.</summary>
    public OpenGameCardViewModel OpenGame { get; }

    /// <summary>Gets the header with clock, date and weather that collapses while scrolling.</summary>
    public DashboardHeaderViewModel Header { get; }

    /// <summary>Gets the decorations, the help strip style and whether animations run.</summary>
    public DashboardAppearanceViewModel Appearance { get; }

    /// <summary>Gets the stacked hints beneath the header.</summary>
    public HeadsUpStackViewModel HeadsUp { get; }

    /// <summary>Gets the favorite contacts as round avatars.</summary>
    public DashboardContactsViewModel Contacts { get; }

    /// <summary>Gets the place tiles.</summary>
    public DashboardPlacesViewModel Places { get; }

    /// <summary>Gets the open lists section of the start page (issue #11).</summary>
    public DashboardListsViewModel Lists { get; }

    /// <summary>Gets the quick-launch apps with their drawer (issue #38).</summary>
    public DashboardAppsViewModel Apps { get; }

    /// <summary>Gets the elephant in the header with its feed overview.</summary>
    public DashboardTamagotchiViewModel Tamagotchi { get; }

    /// <summary>Gets the gentle impulses of the start page (issue #37).</summary>
    public DashboardEngagementViewModel Engagement { get; }

    /// <summary>Starts the clock and follows settings and hints while the start page is shown.</summary>
    public void Activate()
    {
        Appearance.Activate();
        Contacts.Activate();
        Apps.Activate();
        UpdateTamagotchiLayout();
        HeadsUp.Activate();
        Header.Start();
        _demoHints.Start();
    }

    /// <summary>Stops the clock, closes open menus and stops following changes when the start page is left.</summary>
    public void Deactivate()
    {
        _menus.CloseAll();
        _demoHints.Stop();
        Tamagotchi.CloseFeedCommand.Execute(null);
        Header.Stop();
        HeadsUp.Deactivate();
        Lists.DismissOverlay();
        Apps.DismissDrawer();
        Engagement.Deactivate();
        Contacts.Deactivate();
        Apps.Deactivate();
        Appearance.Deactivate();
    }

    /// <summary>Loads the greeting and the diary widget and delivers help requests kept offline.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var person = await _people.GetPrimaryPersonAsync();
        _greetingName = person?.Name;
        UpdateGreeting();

        if (person is null && !_setupOffered)
        {
            // Setup belongs to the admin tier: the caregiver unlocks it, or creates the admin PIN first.
            _setupOffered = true;
            if (_adminSession.IsAdminUnlocked)
            {
                await _navigation.GoToAsync(Routes.SettingsSetup);
            }
            else
            {
                await _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.SettingsSetup));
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

        // The widget and the open game card handle their own errors and stay hidden while their feature is off.
        await Task.WhenAll(DiaryWidget.LoadCommand.ExecuteAsync(null), TodayCard.LoadCommand.ExecuteAsync(null));
        await OpenGame.LoadCommand.ExecuteAsync(null);
        await Task.WhenAll(
            HeadsUp.LoadCommand.ExecuteAsync(null),
            Contacts.LoadCommand.ExecuteAsync(null),
            Places.LoadCommand.ExecuteAsync(null),
            Lists.LoadCommand.ExecuteAsync(null),
            Apps.LoadCommand.ExecuteAsync(null),
            Tamagotchi.LoadCommand.ExecuteAsync(null),
            weather);
        await RefreshQuizInvitationAsync();
        Tamagotchi.SetInvitation(await Engagement.GetInvitationAsync());
        UpdateEngagementCues();
    });

    /// <summary>Greets softly after a longer pause (issue #37); call once the page is loaded.</summary>
    public Task GreetAsync() => Engagement.GreetAsync();

    private void UpdateEngagementCues() => Engagement.UpdateCues(
        Appearance.Appearance.ShowAttentionCues,
        OpenGame.HasOpenGame,
        Lists.IsAvailable && Lists.Lists.Count > 0,
        HeadsUp.HasNotices);

    private void UpdateGreeting() => Greeting = DashboardGreeting.For(_timeProvider.GetLocalNow().DateTime, _greetingName);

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

    /// <summary>Reads the elephant, its visitors and the hints again on a pulse of the demo mode (issue #33).</summary>
    private async Task RefreshDemoAsync()
    {
        try
        {
            await Task.WhenAll(Tamagotchi.LoadCommand.ExecuteAsync(null), HeadsUp.LoadCommand.ExecuteAsync(null));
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
        DiaryWidget.RefreshAvailability();
        TodayCard.RefreshAvailability();
    }
}
