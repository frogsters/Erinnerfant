using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calendar;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for showing upcoming appointments.
/// </summary>
public partial class AppointmentViewModel : ViewModelBase
{
    private const int UpcomingDays = 7;

    private readonly ICalendarService _calendarService;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoAppointments))]
    private IReadOnlyList<Appointment> appointments = Array.Empty<Appointment>();

    [ObservableProperty]
    private string question = AppResources.AppointmentsQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppointmentViewModel"/> class.
    /// </summary>
    public AppointmentViewModel(
        ICalendarService calendarService,
        INavigationService navigation,
        ILogger<AppointmentViewModel> logger)
        : base(logger)
    {
        _calendarService = calendarService;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether there are no upcoming appointments to show.</summary>
    public bool HasNoAppointments => Appointments.Count == 0;

    /// <summary>Loads the appointments of the coming days.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        Appointments = await _calendarService.GetUpcomingAppointmentsAsync(DateTime.Today, UpcomingDays);
    });

    [RelayCommand]
    private Task BackToMainAsync() => _navigation.GoToAsync(Routes.Main);
}
