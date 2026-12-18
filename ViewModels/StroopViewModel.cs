using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Speech;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The Stroop test "Startampel" (issue #45): "Wer spielt?", the level briefing read aloud at every level start, then per
/// task the five-lamp starting gantry lighting up one lamp after another, "lights out" with the color word, the tap on
/// the ink color and the friendly result with "Nächste Stufe", "Nochmal" and "Zurück".
/// </summary>
/// <remarks>
/// A round lasts about a minute and is not kept: leaving the page pauses it and the interrupted task starts again with
/// its starting lights when the page is shown again. Only actively ending the round or another player taking over
/// counts as an abort (issue #26).
/// </remarks>
public sealed partial class StroopViewModel : ViewModelBase, IDisposable
{
    /// <summary>The query parameter with the level chosen by hand; without it the adaptive engine picks the level.</summary>
    internal const string LevelParameter = ImagePuzzleViewModel.LevelParameter;

    private readonly IStroopEngine _engine;
    private readonly IAdaptiveEngine _adaptive;
    private readonly IScoringEngine _scoring;
    private readonly IGameImageStore _images;
    private readonly ITextToSpeechService _speech;
    private readonly ISettingsService _settings;
    private readonly IQuizInvitationService _invitations;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private readonly List<StroopAnswer> _answers = [];
    private StroopRound? _round;
    private ActivePlayer? _roundPlayer;
    private int _trialIndex;
    private ITimer? _step;
    private CancellationTokenSource? _reading;
    private DateTimeOffset _shownAt;
    private DateTimeOffset? _runningSince;
    private TimeSpan _playedBefore;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isPaused;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsCountingDown), nameof(IsResponding), nameof(IsPlaying), nameof(IsFinished))]
    private StroopStage stage = StroopStage.Loading;

    [ObservableProperty]
    private string? backgroundFile;

    [ObservableProperty]
    private string levelText = string.Empty;

    [ObservableProperty]
    private string briefingHeadline = string.Empty;

    [ObservableProperty]
    private string briefingText = string.Empty;

    [ObservableProperty]
    private bool isReading;

    [ObservableProperty]
    private string progressText = string.Empty;

    [ObservableProperty]
    private string promptText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFeedback))]
    private string? feedbackText;

    [ObservableProperty]
    private string wordText = string.Empty;

    [ObservableProperty]
    private StroopColor wordInk;

    [ObservableProperty]
    private string wordDescription = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LightsDescription))]
    private int litLights;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LightsDescription))]
    private int activeLights = StroopLevel.GantryLights;

    [ObservableProperty]
    private IReadOnlyList<StroopColorOptionViewModel> colorOptions = CreateOptions(StroopRound.Colors);

    [ObservableProperty]
    private string resultTitle = string.Empty;

    [ObservableProperty]
    private string resultText = string.Empty;

    [ObservableProperty]
    private bool isNewPersonalBest;

    [ObservableProperty]
    private bool isGuestResult;

    [ObservableProperty]
    private bool hasNextLevel;

    /// <summary>
    /// Initializes a new instance of the <see cref="StroopViewModel"/> class.
    /// </summary>
    public StroopViewModel(
        IStroopEngine engine,
        IAdaptiveEngine adaptive,
        IScoringEngine scoring,
        IPlayerService players,
        IGameImageStore images,
        ITextToSpeechService speech,
        ISettingsService settings,
        IQuizInvitationService invitations,
        INavigationService navigation,
        IDialogService dialogs,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ILogger<StroopViewModel> logger,
        IGameExitPlacementPolicy? exitPlacement = null)
        : base(logger)
    {
        _engine = engine;
        _adaptive = adaptive;
        _scoring = scoring;
        _images = images;
        _speech = speech;
        _settings = settings;
        _invitations = invitations;
        _navigation = navigation;
        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        PlayerBar = new PlayerBarViewModel(SwitchPlayerAsync);
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.Stroop, ct), logger);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the persistent player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets a value indicating whether the level briefing is shown.</summary>
    public bool IsBriefing => Stage == StroopStage.Briefing;

    /// <summary>Gets a value indicating whether the starting lights go on before the next word.</summary>
    public bool IsCountingDown => Stage == StroopStage.CountingDown;

    /// <summary>Gets a value indicating whether a color word waits for the ink color to be tapped.</summary>
    public bool IsResponding => Stage == StroopStage.Responding;

    /// <summary>Gets a value indicating whether a round is running.</summary>
    public bool IsPlaying => IsCountingDown || IsResponding;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == StroopStage.Finished;

    /// <summary>Gets a value indicating whether the feedback on the last answer is shown.</summary>
    public bool HasFeedback => !string.IsNullOrEmpty(FeedbackText);

    /// <summary>Gets the text screen readers read for the starting gantry.</summary>
    public string LightsDescription =>
        string.Format(CultureInfo.CurrentCulture, AppResources.StroopLightsDescriptionFormat, LitLights, ActiveLights);

    /// <summary>Gets the level of the shown round, or 0 before the first round.</summary>
    public int Level => _round?.Level.Level ?? 0;

    /// <summary>Gets the index of the current task, starting at 0.</summary>
    public int TrialIndex => _trialIndex;

    /// <summary>Gets the task currently shown, or <c>null</c> outside a round.</summary>
    public StroopTrial? CurrentTrial => _round is { } round && _trialIndex < round.Trials.Count ? round.Trials[_trialIndex] : null;

    /// <summary>Gets the answers of the running round.</summary>
    public IReadOnlyList<StroopAnswer> Answers => _answers;

    /// <summary>Gets the playing time of the round without breaks.</summary>
    public TimeSpan PlayTime => _playedBefore + Running();

    /// <summary>Takes the level of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, StroopLevelCatalog.MaxLevel) : null;
        }
    }

    /// <summary>Pauses the round, e.g. when the page is left or the app goes to the background.</summary>
    public void Pause()
    {
        StopReading();
        PauseRound();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _step?.Dispose();
        _step = null;
        _reading?.Cancel();
        _reading?.Dispose();
        _reading = null;
    }

    /// <summary>Asks "Wer spielt?" on the first visit and continues a paused round when the page is shown again.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (_isLoaded)
        {
            if (!PlayerPicker.IsVisible)
            {
                ResumeRound();
            }

            return;
        }

        _isLoaded = true;
        BackgroundFile = await _images.GetArtFileAsync(GameArt.RacetrackBackground);
        Stage = StroopStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null);
    });

    /// <summary>Starts the round after the briefing with the starting lights of the first task.</summary>
    [RelayCommand]
    private void Start()
    {
        if (Stage != StroopStage.Briefing || _round is null)
        {
            return;
        }

        StopReading();
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        BeginTrial();
    }

    /// <summary>Takes the tapped color as the answer to the shown word.</summary>
    [RelayCommand]
    private Task ChooseColorAsync(StroopColorOptionViewModel? option) => RunSafeAsync(async () =>
    {
        if (option is null || !IsResponding || _isPaused)
        {
            return;
        }

        await AnswerAsync(option.Color);
    });

    /// <summary>Reads the briefing aloud, or stops reading.</summary>
    [RelayCommand]
    private void ReadBriefing()
    {
        if (IsReading)
        {
            StopReading();
            return;
        }

        _ = SpeakBriefingAsync();
    }

    /// <summary>
    /// Leaves the game by the back button. A running round asks first, as it is not kept; without a running round the
    /// page simply closes.
    /// </summary>
    [RelayCommand]
    private Task LeaveAsync() => RunSafeAsync(async () =>
    {
        if (_isConfirmingLeave)
        {
            return;
        }

        if (IsPlaying)
        {
            _isConfirmingLeave = true;
            try
            {
                PauseRound();
                var leave = await _dialogs.ConfirmAsync(
                    AppResources.StroopLeaveTitle,
                    AppResources.StroopLeaveMessage,
                    AppResources.GameLeaveConfirm,
                    AppResources.GameLeaveStay);
                if (!leave)
                {
                    if (!PlayerPicker.IsVisible)
                    {
                        ResumeRound();
                    }

                    return;
                }
            }
            finally
            {
                _isConfirmingLeave = false;
            }
        }

        Pause();
        await _navigation.GoBackAsync();
    });

    /// <summary>Ends the game early after asking for an optional reason; counts as an abort of the main user.</summary>
    [RelayCommand]
    private Task EndGameAsync() => RunSafeAsync(async () =>
    {
        if (_round is null || _roundPlayer is null || !(IsBriefing || IsPlaying))
        {
            return;
        }

        PauseRound();
        var reasons = new (string Title, AbortReason? Reason)[]
        {
            (AppResources.AbortReasonTooHard, AbortReason.TooHard),
            (AppResources.AbortReasonTooLong, AbortReason.TooLong),
            (AppResources.AbortReasonNoMood, AbortReason.NoMood),
            (AppResources.AbortReasonNone, null)
        };
        var choice = await _dialogs.ChooseAsync(AppResources.AbortTitle, AppResources.AbortKeepPlaying, reasons.Select(r => r.Title).ToList());
        var chosen = reasons.FirstOrDefault(r => r.Title == choice);
        if (chosen.Title is null)
        {
            ResumeRound();
            return;
        }

        StopReading();
        await AbortAsync(GameAbortTrigger.EndedByUser, chosen.Reason);
        await _navigation.GoBackAsync();
    });

    /// <summary>Plays the next level after a round.</summary>
    [RelayCommand]
    private Task NextLevelAsync() => RunSafeAsync(async () =>
    {
        if (_roundPlayer is not null && _round is not null)
        {
            await StartNewRoundAsync(_roundPlayer, Math.Min(_round.Level.Level + 1, StroopLevelCatalog.MaxLevel));
        }
    });

    /// <summary>Plays the same level again.</summary>
    [RelayCommand]
    private Task PlayAgainAsync() => RunSafeAsync(async () =>
    {
        if (_roundPlayer is not null && _round is not null)
        {
            await StartNewRoundAsync(_roundPlayer, _round.Level.Level);
        }
    });

    /// <summary>Returns to the games menu after a round.</summary>
    [RelayCommand]
    private Task BackToGamesAsync() => RunSafeAsync(_navigation.GoBackAsync);

    private async Task SwitchPlayerAsync()
    {
        PauseRound();
        await RunSafeAsync(() => PlayerPicker.ShowAsync(canCancel: _round is not null));
    }

    private Task OnSwitchCancelledAsync()
    {
        ResumeRound();
        return Task.CompletedTask;
    }

    private Task OnPlayerChosenAsync(ActivePlayer player) => RunSafeAsync(async () =>
    {
        PlayerBar.Player = player;
        if (_round is null || _roundPlayer is null)
        {
            await StartNewRoundAsync(player, PlayerPicker.ChosenLevel ?? _requestedLevel);
            return;
        }

        if (player.Kind == _roundPlayer.Kind)
        {
            _roundPlayer = player;
            ResumeRound();
            return;
        }

        // Another player takes over: the running round counts as aborted and starts anew for the new player.
        if (IsBriefing || IsPlaying)
        {
            await AbortAsync(GameAbortTrigger.ProfileSwitched, reason: null);
        }

        await StartNewRoundAsync(player, level: null);
    });

    private async Task StartNewRoundAsync(ActivePlayer player, int? level)
    {
        CancelStep();
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.Stroop)).Level : 1);
        var round = _engine.CreateRound(chosenLevel);
        _round = round;
        _roundPlayer = player;
        _trialIndex = 0;
        _answers.Clear();
        _playedBefore = TimeSpan.Zero;
        _runningSince = null;
        _isPaused = false;
        _isFinishing = false;
        PlayerBar.Player = player;

        var culture = CultureInfo.CurrentCulture;
        var parameters = round.Level;
        LevelText = string.Format(culture, AppResources.PuzzleLevelFormat, parameters.Level);
        BriefingHeadline = string.Format(culture, AppResources.StroopBriefingHeadlineFormat, parameters.Level);
        BriefingText = StroopBriefing.For(parameters);
        HasNextLevel = parameters.Level < StroopLevelCatalog.MaxLevel;
        FeedbackText = null;
        WordText = string.Empty;
        LitLights = 0;
        ActiveLights = StroopLevel.GantryLights;
        ColorOptions = CreateOptions(StroopRound.Colors);
        UpdateProgress();
        OnPropertyChanged(nameof(Level));
        Stage = StroopStage.Briefing;

        ReadBriefingAutomatically();
    }

    private void BeginTrial()
    {
        if (CurrentTrial is not { } trial)
        {
            return;
        }

        CancelStep();
        ColorOptions = CreateOptions(trial.Buttons);
        ActiveLights = trial.Lights;
        LitLights = 0;
        WordText = string.Empty;
        WordDescription = string.Empty;
        PromptText = AppResources.StroopPromptWaiting;
        Stage = StroopStage.CountingDown;
        UpdateProgress();
        OnPropertyChanged(nameof(CurrentTrial));
        OnPropertyChanged(nameof(TrialIndex));
        Schedule(_round!.Level.LightInterval);
    }

    private async Task StepAsync()
    {
        if (_round is null || _isPaused || CurrentTrial is not { } trial)
        {
            return;
        }

        if (IsCountingDown)
        {
            if (LitLights < ActiveLights)
            {
                LitLights++;
                Schedule(_round.Level.LightInterval);
                return;
            }

            // Lights out: the word appears and the answer time starts.
            LitLights = 0;
            FeedbackText = null;
            WordText = StroopBriefing.NameOf(trial.Word);
            WordInk = trial.Ink;
            WordDescription = string.Format(CultureInfo.CurrentCulture, AppResources.StroopWordDescriptionFormat, WordText, StroopBriefing.NameOf(trial.Ink));
            PromptText = AppResources.StroopPromptAnswer;
            _shownAt = _timeProvider.GetUtcNow();
            Stage = StroopStage.Responding;
            Schedule(_round.Level.ResponseWindow);
            return;
        }

        if (IsResponding)
        {
            await AnswerAsync(chosen: null);
        }
    }

    private async Task AnswerAsync(StroopColor? chosen)
    {
        if (CurrentTrial is not { } trial)
        {
            return;
        }

        CancelStep();
        var reaction = chosen is null ? (TimeSpan?)null : _timeProvider.GetUtcNow() - _shownAt;
        var answer = new StroopAnswer(trial, chosen, reaction);
        _answers.Add(answer);
        FeedbackText = answer.IsCorrect ? AppResources.StroopFeedbackCorrect
            : answer.IsTimeout ? AppResources.StroopFeedbackTimeout
            : string.Format(CultureInfo.CurrentCulture, AppResources.StroopFeedbackWrongFormat, StroopBriefing.NameOf(trial.Ink));
        _trialIndex++;
        if (_trialIndex >= _round!.Trials.Count)
        {
            await FinishRoundAsync();
            return;
        }

        BeginTrial();
    }

    private async Task FinishRoundAsync()
    {
        if (_round is null || _roundPlayer is null || _isFinishing)
        {
            return;
        }

        _isFinishing = true;
        CancelStep();
        var playTime = PlayTime;
        _playedBefore = playTime;
        _runningSince = null;
        var level = _round.Level;
        var score = StroopScoring.Calculate(level, _answers);
        var summary = StroopScoring.Summarize(_answers);
        var outcome = await _scoring.RecordRoundAsync(
            new QuizRoundResult(QuizType.Stroop, _roundPlayer.Kind, level.Level, score, playTime, _answers.Count, IsCompleted: true));

        var culture = CultureInfo.CurrentCulture;
        var points = Math.Round(outcome.ScoreValue).ToString("0", culture);
        var average = (summary.AverageReactionTime ?? TimeSpan.Zero).TotalSeconds.ToString("0.0", culture);
        ResultTitle = outcome.ScoreValue >= 90 ? AppResources.StroopPraiseGreat
            : outcome.ScoreValue >= 70 ? AppResources.StroopPraiseGood
            : AppResources.StroopPraiseDone;
        ResultText = string.Format(culture, AppResources.StroopResultFormat, points, summary.Correct, summary.Total, average);
        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        WordText = string.Empty;
        LitLights = 0;
        Stage = StroopStage.Finished;

        if (outcome.IsRecorded)
        {
            await RefreshInvitationAsync();
        }
    }

    private async Task AbortAsync(GameAbortTrigger trigger, AbortReason? reason)
    {
        if (_round is null || _roundPlayer is null)
        {
            return;
        }

        CancelStep();
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.Stroop, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
        _round = null;
    }

    private async Task RefreshInvitationAsync()
    {
        try
        {
            await _invitations.RefreshAsync();
        }
        catch (Exception ex)
        {
            // The invitation card is a nice-to-have; the result stays on screen.
            Logger.LogError(ex, "Updating the game invitation failed");
        }
    }

    /// <summary>
    /// Reads the briefing aloud at a level start only if the admin enabled automatic reading of game briefings
    /// (issue #125); the round never waits for it. The manual "Vorlesen" button works either way.
    /// </summary>
    private void ReadBriefingAutomatically()
    {
        if (_settings.Current.AutoReadGameInstructions)
        {
            _ = SpeakBriefingAsync();
        }
    }

    private async Task SpeakBriefingAsync()
    {
        StopReading();
        var reading = new CancellationTokenSource();
        _reading = reading;
        IsReading = true;
        try
        {
            if (!await _speech.SpeakAsync(BriefingText, reading.Token))
            {
                Logger.LogInformation("The device cannot read the Startampel briefing aloud");
            }
        }
        catch (OperationCanceledException)
        {
            // Reading was stopped by the player or by the start of the round.
        }
        catch (Exception ex)
        {
            // Reading aloud is a help; the briefing stays readable on screen.
            Logger.LogWarning(ex, "Reading the Startampel briefing aloud failed");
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

    private void StopReading()
    {
        var reading = _reading;
        _reading = null;
        IsReading = false;
        reading?.Cancel();
    }

    private void PauseRound()
    {
        CancelStep();
        if (!IsPlaying || _isPaused)
        {
            return;
        }

        _isPaused = true;
        _playedBefore += Running();
        _runningSince = null;
    }

    private void ResumeRound()
    {
        if (!_isPaused || !IsPlaying)
        {
            return;
        }

        // The interrupted task starts again with its starting lights, so no reaction time contains the break.
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        BeginTrial();
    }

    private void Schedule(TimeSpan delay)
    {
        CancelStep();
        _step = _timeProvider.CreateTimer(_ => _dispatcher.Post(OnStep), null, delay, Timeout.InfiniteTimeSpan);
    }

    private void CancelStep()
    {
        _step?.Dispose();
        _step = null;
    }

    private async void OnStep()
    {
        try
        {
            await StepAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Advancing the Startampel round failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private void UpdateProgress()
    {
        var count = _round?.Trials.Count ?? 0;
        ProgressText = string.Format(CultureInfo.CurrentCulture, AppResources.StroopProgressFormat, Math.Min(_trialIndex + 1, count), count);
    }

    private TimeSpan Running() => _runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero;

    private static ReadOnlyCollection<StroopColorOptionViewModel> CreateOptions(IReadOnlyList<StroopColor> colors) =>
        new(colors.Select(c => new StroopColorOptionViewModel(c)).ToList());
}
