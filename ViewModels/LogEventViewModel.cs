using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Recall;
using Erinnerfant.Services.Speech;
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
    private readonly ISpeechToTextService _speechToText;
    private readonly INavigationService _navigation;
    private CancellationTokenSource? _listeningCts;
    private bool _capturedByVoice;

    [ObservableProperty]
    private string eventText = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.LogEventQuestion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VoiceButtonText))]
    private bool isListening;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogEventViewModel"/> class.
    /// </summary>
    public LogEventViewModel(
        IDatabaseService database,
        IRecallService recallService,
        ISpeechToTextService speechToText,
        INavigationService navigation,
        ILogger<LogEventViewModel> logger)
        : base(logger)
    {
        _database = database;
        _recallService = recallService;
        _speechToText = speechToText;
        _navigation = navigation;
    }

    /// <summary>Gets the caption of the voice button for the current listening state.</summary>
    public string VoiceButtonText => IsListening ? AppResources.LogEventStopButton : AppResources.LogEventSpeakButton;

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
        if (IsListening)
        {
            _listeningCts?.Cancel();
            return;
        }

        await RunSafeAsync(ListenAsync);
    }

    private async Task ListenAsync()
    {
        if (!await _speechToText.RequestPermissionsAsync())
        {
            StatusMessage = AppResources.LogEventMicrophoneDenied;
            return;
        }

        using var cts = new CancellationTokenSource();
        _listeningCts = cts;
        IsListening = true;
        StatusMessage = AppResources.LogEventListening;

        var textBefore = EventText;
        var progress = new Progress<string>(partial => EventText = Combine(textBefore, partial));
        try
        {
            var culture = new CultureInfo(AppResources.SpeechCulture);
            var result = await _speechToText.ListenAsync(culture, progress, cts.Token);

            if (result.IsSuccessful && result.Text.Length > 0)
            {
                EventText = Combine(textBefore, result.Text);
                _capturedByVoice = true;
                StatusMessage = AppResources.LogEventVoiceRecognized;
            }
            else if (!cts.IsCancellationRequested)
            {
                EventText = textBefore;
                StatusMessage = AppResources.LogEventVoiceFailed;
            }
            else
            {
                StatusMessage = AppResources.LogEventQuestion;
            }
        }
        finally
        {
            IsListening = false;
            _listeningCts = null;
        }
    }

    private static string Combine(string existing, string addition) =>
        string.IsNullOrWhiteSpace(existing) ? addition : $"{existing.TrimEnd()} {addition}";
}
