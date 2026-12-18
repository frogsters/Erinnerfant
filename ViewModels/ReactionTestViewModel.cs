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
/// The reaction test "Blitzschnell" (issue #47): "Wer spielt?", the level briefing read aloud at every level start, then
/// per trial a calm wait of varying length – in higher levels with a short yellow flash that must not be tapped – the
/// large red field with a gentle tone, the tap measured in milliseconds and the friendly result with "Nächste Stufe",
/// "Nochmal" and "Zurück".
/// </summary>
/// <remarks>
/// A tap before the red field never ends the trial: a calm hint appears and the same wait starts again. A round lasts
/// about a minute and is not kept: leaving the page pauses it and the interrupted trial starts again with its wait when
/// the page is shown again. Only actively ending the round or another player taking over counts as an abort (issue #26).
/// </remarks>
public sealed partial class ReactionTestViewModel : ViewModelBase, IDisposable
{
    /// <summary>The query parameter with the level chosen by hand; without it the adaptive engine picks the level.</summary>
    internal const string LevelParameter = ImagePuzzleViewModel.LevelParameter;

    /// <summary>Taps right after a trial starts belong to the previous tap and are ignored.</summary>
    internal static readonly TimeSpan EarlyTapGrace = TimeSpan.FromMilliseconds(300);

    private readonly IReactionTestEngine _engine;
    private readonly IAdaptiveEngine _adaptive;
    private readonly IScoringEngine _scoring;
    private readonly IGameImageStore _images;
    private readonly IAudioClipPlayer _audio;
    private readonly ITextToSpeechService _speech;
    private readonly ISettingsService _settings;
    private readonly IQuizInvitationService _invitations;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private readonly List<ReactionTestAnswer> _answers = [];
    private ReactionTestRound? _round;
    private ActivePlayer? _roundPlayer;
    private int _trialIndex;
    private int _earlyTaps;
    private ITimer? _step;
    private CancellationTokenSource? _reading;
    private CancellationTokenSource? _tone;
    private string? _toneFile;
    private DateTimeOffset _trialStartedAt;
    private DateTimeOffset _shownAt;
    private TimeSpan _elapsedInTrial;
    private DateTimeOffset? _runningSince;
    private TimeSpan _playedBefore;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isPaused;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsWaiting), nameof(IsResponding), nameof(IsPlaying), nameof(IsFinished))]
    private ReactionTestStage stage = ReactionTestStage.Loading;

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
    [NotifyPropertyChangedFor(nameof(BoardDescription))]
    private bool isTargetVisible;

    [ObservableProperty]
    private double targetX = 0.5;

    [ObservableProperty]
    private double targetY = 0.5;

    [ObservableProperty]
    private double targetSize;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BoardDescription))]
    private bool isFlashVisible;

    [ObservableProperty]
    private double flashX = 0.5;

    [ObservableProperty]
    private double flashY = 0.5;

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
    /// Initializes a new instance of the <see cref="ReactionTestViewModel"/> class.
    /// </summary>
    public ReactionTestViewModel(
        IReactionTestEngine engine,
        IAdaptiveEngine adaptive,
        IScoringEngine scoring,
        IPlayerService players,
        IGameImageStore images,
        IAudioClipPlayer audio,
        ITextToSpeechService speech,
        ISettingsService settings,
        IQuizInvitationService invitations,
        INavigationService navigation,
        IDialogService dialogs,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ILogger<ReactionTestViewModel> logger,
        IGameExitPlacementPolicy? exitPlacement = null)
        : base(logger)
    {
        _engine = engine;
        _adaptive = adaptive;
        _scoring = scoring;
        _images = images;
        _audio = audio;
        _speech = speech;
        _settings = settings;
        _invitations = invitations;
        _navigation = navigation;
        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        PlayerBar = new PlayerBarViewModel(SwitchPlayerAsync);
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.ReactionTest, ct), logger);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the persistent player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets a value indicating whether the level briefing is shown.</summary>
    public bool IsBriefing => Stage == ReactionTestStage.Briefing;

    /// <summary>Gets a value indicating whether the player waits for the red field.</summary>
    public bool IsWaiting => Stage == ReactionTestStage.Waiting;

    /// <summary>Gets a value indicating whether the red field waits for a tap.</summary>
    public bool IsResponding => Stage == ReactionTestStage.Responding;

    /// <summary>Gets a value indicating whether a round is running.</summary>
    public bool IsPlaying => IsWaiting || IsResponding;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == ReactionTestStage.Finished;

    /// <summary>Gets a value indicating whether the feedback on the last tap is shown.</summary>
    public bool HasFeedback => !string.IsNullOrEmpty(FeedbackText);

    /// <summary>Gets the text screen readers read for the board.</summary>
    public string BoardDescription => IsTargetVisible ? AppResources.ReactionTestBoardTargetDescription
        : IsFlashVisible ? AppResources.ReactionTestBoardFlashDescription
        : AppResources.ReactionTestBoardWaitingDescription;

    /// <summary>Gets the level of the shown round, or 0 before the first round.</summary>
    public int Level => _round?.Level.Level ?? 0;

    /// <summary>Gets the index of the current trial, starting at 0.</summary>
    public int TrialIndex => _trialIndex;

    /// <summary>Gets the trial currently shown, or <c>null</c> outside a round.</summary>
    public ReactionTestTrial? CurrentTrial => _round is { } round && _trialIndex < round.Trials.Count ? round.Trials[_trialIndex] : null;

    /// <summary>Gets the answers of the running round.</summary>
    public IReadOnlyList<ReactionTestAnswer> Answers => _answers;

    /// <summary>Gets the taps before the red field in the running round.</summary>
    public int EarlyTaps => _earlyTaps;

    /// <summary>Gets the playing time of the round without breaks.</summary>
    public TimeSpan PlayTime => _playedBefore + Running();

    /// <summary>Takes the level of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, ReactionTestLevelCatalog.MaxLevel) : null;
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
        StopTone();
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
        BackgroundFile = await _images.GetArtFileAsync(GameArt.MeadowBackground);
        _toneFile = await GetToneFileAsync();
        Stage = ReactionTestStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null);
    });

    /// <summary>Starts the round after the briefing with the wait of the first trial.</summary>
    [RelayCommand]
    private void Start()
    {
        if (Stage != ReactionTestStage.Briefing || _round is null)
        {
            return;
        }

        StopReading();
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        BeginTrial();
    }

    /// <summary>Takes a tap on the red field: measures the reaction time while it is shown.</summary>
    [RelayCommand]
    private Task TapTargetAsync() => RunSafeAsync(async () =>
    {
        if (_isPaused || !IsPlaying)
        {
            return;
        }

        if (IsWaiting)
        {
            OnEarlyTap();
            return;
        }

        await AnswerAsync(_timeProvider.GetUtcNow() - _shownAt);
    });

    /// <summary>
    /// Takes a tap on the board beside the red field: before the signal it is a calm early tap, while the field is shown
    /// only a hint to tap the field itself.
    /// </summary>
    [RelayCommand]
    private void TapBoard()
    {
        if (_isPaused || !IsPlaying)
        {
            return;
        }

        if (IsWaiting)
        {
            OnEarlyTap();
            return;
        }

        FeedbackText = AppResources.ReactionTestFeedbackMissed;
    }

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
                    AppResources.ReactionTestLeaveTitle,
                    AppResources.ReactionTestLeaveMessage,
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
            await StartNewRoundAsync(_roundPlayer, Math.Min(_round.Level.Level + 1, ReactionTestLevelCatalog.MaxLevel));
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
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.ReactionTest)).Level : 1);
        var round = _engine.CreateRound(chosenLevel);
        _round = round;
        _roundPlayer = player;
        _trialIndex = 0;
        _earlyTaps = 0;
        _answers.Clear();
        _playedBefore = TimeSpan.Zero;
        _runningSince = null;
        _isPaused = false;
        _isFinishing = false;
        PlayerBar.Player = player;

        var culture = CultureInfo.CurrentCulture;
        var parameters = round.Level;
        LevelText = string.Format(culture, AppResources.PuzzleLevelFormat, parameters.Level);
        BriefingHeadline = string.Format(culture, AppResources.ReactionTestBriefingHeadlineFormat, parameters.Level);
        BriefingText = ReactionTestBriefing.For(parameters);
        HasNextLevel = parameters.Level < ReactionTestLevelCatalog.MaxLevel;
        FeedbackText = null;
        TargetSize = parameters.TargetSize;
        IsTargetVisible = false;
        IsFlashVisible = false;
        UpdateProgress();
        OnPropertyChanged(nameof(Level));
        Stage = ReactionTestStage.Briefing;

        ReadBriefingAutomatically();
    }

    private void BeginTrial()
    {
        if (CurrentTrial is not { } trial)
        {
            return;
        }

        CancelStep();
        StopTone();
        IsTargetVisible = false;
        IsFlashVisible = false;
        TargetX = trial.TargetX;
        TargetY = trial.TargetY;
        if (trial.Flash is { } flash)
        {
            FlashX = flash.X;
            FlashY = flash.Y;
        }

        PromptText = AppResources.ReactionTestPromptWaiting;
        Stage = ReactionTestStage.Waiting;
        UpdateProgress();
        OnPropertyChanged(nameof(CurrentTrial));
        OnPropertyChanged(nameof(TrialIndex));
        _trialStartedAt = _timeProvider.GetUtcNow();
        _elapsedInTrial = TimeSpan.Zero;
        ScheduleAt(trial.Flash?.Offset ?? trial.Wait);
    }

    private async Task StepAsync()
    {
        if (_round is null || _isPaused || CurrentTrial is not { } trial)
        {
            return;
        }

        if (IsResponding)
        {
            await AnswerAsync(reactionTime: null);
            return;
        }

        if (!IsWaiting)
        {
            return;
        }

        if (trial.Flash is { } flash && _elapsedInTrial < flash.Offset + _round.Level.FlashDuration)
        {
            if (!IsFlashVisible && _elapsedInTrial >= flash.Offset)
            {
                // The short yellow flash: it must not be tapped.
                IsFlashVisible = true;
                ScheduleAt(flash.Offset + _round.Level.FlashDuration);
                return;
            }
        }

        if (IsFlashVisible)
        {
            IsFlashVisible = false;
            ScheduleAt(trial.Wait);
            return;
        }

        // The signal: the red field appears with a gentle tone and the reaction time starts.
        FeedbackText = null;
        IsTargetVisible = true;
        PromptText = AppResources.ReactionTestPromptGo;
        _shownAt = _timeProvider.GetUtcNow();
        Stage = ReactionTestStage.Responding;
        PlayTone();
        Schedule(_round.Level.ResponseWindow);
    }

    private void OnEarlyTap()
    {
        if (_timeProvider.GetUtcNow() - _trialStartedAt < EarlyTapGrace)
        {
            return;
        }

        // No harsh penalty: a calm hint and the same wait starts again.
        _earlyTaps++;
        FeedbackText = IsFlashVisible ? AppResources.ReactionTestFeedbackFlash : AppResources.ReactionTestFeedbackEarly;
        OnPropertyChanged(nameof(EarlyTaps));
        BeginTrial();
    }

    private async Task AnswerAsync(TimeSpan? reactionTime)
    {
        if (CurrentTrial is not { } trial)
        {
            return;
        }

        CancelStep();
        var answer = new ReactionTestAnswer(trial, reactionTime);
        _answers.Add(answer);
        IsTargetVisible = false;
        FeedbackText = answer.IsHit
            ? string.Format(CultureInfo.CurrentCulture, AppResources.ReactionTestFeedbackHitFormat, Milliseconds(answer.ReactionTime!.Value))
            : AppResources.ReactionTestFeedbackTimeout;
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
        StopTone();
        var playTime = PlayTime;
        _playedBefore = playTime;
        _runningSince = null;
        var level = _round.Level;
        var score = ReactionTestScoring.Calculate(level, _answers, _earlyTaps);
        var summary = ReactionTestScoring.Summarize(_answers, _earlyTaps);
        var outcome = await _scoring.RecordRoundAsync(
            new QuizRoundResult(QuizType.ReactionTest, _roundPlayer.Kind, level.Level, score, playTime, _answers.Count, IsCompleted: true));

        var culture = CultureInfo.CurrentCulture;
        var points = Math.Round(outcome.ScoreValue).ToString("0", culture);
        ResultTitle = outcome.ScoreValue >= 90 ? AppResources.ReactionTestPraiseGreat
            : outcome.ScoreValue >= 70 ? AppResources.ReactionTestPraiseGood
            : AppResources.ReactionTestPraiseDone;
        var text = summary is { AverageReactionTime: { } average, FastestReactionTime: { } fastest }
            ? string.Format(culture, AppResources.ReactionTestResultFormat, points, summary.Hits, summary.Total, Milliseconds(average), Milliseconds(fastest))
            : string.Format(culture, AppResources.ReactionTestResultNoHitsFormat, points, summary.Hits, summary.Total);
        if (summary.EarlyTaps > 0)
        {
            text += " " + string.Format(culture, AppResources.ReactionTestResultEarlyFormat, summary.EarlyTaps);
        }

        ResultText = text;
        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        IsTargetVisible = false;
        IsFlashVisible = false;
        Stage = ReactionTestStage.Finished;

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
        StopTone();
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.ReactionTest, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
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

    private async Task<string?> GetToneFileAsync()
    {
        try
        {
            return await _images.GetArtFileAsync(GameArt.ReactionGoTone);
        }
        catch (Exception ex)
        {
            // The tone is optional; the red field alone is the signal.
            Logger.LogWarning(ex, "Preparing the Blitzschnell tone failed");
            return null;
        }
    }

    private void PlayTone()
    {
        if (_toneFile is null)
        {
            return;
        }

        StopTone();
        var tone = new CancellationTokenSource();
        _tone = tone;
        _ = PlayToneAsync(_toneFile, tone);
    }

    private async Task PlayToneAsync(string file, CancellationTokenSource tone)
    {
        try
        {
            if (!await _audio.PlayAsync(file, tone.Token))
            {
                Logger.LogDebug("The device cannot play the Blitzschnell tone");
            }
        }
        catch (OperationCanceledException)
        {
            // The trial ended before the tone did.
        }
        catch (Exception ex)
        {
            // The tone is a help; the red field stays the signal.
            Logger.LogWarning(ex, "Playing the Blitzschnell tone failed");
        }
        finally
        {
            if (ReferenceEquals(_tone, tone))
            {
                _tone = null;
            }

            tone.Dispose();
        }
    }

    private void StopTone()
    {
        var tone = _tone;
        _tone = null;
        tone?.Cancel();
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
                Logger.LogInformation("The device cannot read the Blitzschnell briefing aloud");
            }
        }
        catch (OperationCanceledException)
        {
            // Reading was stopped by the player or by the start of the round.
        }
        catch (Exception ex)
        {
            // Reading aloud is a help; the briefing stays readable on screen.
            Logger.LogWarning(ex, "Reading the Blitzschnell briefing aloud failed");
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
        StopTone();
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

        // The interrupted trial starts again with its wait, so no reaction time contains the break.
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        BeginTrial();
    }

    private void ScheduleAt(TimeSpan elapsed)
    {
        var delay = elapsed - _elapsedInTrial;
        _elapsedInTrial = elapsed;
        Schedule(delay < TimeSpan.Zero ? TimeSpan.Zero : delay);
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
            Logger.LogError(ex, "Advancing the Blitzschnell round failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private void UpdateProgress()
    {
        var count = _round?.Trials.Count ?? 0;
        ProgressText = string.Format(CultureInfo.CurrentCulture, AppResources.ReactionTestProgressFormat, Math.Min(_trialIndex + 1, count), count);
    }

    private TimeSpan Running() => _runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero;

    private static string Milliseconds(TimeSpan time) => Math.Round(time.TotalMilliseconds).ToString("0", CultureInfo.CurrentCulture);
}
