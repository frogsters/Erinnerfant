using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Speech;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Step 1 of the morning routine (issue #49): the calm review of yesterday and the last week, optionally read aloud,
/// with "Erinnerungs-Quiz starten" and "Später". Empty days get a warm message and still lead to the quiz.
/// </summary>
public sealed partial class MorningRoutineViewModel : ViewModelBase, IDisposable
{
    private readonly IMorningRoutineService _routine;
    private readonly ITextToSpeechService _speech;
    private readonly INavigationService _navigation;
    private CancellationTokenSource? _reading;
    private DateOnly _today;

    [ObservableProperty]
    private string yesterdaySummary = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasYesterdayEntries))]
    private IReadOnlyList<DiaryEntryViewModel> yesterdayEntries = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWeekEntries))]
    private IReadOnlyList<DiaryEntryViewModel> weekEntries = [];

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool isIncomplete;

    [ObservableProperty]
    private bool isCompletedToday;

    [ObservableProperty]
    private bool isLoaded;

    [ObservableProperty]
    private bool isReading;

    /// <summary>
    /// Initializes a new instance of the <see cref="MorningRoutineViewModel"/> class.
    /// </summary>
    public MorningRoutineViewModel(
        IMorningRoutineService routine,
        ITextToSpeechService speech,
        INavigationService navigation,
        ILogger<MorningRoutineViewModel> logger)
        : base(logger)
    {
        _routine = routine;
        _speech = speech;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether yesterday has highlights.</summary>
    public bool HasYesterdayEntries => YesterdayEntries.Count > 0;

    /// <summary>Gets a value indicating whether the last week has highlights.</summary>
    public bool HasWeekEntries => WeekEntries.Count > 0;

    /// <summary>Gets the text read aloud: greeting, yesterday and the last week.</summary>
    public string ReadAloudText
    {
        get
        {
            var parts = new List<string> { AppResources.MorningRoutineGreeting };
            if (IsEmpty)
            {
                parts.Add(AppResources.MorningRoutineEmpty);
                return string.Join(" ", parts);
            }

            parts.Add(AppResources.MorningRoutineYesterdayTitle + ": " + YesterdaySummary);
            if (HasWeekEntries)
            {
                parts.Add(AppResources.MorningRoutineWeekTitle + ": " + string.Join(". ", WeekEntries.Select(e => e.AccessibleText)) + ".");
            }

            return string.Join(" ", parts);
        }
    }

    /// <summary>Stops reading aloud, e.g. when the page is left.</summary>
    public void StopReading()
    {
        var reading = _reading;
        _reading = null;
        IsReading = false;
        reading?.Cancel();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _reading?.Cancel();
        _reading?.Dispose();
        _reading = null;
    }

    /// <summary>Loads the review of yesterday and the last week.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var review = await _routine.GetReviewAsync();
        _today = review.Today;
        YesterdaySummary = review.Yesterday.Text;
        YesterdayEntries = review.YesterdayHighlights.Select(DiaryPresentation.CreateEntry).ToList();
        WeekEntries = review.WeekHighlights.Select(DiaryPresentation.CreateEntry).ToList();
        IsEmpty = review.IsEmpty;
        IsIncomplete = review.IsIncomplete;
        IsCompletedToday = review.IsCompletedToday;
        IsLoaded = true;
    });

    /// <summary>Reads the review aloud, or stops reading.</summary>
    [RelayCommand]
    private void ReadAloud()
    {
        if (IsReading)
        {
            StopReading();
            return;
        }

        _ = SpeakAsync(ReadAloudText);
    }

    /// <summary>Starts the mixed recall quiz with the diary source.</summary>
    [RelayCommand]
    private Task StartQuizAsync() => RunSafeAsync(() =>
    {
        StopReading();
        var day = IsLoaded ? _today : _routine.Today;
        return _navigation.PushAsync(Routes.MemoryQuiz, QuizLaunchRequest.ForMorningRoutine(day).ToParameters());
    });

    /// <summary>Closes the review for now; the morning card stays.</summary>
    [RelayCommand]
    private Task LaterAsync() => RunSafeAsync(() =>
    {
        StopReading();
        return _navigation.GoBackAsync();
    });

    private async Task SpeakAsync(string text)
    {
        StopReading();
        var reading = new CancellationTokenSource();
        _reading = reading;
        IsReading = true;
        try
        {
            if (!await _speech.SpeakAsync(text, reading.Token))
            {
                Logger.LogInformation("The device cannot read the morning review aloud");
            }
        }
        catch (OperationCanceledException)
        {
            // Reading was stopped.
        }
        catch (Exception ex)
        {
            // Reading aloud is a help; the review stays readable on screen.
            Logger.LogWarning(ex, "Reading the morning review aloud failed");
        }
        finally
        {
            if (ReferenceEquals(_reading, reading))
            {
                _reading = null;
                IsReading = false;
            }

            reading.Dispose();
        }
    }
}
