using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calendar;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Start page view model showing today's date, upcoming appointments and quick actions.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private const int UpcomingDays = 3;

    private readonly IPersonRepository _people;
    private readonly ICalendarService _calendarService;
    private readonly INavigationService _navigation;
    private readonly IAdminSessionService _adminSession;
    private bool _setupOffered;

    [ObservableProperty]
    private string todayDate = string.Empty;

    [ObservableProperty]
    private string greeting = AppResources.MainGreeting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoAppointments))]
    private IReadOnlyList<Appointment> appointments = Array.Empty<Appointment>();

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    public MainViewModel(
        IPersonRepository people,
        ICalendarService calendarService,
        INavigationService navigation,
        IAdminSessionService adminSession,
        ILogger<MainViewModel> logger)
        : base(logger)
    {
        _people = people;
        _calendarService = calendarService;
        _navigation = navigation;
        _adminSession = adminSession;
    }

    /// <summary>Gets a value indicating whether there are no upcoming appointments to show.</summary>
    public bool HasNoAppointments => Appointments.Count == 0;

    /// <summary>Loads greeting, date and upcoming appointments.</summary>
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

        Appointments = await _calendarService.GetUpcomingAppointmentsAsync(DateTime.Today, UpcomingDays);
    });

    [RelayCommand]
    private Task GoToLogEventAsync() => _navigation.GoToAsync(Routes.LogEvent);

    [RelayCommand]
    private Task GoToRecallAsync() => _navigation.GoToAsync(Routes.Recall);

    [RelayCommand]
    private Task GoToAppointmentsAsync() => _navigation.GoToAsync(Routes.Appointments);

    [RelayCommand]
    private Task GoToListsAsync() => _navigation.GoToAsync(Routes.Lists);
}
