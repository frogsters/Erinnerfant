using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for showing and confirming upcoming appointments.
/// </summary>
public partial class AppointmentViewModel : ObservableObject
{
    private readonly ICalendarService _calendarService;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private IReadOnlyList<Appointment> appointments = Array.Empty<Appointment>();

    [ObservableProperty]
    private string question = AppResources.AppointmentsQuestion;

    public AppointmentViewModel(ICalendarService calendarService, INavigationService navigation)
    {
        _navigation = navigation;
        _calendarService = calendarService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        Appointments = await _calendarService.GetUpcomingAppointmentsAsync(DateTime.Today, 7);
    }

    [RelayCommand]
    private async Task BackToMainAsync()
    {
        await _navigation.GoToAsync(Routes.Main);
    }
}
