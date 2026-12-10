using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Main page view model showing today's date, appointments and quick actions.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IDatabaseService _database;
    private readonly ICalendarService _calendarService;

    [ObservableProperty]
    private string todayDate = DateTime.Now.ToString("dddd, dd. MMMM yyyy");

    [ObservableProperty]
    private string greeting = "Guten Tag";

    [ObservableProperty]
    private IReadOnlyList<Appointment> appointments = Array.Empty<Appointment>();

    [ObservableProperty]
    private bool isLoading;

    public MainViewModel(IDatabaseService database, ICalendarService calendarService)
    {
        _database = database;
        _calendarService = calendarService;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var person = await _database.GetPrimaryPersonAsync();
            if (person != null)
            {
                Greeting = $"Guten Tag, {person.Name}";
            }

            Appointments = await _calendarService.GetUpcomingAppointmentsAsync(DateTime.Today, 3);
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task GoToLogEventAsync()
    {
        await Shell.Current.GoToAsync("//LogEventPage");
    }

    [RelayCommand]
    private async Task GoToRecallAsync()
    {
        await Shell.Current.GoToAsync("//RecallPage");
    }

    [RelayCommand]
    private async Task GoToAppointmentsAsync()
    {
        await Shell.Current.GoToAsync("//AppointmentPage");
    }
}
