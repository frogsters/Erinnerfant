using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Recall;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for logging daily events via text or voice.
/// </summary>
public partial class LogEventViewModel : ViewModelBase
{
    private static readonly TimeSpan SavedConfirmationDelay = TimeSpan.FromSeconds(1.5);

    private readonly IDatabaseService _database;
    private readonly IRecallService _recallService;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private string eventText = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.LogEventQuestion;

    [ObservableProperty]
    private bool isListening;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogEventViewModel"/> class.
    /// </summary>
    public LogEventViewModel(
        IDatabaseService database,
        IRecallService recallService,
        INavigationService navigation,
        ILogger<LogEventViewModel> logger)
        : base(logger)
    {
        _database = database;
        _recallService = recallService;
        _navigation = navigation;
    }

    [RelayCommand]
    private Task SaveEventAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(EventText))
        {
            StatusMessage = AppResources.LogEventEmptyInput;
            return;
        }

        var person = await _database.GetPrimaryPersonAsync();
        if (person is null)
        {
            ErrorMessage = AppResources.LogEventSetupRequired;
            return;
        }

        var newEvent = new Event
        {
            Id = Guid.NewGuid(),
            Date = DateTime.Today,
            Title = EventText.Trim(),
            Source = EventSource.Manual,
            CreatedByPersonId = person.Id
        };

        await _database.SaveEventAsync(newEvent);
        await _recallService.ScheduleForNewEventAsync(newEvent);
        Logger.LogInformation("Event {EventId} saved", newEvent.Id);

        StatusMessage = AppResources.LogEventSaved;
        EventText = string.Empty;

        await Task.Delay(SavedConfirmationDelay);
        StatusMessage = AppResources.LogEventQuestion;
        await _navigation.GoToAsync(Routes.Main);
    });

    // Placeholder until speech recognition is implemented (see #4).
    [RelayCommand]
    private async Task StartVoiceInputAsync()
    {
        IsListening = true;
        StatusMessage = AppResources.LogEventListening;
        await Task.Delay(TimeSpan.FromSeconds(2));
        IsListening = false;
        StatusMessage = AppResources.LogEventVoiceNotAvailable;
    }
}
