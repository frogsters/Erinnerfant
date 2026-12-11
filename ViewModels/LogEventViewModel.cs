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
    private readonly IPersonRepository _people;
    private readonly IRecallService _recallService;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;
    private bool _capturedByVoice;

    [ObservableProperty]
    private string eventText = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.LogEventQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogEventViewModel"/> class.
    /// </summary>
    public LogEventViewModel(
        IDatabaseService database,
        IPersonRepository people,
        IRecallService recallService,
        VoiceInputViewModel voice,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<LogEventViewModel> logger)
        : base(logger)
    {
        _database = database;
        _people = people;
        _recallService = recallService;
        _navigation = navigation;
        _timeProvider = timeProvider;
        Voice = voice;
    }

    /// <summary>Gets the speech input behind the microphone button.</summary>
    public VoiceInputViewModel Voice { get; }

    [RelayCommand]
    private Task SaveEventAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(EventText))
        {
            StatusMessage = AppResources.LogEventEmptyInput;
            return;
        }

        var person = await _people.GetPrimaryPersonAsync();
        if (person is null)
        {
            ErrorMessage = AppResources.LogEventSetupRequired;
            return;
        }

        var newEvent = new Event
        {
            Id = Guid.NewGuid(),
            Date = _timeProvider.GetLocalNow().Date,
            LoggedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            Title = EventText.Trim(),
            Source = _capturedByVoice ? EventSource.Voice : EventSource.Manual,
            CreatedByPersonId = person.Id
        };

        await _database.SaveEventAsync(newEvent);
        await _recallService.ScheduleForNewEventAsync(newEvent);
        Logger.LogInformation("Event {EventId} saved", newEvent.Id);

        StatusMessage = AppResources.LogEventSaved;
        EventText = string.Empty;
        _capturedByVoice = false;

        await Task.Delay(SavedConfirmationDelay);
        StatusMessage = AppResources.LogEventQuestion;
        await _navigation.GoToAsync(Routes.Main);
    });

    /// <summary>Starts listening, or stops it when already listening.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleVoiceInputAsync()
    {
        if (Voice.IsListening)
        {
            Voice.Stop();
            return;
        }

        await RunSafeAsync(ListenAsync);
    }

    private async Task ListenAsync()
    {
        if (!await Voice.RequestPermissionsAsync())
        {
            StatusMessage = AppResources.VoiceMicrophoneDenied;
            return;
        }

        StatusMessage = AppResources.VoiceListening;
        var status = await Voice.ListenAsync(EventText, text => EventText = text);
        if (status == VoiceInputStatus.Recognized)
        {
            _capturedByVoice = true;
        }

        StatusMessage = status switch
        {
            VoiceInputStatus.Recognized => AppResources.LogEventVoiceRecognized,
            VoiceInputStatus.NotRecognized => AppResources.VoiceNotRecognized,
            _ => AppResources.LogEventQuestion
        };
    }
}
