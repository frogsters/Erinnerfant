using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for recalling yesterday's events.
/// </summary>
public partial class RecallViewModel : ObservableObject
{
    private readonly IDatabaseService _database;

    [ObservableProperty]
    private string question = "Was ist gestern passiert?";

    [ObservableProperty]
    private string hint = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<Event> yesterdayEvents = Array.Empty<Event>();

    [ObservableProperty]
    private string userAnswer = string.Empty;

    [ObservableProperty]
    private bool showAnswer;

    public RecallViewModel(IDatabaseService database)
    {
        _database = database;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        YesterdayEvents = await _database.GetEventsForDateAsync(DateTime.Today.AddDays(-1));
        if (YesterdayEvents.Count == 0)
        {
            Question = "Gestern wurde nichts protokolliert.";
            Hint = "Du kannst heute etwas Neues eintragen.";
        }
        else
        {
            Hint = "Tipp: Denke an Personen oder Orte.";
        }
    }

    [RelayCommand]
    private void RevealAnswer()
    {
        ShowAnswer = true;
    }

    [RelayCommand]
    private async Task BackToMainAsync()
    {
        await Shell.Current.GoToAsync("//MainPage");
    }
}
