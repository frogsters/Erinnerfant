using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Start page view model: the greeting, the action to log what happened, the red help button, the location
/// tracking indicator, a gentle call reminder and the diary timeline, followed by the quick actions of the
/// enabled features.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IPersonRepository _people;
    private readonly IContactReminderService _contactReminders;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IFeatureFlagService _features;
    private bool _setupOffered;

    [ObservableProperty]
    private bool isLogEventAvailable;

    [ObservableProperty]
    private bool isAppointmentsAvailable;

    [ObservableProperty]
    private bool isListsAvailable;

    [ObservableProperty]
    private bool isEmergencyHelpAvailable;

    [ObservableProperty]
    private string greeting = AppResources.MainGreeting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasContactReminder))]
    private string? contactReminder;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        IPersonRepository people,
        IContactReminderService contactReminders,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        TrackingIndicatorViewModel trackingIndicator,
        DiaryTimelineViewModel timeline,
        EmergencyHelpViewModel emergencyHelp,
        ILogger<MainViewModel> logger)
        : base(logger)
    {
        TrackingIndicator = trackingIndicator;
        Timeline = timeline;
        EmergencyHelp = emergencyHelp;
        _people = people;
        _contactReminders = contactReminders;
        _navigation = navigation;
        _adminSession = adminSession;
        _features = features;

        // The start page lives as long as the shell, so the subscription does not outlive it.
        _features.FlagsChanged += (_, _) => MainThread.BeginInvokeOnMainThread(RefreshFeatures);
        RefreshFeatures();
    }

    /// <summary>Gets the location tracking indicator, shown while positions are recorded.</summary>
    public TrackingIndicatorViewModel TrackingIndicator { get; }

    /// <summary>Gets the diary timeline showing one day at a time.</summary>
    public DiaryTimelineViewModel Timeline { get; }

    /// <summary>Gets the red help button with its undo countdown and confirmation.</summary>
    public EmergencyHelpViewModel EmergencyHelp { get; }

    /// <summary>Gets a value indicating whether a gentle call reminder is shown.</summary>
    public bool HasContactReminder => !string.IsNullOrEmpty(ContactReminder);

    /// <summary>Loads the greeting, the most due call reminder and the shown day of the timeline.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var person = await _people.GetPrimaryPersonAsync();
        Greeting = person is null
            ? AppResources.MainGreeting
            : string.Format(AppResources.MainGreetingWithName, person.Name);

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

        // Help requests kept offline are delivered as soon as the start page is opened again with internet.
        if (IsEmergencyHelpAvailable)
        {
            await EmergencyHelp.RetryQueuedAsync();
        }

        // One suggestion at a time keeps the start page calm.
        ContactReminder = (await _contactReminders.GetDueRemindersAsync(maxCount: 1)).FirstOrDefault()?.Text;

        // The timeline handles its own errors, so a failing source never hides the rest of the page.
        await Timeline.LoadCommand.ExecuteAsync(null);
    });

    private void RefreshFeatures()
    {
        IsLogEventAvailable = _features.IsEnabled(FeatureNames.DailyLog);
        IsAppointmentsAvailable = _features.IsEnabled(FeatureNames.Appointments);
        IsListsAvailable = _features.IsEnabled(FeatureNames.Lists);
        IsEmergencyHelpAvailable = _features.IsEnabled(FeatureNames.EmergencyHelp);
    }

    [RelayCommand]
    private Task GoToLogEventAsync() => _navigation.GoToAsync(Routes.LogEvent);

    [RelayCommand]
    private Task GoToAppointmentsAsync() => _navigation.GoToAsync(Routes.Appointments);

    [RelayCommand]
    private Task GoToListsAsync() => _navigation.GoToAsync(Routes.Lists);
}
