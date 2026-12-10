using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for logging daily events via voice or text.
/// </summary>
public partial class LogEventViewModel : ObservableObject
{
    private readonly IDatabaseService _database;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private string eventText = string.Empty;

    [ObservableProperty]
    private string statusMessage = "Was war heute wichtig?";

    [ObservableProperty]
    private bool isListening;

    public LogEventViewModel(IDatabaseService database, INavigationService navigation)
    {
        _navigation = navigation;
        _database = database;
    }

    [RelayCommand]
    private async Task SaveEventAsync()
    {
        if (string.IsNullOrWhiteSpace(EventText))
        {
            StatusMessage = "Bitte etwas eingeben oder sprechen.";
            return;
        }

        var person = await _database.GetPrimaryPersonAsync();
        if (person == null) return;

        var newEvent = new Event
        {
            Id = Guid.NewGuid(),
            Date = DateTime.Today,
            Title = EventText.Trim(),
            Source = EventSource.Manual,
            CreatedByPersonId = person.Id
        };

        await _database.SaveEventAsync(newEvent);
        StatusMessage = "Gespeichert!";
        EventText = string.Empty;

        await Task.Delay(1500);
        await _navigation.GoToAsync(Routes.Main);
    }

    [RelayCommand]
    private async Task StartVoiceInputAsync()
    {
        // Placeholder for Speech recognition
        IsListening = true;
        StatusMessage = "Bitte sprechen...";
        await Task.Delay(2000);
        IsListening = false;
        StatusMessage = "Spracherkennung folgt im nächsten Schritt.";
    }
}
