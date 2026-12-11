using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Start page view model showing today's date, upcoming appointments, the quick actions of the
/// enabled features, the location tracking indicator and a gentle call reminder.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private const int UpcomingDays = 3;

    private readonly IPersonRepository _people;
    private readonly ICalendarService _calendarService;
    private readonly IContactReminderService _contactReminders;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private readonly IFeatureFlagService _features;
    private bool _setupOffered;

    [ObservableProperty]
    private bool isLogEventAvailable;

    [ObservableProperty]
    private bool isRecallAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoAppointmentsHint))]
    private bool isAppointmentsAvailable;

    [ObservableProperty]
    private bool isListsAvailable;

    [ObservableProperty]
    private string todayDate = string.Empty;

    [ObservableProperty]
    private string greeting = AppResources.MainGreeting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoAppointmentsHint))]
    private IReadOnlyList<Appointment> appointments = Array.Empty<Appointment>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasContactReminder))]
    private string? contactReminder;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        IPersonRepository people,
        ICalendarService calendarService,
        IContactReminderService contactReminders,
        INavigationService navigation,
        IAdminSessionService adminSession,
        IFeatureFlagService features,
        TrackingIndicatorViewModel trackingIndicator,
        ILogger<MainViewModel> logger)
        : base(logger)
    {
        TrackingIndicator = trackingIndicator;
        _people = people;
        _calendarService = calendarService;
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

    /// <summary>Gets a value indicating whether the hint about missing upcoming appointments is shown.</summary>
    public bool ShowNoAppointmentsHint => IsAppointmentsAvailable && Appointments.Count == 0;

    /// <summary>Gets a value indicating whether a gentle call reminder is shown.</summary>
    public bool HasContactReminder => !string.IsNullOrEmpty(ContactReminder);

    /// <summary>Loads greeting, date, upcoming appointments and the most due call reminder.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        TodayDate = DateTime.Now.ToString(AppResources.MainDateFormat);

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
                await _navigation.GoToAsync(Routes.Setup);
            }
            else
            {
                await _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.UnlockAdmin, Routes.Setup));
            }

            return;
        }

        RefreshFeatures();
        Appointments = IsAppointmentsAvailable
            ? await _calendarService.GetUpcomingAppointmentsAsync(DateTime.Today, UpcomingDays)
            : Array.Empty<Appointment>();

        // One suggestion at a time keeps the start page calm.
        ContactReminder = (await _contactReminders.GetDueRemindersAsync(maxCount: 1)).FirstOrDefault()?.Text;
    });

    private void RefreshFeatures()
    {
        IsLogEventAvailable = _features.IsEnabled(FeatureNames.DailyLog);
        IsRecallAvailable = _features.IsEnabled(FeatureNames.Recall);
        IsAppointmentsAvailable = _features.IsEnabled(FeatureNames.Appointments);
        IsListsAvailable = _features.IsEnabled(FeatureNames.Lists);
    }

    [RelayCommand]
    private Task GoToLogEventAsync() => _navigation.GoToAsync(Routes.LogEvent);

    [RelayCommand]
    private Task GoToRecallAsync() => _navigation.GoToAsync(Routes.Recall);

    [RelayCommand]
    private Task GoToAppointmentsAsync() => _navigation.GoToAsync(Routes.Appointments);

    [RelayCommand]
    private Task GoToListsAsync() => _navigation.GoToAsync(Routes.Lists);
}
