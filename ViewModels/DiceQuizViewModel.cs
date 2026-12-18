using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Matching;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Speech;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The "Durchgerüttelt" of issue #35 in the game frame of issue #26: "Wer spielt?", the player bar, the read-aloud briefing
/// with the level's mode, remembering the items, the intermediate questions, the core question and the result. Every
/// answer is typed, spoken or tapped and evaluated by the central matching; unrecognized answers are discarded.
/// </summary>
public sealed partial class DiceQuizViewModel : ViewModelBase, IDisposable
{
    internal const string LevelParameter = ImagePuzzleViewModel.LevelParameter;

    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan SoundGap = TimeSpan.FromMilliseconds(500);

    private readonly IDiceQuizEngine _engine;
    private readonly IAdaptiveEngine _adaptive;
    private readonly IScoringEngine _scoring;
    private readonly IGameSessionRepository _sessions;
    private readonly IGameImageStore _images;
    private readonly ITextToSpeechService _speech;
    private readonly ISettingsService _settings;
    private readonly IAudioClipPlayer _audio;
    private readonly IQuizInvitationService _invitations;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;

    private DiceQuizRound? _round;
    private ActivePlayer? _roundPlayer;
    private Guid _sessionId;
    private DateTime _startedAtUtc;
    private TimeSpan _playedBefore;
    private TimeSpan _memorizedBefore;
    private DateTimeOffset? _runningSince;
    private ITimer? _clock;
    private CancellationTokenSource? _reading;
    private CancellationTokenSource? _playing;
    private Task _samplePlayback = Task.CompletedTask;
    private int _sampleTicket;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsMemorizing), nameof(IsAsking), nameof(IsRecalling), nameof(IsPlaying), nameof(IsFinished), nameof(IsAnswering), nameof(ShowsVisualItems), nameof(ShowsSoundControls), nameof(ShowSubmitButton), nameof(ShowAnswerActions), nameof(ShowsSampleReview), nameof(ShowsChosenSamples))]
    private DiceQuizStage stage = DiceQuizStage.Loading;

    [ObservableProperty]
    private string? backgroundFile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsSampleReview))]
    private IReadOnlyList<DiceQuizSampleViewModel> targetSamples = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsChosenSamples))]
    private IReadOnlyList<DiceQuizSampleViewModel> chosenSamples = [];

    [ObservableProperty]
    private IReadOnlyList<DiceQuizItemViewModel> items = [];

    [ObservableProperty]
    private string levelText = string.Empty;

    [ObservableProperty]
    private string briefingHeadline = string.Empty;

    [ObservableProperty]
    private string briefingText = string.Empty;

    [ObservableProperty]
    private string promptText = string.Empty;

    [ObservableProperty]
    private string timeText = string.Empty;

    [ObservableProperty]
    private bool isReading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsVisualItems), nameof(ShowsSoundControls))]
    private bool isSoundMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsVisualItems))]
    private bool isCaptionVisible;

    [ObservableProperty]
    private bool isPlayingSound;

    [ObservableProperty]
    private string captionText = string.Empty;

    [ObservableProperty]
    private string questionText = string.Empty;

    [ObservableProperty]
    private string questionProgressText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasOptions),
        nameof(ShowManualTextInput),
        nameof(HasCollectedAnswer),
        nameof(ShowSubmitButton),
        nameof(ShowAnswerActions))]
    private IReadOnlyList<DiceQuizOptionViewModel> options = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowAnswerActions))]
    private bool canSkip;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCollectedAnswer), nameof(ShowSubmitButton), nameof(ShowAnswerActions))]
    private string answerText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFeedback))]
    private string? feedbackText;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string? noticeText;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizViewModel"/> class.
    /// </summary>
    public DiceQuizViewModel(
        IDiceQuizEngine engine,
        IAdaptiveEngine adaptive,
        IScoringEngine scoring,
        IGameSessionRepository sessions,
        IPlayerService players,
        IGameImageStore images,
        ITextToSpeechService speech,
        ISettingsService settings,
        IAudioClipPlayer audio,
        IQuizInvitationService invitations,
        INavigationService navigation,
        IDialogService dialogs,
        IUiDispatcher dispatcher,
        VoiceInputViewModel voice,
        TimeProvider timeProvider,
        ILogger<DiceQuizViewModel> logger,
        IGameExitPlacementPolicy? exitPlacement = null)
        : base(logger)
    {
        _engine = engine;
        _adaptive = adaptive;
        _scoring = scoring;
        _sessions = sessions;
        _images = images;
        _speech = speech;
        _settings = settings;
        _audio = audio;
        _invitations = invitations;
        _navigation = navigation;
        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        Voice = voice;
        PlayerBar = new PlayerBarViewModel(SwitchPlayerAsync);
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.DiceQuiz, ct), logger);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets "Wer spielt?".</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets the speech input.</summary>
    public VoiceInputViewModel Voice { get; }

    /// <summary>Gets a value indicating whether the briefing is shown.</summary>
    public bool IsBriefing => Stage == DiceQuizStage.Briefing;

    /// <summary>Gets a value indicating whether the items are being remembered.</summary>
    public bool IsMemorizing => Stage == DiceQuizStage.Memorizing;

    /// <summary>Gets a value indicating whether intermediate questions are asked.</summary>
    public bool IsAsking => Stage == DiceQuizStage.Questions;

    /// <summary>Gets a value indicating whether the core question is asked.</summary>
    public bool IsRecalling => Stage == DiceQuizStage.Recall;

    /// <summary>Gets a value indicating whether a round runs.</summary>
    public bool IsPlaying => IsMemorizing || IsAsking || IsRecalling;

    /// <summary>Gets a value indicating whether an answer can be typed, spoken or tapped.</summary>
    public bool IsAnswering => IsAsking || IsRecalling;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == DiceQuizStage.Finished;

    /// <summary>Gets a value indicating whether the items are shown as pictures.</summary>
    public bool ShowsVisualItems => IsMemorizing && (!IsSoundMode || IsCaptionVisible);

    /// <summary>Gets a value indicating whether the sound buttons are shown.</summary>
    public bool ShowsSoundControls => IsMemorizing && IsSoundMode;

    /// <summary>Gets a value indicating whether the result lists the searched animal sounds to hear again.</summary>
    public bool ShowsSampleReview => IsFinished && TargetSamples.Count > 0;

    /// <summary>Gets a value indicating whether the result also lists the sounds the player named, because they differ from the searched ones.</summary>
    public bool ShowsChosenSamples => ShowsSampleReview && ChosenSamples.Count > 0;

    /// <summary>Gets a value indicating whether answer buttons are shown.</summary>
    public bool HasOptions => Options.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the answer can be typed: only for open questions without suggestions, such as
    /// profile questions. While suggestions are shown, a tap answers and the keyboard stays away.
    /// </summary>
    public bool ShowManualTextInput => !HasOptions;

    /// <summary>Gets a value indicating whether tapped or spoken answers are shown as a calm read-only line.</summary>
    public bool HasCollectedAnswer => HasOptions && !string.IsNullOrWhiteSpace(AnswerText);

    /// <summary>
    /// Gets a value indicating whether several remembered items are collected by tapping suggestions and confirmed with
    /// the submit button.
    /// </summary>
    public bool IsCollectingItems => IsRecalling && HasOptions && !RecallAnswersDirectly;

    /// <summary>
    /// Gets a value indicating whether the submit button is shown: for typed answers, always while several remembered
    /// items are collected by tapping, and once an answer was spoken. A single tapped suggestion answers directly.
    /// </summary>
    public bool ShowSubmitButton => ShowManualTextInput || IsCollectingItems || HasCollectedAnswer;

    /// <summary>Gets a value indicating whether the row with submit, clear and skip is shown.</summary>
    public bool ShowAnswerActions => ShowSubmitButton || (IsRecalling && HasCollectedAnswer) || (IsAsking && CanSkip);

    private bool RecallAnswersDirectly => _round is { Items.Count: <= 1 };

    /// <summary>Gets a value indicating whether feedback to the last answer is shown.</summary>
    public bool HasFeedback => !string.IsNullOrEmpty(FeedbackText);

    /// <summary>Gets a value indicating whether a notice is shown.</summary>
    public bool HasNotice => !string.IsNullOrEmpty(NoticeText);

    /// <summary>Gets the stimulus mode of the current level.</summary>
    public DiceQuizMode Mode => _round?.Mode ?? DiceQuizLevelCatalog.ModeFor(1);

    /// <summary>Gets the current round, or <c>null</c>.</summary>
    internal DiceQuizRound? Round => _round;

    /// <summary>Gets the playing time without breaks.</summary>
    public TimeSpan PlayTime => _playedBefore + (IsPlaying ? Running() : TimeSpan.Zero);

    /// <summary>Takes the level chosen in the games menu.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, DiceQuizLevelCatalog.MaxLevel) : null;
        }
    }

    /// <summary>Pauses the clock and keeps the game when the page is left.</summary>
    public async Task PauseAsync()
    {
        StopReading();
        StopSound();
        Voice.Stop();
        if (!IsPlaying)
        {
            return;
        }

        PauseClock();
        try
        {
            await SaveSessionAsync();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Keeping the Durchgerüttelt game failed");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _clock?.Dispose();
        _clock = null;
        _reading?.Cancel();
        _reading?.Dispose();
        _reading = null;
        _playing?.Cancel();
        _playing?.Dispose();
        _playing = null;
    }

    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (_isLoaded)
        {
            if (IsPlaying && !PlayerPicker.IsVisible)
            {
                ResumeClock();
            }

            return;
        }

        _isLoaded = true;
        BackgroundFile = await _images.GetArtFileAsync(GameArt.WoodTableBackground);
        Stage = DiceQuizStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null && await _sessions.GetAsync(QuizType.DiceQuiz) is null);
    });

    [RelayCommand]
    private Task StartAsync() => RunSafeAsync(async () =>
    {
        if (!IsBriefing || _round is null)
        {
            return;
        }

        StopReading();
        await SaveSessionAsync();
        await EnterPhaseAsync();
    });

    [RelayCommand]
    private Task ContinueAsync() => RunSafeAsync(async () =>
    {
        if (!IsMemorizing || _round is null)
        {
            return;
        }

        StopSound();
        PauseClock();
        _round.Phase = _round.Questions.Count > 0 ? DiceQuizPhase.Distracting : DiceQuizPhase.Recalling;
        await SaveSessionAsync();
        await EnterPhaseAsync();
    });

    [RelayCommand]
    private Task ReplaySoundAsync() => RunSafeAsync(PlaySoundsAsync);

    [RelayCommand]
    private void ToggleCaption() => IsCaptionVisible = !IsCaptionVisible;

    private Task ChooseOptionAsync(string? option) => RunSafeAsync(async () =>
    {
        if (string.IsNullOrEmpty(option))
        {
            return;
        }

        if (IsAsking)
        {
            await AnswerAsync(option);
        }
        else if (IsRecalling && RecallAnswersDirectly)
        {
            await FinishRoundAsync(option);
        }
        else if (IsRecalling)
        {
            // Several remembered items: taps are collected in order and confirmed with the submit button.
            AnswerText = string.IsNullOrWhiteSpace(AnswerText) ? option : $"{AnswerText.TrimEnd()} {option}";
        }
    });

    [RelayCommand]
    private Task SubmitAnswerAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(AnswerText))
        {
            FeedbackText = AppResources.DiceQuizEnterAnswer;
            return;
        }

        if (IsAsking)
        {
            await AnswerAsync(AnswerText);
        }
        else if (IsRecalling)
        {
            await FinishRoundAsync(AnswerText);
        }
    });

    [RelayCommand]
    private Task SkipQuestionAsync() => RunSafeAsync(async () =>
    {
        if (IsAsking && CanSkip)
        {
            await AnswerAsync(null);
        }
    });

    [RelayCommand]
    private void ClearAnswer() => AnswerText = string.Empty;

    [RelayCommand]
    private Task SpeakAsync() => RunSafeAsync(async () =>
    {
        if (Voice.IsListening)
        {
            Voice.Stop();
            return;
        }

        if (!await Voice.RequestPermissionsAsync())
        {
            FeedbackText = AppResources.VoiceMicrophoneDenied;
            return;
        }

        var status = await Voice.ListenAsync(string.Empty, text => AnswerText = text);
        if (status == VoiceInputStatus.NotRecognized)
        {
            FeedbackText = AppResources.DiceQuizNotRecognized;
        }
    });

    /// <summary>
    /// Reads the briefing aloud when a level reaches it only if the admin enabled automatic reading of game briefings
    /// (issue #125); the round never waits for it. The manual "Vorlesen" button works either way.
    /// </summary>
    private void ReadBriefingAutomatically()
    {
        if (_settings.Current.AutoReadGameInstructions)
        {
            _ = ReadBriefingAsync();
        }
    }

    [RelayCommand]
    private async Task ReadBriefingAsync()
    {
        if (IsReading)
        {
            StopReading();
            return;
        }

        _reading = new CancellationTokenSource();
        IsReading = true;
        try
        {
            await _speech.SpeakAsync(BriefingText, _reading.Token);
        }
        finally
        {
            IsReading = false;
            _reading?.Dispose();
            _reading = null;
        }
    }

    [RelayCommand]
    private Task ContinueLaterAsync() => RunSafeAsync(async () =>
    {
        await PauseAsync();
        await _navigation.GoBackAsync();
    });

    /// <summary>
    /// Leaves the game by the back button. A running round asks first and then stays kept as an open game; without a
    /// running round, e.g. on the briefing or the result, the page simply closes.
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
                PauseClock();
                if (!await GameLeaveConfirmation.AskAsync(_dialogs))
                {
                    if (!PlayerPicker.IsVisible)
                    {
                        ResumeClock();
                    }

                    return;
                }
            }
            finally
            {
                _isConfirmingLeave = false;
            }
        }

        await PauseAsync();
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task EndGameAsync() => RunSafeAsync(async () =>
    {
        if (_round is null || _roundPlayer is null || !(IsBriefing || IsPlaying))
        {
            return;
        }

        var wasPlaying = IsPlaying;
        PauseClock();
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
            if (wasPlaying)
            {
                ResumeClock();
            }

            return;
        }

        await AbortAsync(GameAbortTrigger.EndedByUser, chosen.Reason);
        await _navigation.GoBackAsync();
    });

    [RelayCommand]
    private Task NextLevelAsync() => RunSafeAsync(async () =>
    {
        if (_roundPlayer is not null && _round is not null)
        {
            await StartNewRoundAsync(_roundPlayer, Math.Min(_round.Level.Level + 1, DiceQuizLevelCatalog.MaxLevel));
        }
    });

    [RelayCommand]
    private Task PlayAgainAsync() => RunSafeAsync(async () =>
    {
        if (_roundPlayer is not null && _round is not null)
        {
            await StartNewRoundAsync(_roundPlayer, _round.Level.Level);
        }
    });

    [RelayCommand]
    private Task BackToGamesAsync() => RunSafeAsync(_navigation.GoBackAsync);

    private async Task SwitchPlayerAsync()
    {
        PauseClock();
        await RunSafeAsync(() => PlayerPicker.ShowAsync(canCancel: _round is not null));
    }

    private Task OnSwitchCancelledAsync()
    {
        if (IsPlaying)
        {
            ResumeClock();
        }

        return Task.CompletedTask;
    }

    private Task OnPlayerChosenAsync(ActivePlayer player) => RunSafeAsync(async () =>
    {
        PlayerBar.Player = player;
        if (_round is null || _roundPlayer is null)
        {
            await PrepareFirstRoundAsync(player);
            return;
        }

        if (player.Kind == _roundPlayer.Kind)
        {
            _roundPlayer = player;
            if (IsPlaying)
            {
                ResumeClock();
            }

            return;
        }

        // Another player takes over: the running game counts as aborted and is dealt anew, e.g. without profile questions for a guest.
        if (IsBriefing || IsPlaying)
        {
            await AbortAsync(GameAbortTrigger.ProfileSwitched, reason: null);
        }

        await StartNewRoundAsync(player, level: null);
    });

    private async Task PrepareFirstRoundAsync(ActivePlayer player)
    {
        var kept = await _sessions.GetAsync(QuizType.DiceQuiz);
        if (kept is not null && _requestedLevel is null)
        {
            if (kept.Player == player.Kind)
            {
                try
                {
                    var restored = _engine.Restore(kept);
                    _sessionId = kept.Id;
                    _startedAtUtc = kept.StartedAtUtc;
                    _playedBefore = TimeSpan.FromSeconds(kept.ElapsedSeconds);
                    _roundPlayer = player;
                    ShowRound(restored);
                    return;
                }
                catch (FormatException ex)
                {
                    Logger.LogError(ex, "A kept Durchgerüttelt game was damaged and is replaced");
                    NoticeText = AppResources.DiceQuizRestoreFailed;
                }
            }
            else
            {
                await _scoring.RecordAbortAsync(new QuizAbort(QuizType.DiceQuiz, kept.Player, kept.DifficultyLevel, GameAbortTrigger.ProfileSwitched, null));
            }
        }

        if (kept is not null)
        {
            await _sessions.DeleteAsync(kept.Id);
        }

        await StartNewRoundAsync(player, PlayerPicker.ChosenLevel ?? _requestedLevel);
    }

    private async Task StartNewRoundAsync(ActivePlayer player, int? level)
    {
        PauseClock();
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.DiceQuiz)).Level : 1);
        var round = await _engine.CreateRoundAsync(chosenLevel, player.Kind);
        _roundPlayer = player;
        _sessionId = Guid.NewGuid();
        _startedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        _playedBefore = TimeSpan.Zero;
        ShowRound(round);
        await SaveSessionAsync();
    }

    private void ShowRound(DiceQuizRound round)
    {
        _round = round;
        _isFinishing = false;
        StopSound();
        TargetSamples = [];
        ChosenSamples = [];
        _memorizedBefore = TimeSpan.Zero;
        var culture = CultureInfo.CurrentCulture;
        var level = round.Level;
        Items = round.Items.Select(i => new DiceQuizItemViewModel(i)).ToList();
        IsSoundMode = round.Mode == DiceQuizMode.AnimalSounds;
        IsCaptionVisible = false;
        CaptionText = string.Join(", ", round.Items.Select(i => i.Name));
        LevelText = string.Format(culture, AppResources.PuzzleLevelFormat, level.Level);
        BriefingHeadline = string.Format(culture, AppResources.DiceQuizBriefingHeadlineFormat, level.Level, ModeTitle(round.Mode));
        BriefingText = DiceQuizBriefing.For(level, round.Mode);
        HasNextLevel = level.Level < DiceQuizLevelCatalog.MaxLevel;
        FeedbackText = null;
        AnswerText = string.Empty;
        OnPropertyChanged(nameof(Mode));
        Stage = DiceQuizStage.Briefing;
        ReadBriefingAutomatically();
    }

    private async Task EnterPhaseAsync()
    {
        if (_round is null)
        {
            return;
        }

        AnswerText = string.Empty;
        switch (_round.Phase)
        {
            case DiceQuizPhase.Memorizing:
                _memorizedBefore = TimeSpan.Zero;
                Stage = DiceQuizStage.Memorizing;
                PromptText = AppResources.DiceQuizMemorizePrompt;
                ResumeClock();
                if (IsSoundMode)
                {
                    await PlaySoundsAsync();
                }

                break;
            case DiceQuizPhase.Distracting:
                Stage = DiceQuizStage.Questions;
                ShowQuestion();
                ResumeClock();
                break;
            default:
                Stage = DiceQuizStage.Recall;
                ShowRecall();
                ResumeClock();
                break;
        }
    }

    private void ShowQuestion()
    {
        if (_round?.CurrentQuestion is not { } question)
        {
            return;
        }

        QuestionProgressText = string.Format(CultureInfo.CurrentCulture, AppResources.DiceQuizQuestionProgressFormat, _round.QuestionIndex + 1, _round.Questions.Count);
        QuestionText = question.Text;
        Options = question.Options.Select(o => new DiceQuizOptionViewModel(o, ChooseOptionAsync)).ToList();
        CanSkip = question.IsProfile;
        PromptText = question.IsProfile ? AppResources.DiceQuizProfileHint : AppResources.DiceQuizQuestionHint;
    }

    private void ShowRecall()
    {
        if (_round is null)
        {
            return;
        }

        QuestionProgressText = AppResources.DiceQuizRecallHeadline;
        QuestionText = DiceQuizBriefing.RecallQuestion(_round.Mode, _round.Items.Count);
        Options = DiceQuizItemPool.For(_round.Mode).Select(i => new DiceQuizOptionViewModel(i.Name, ChooseOptionAsync)).ToList();
        CanSkip = false;
        PromptText = AppResources.DiceQuizRecallHint;
    }

    private async Task AnswerAsync(string? input)
    {
        if (_round is null || _roundPlayer is null)
        {
            return;
        }

        var feedback = await _engine.AnswerQuestionAsync(_round, input, _roundPlayer.Kind);
        FeedbackText = feedback.Kind switch
        {
            DiceQuizFeedback.Right => AppResources.DiceQuizFeedbackRight,
            DiceQuizFeedback.Wrong => string.Format(CultureInfo.CurrentCulture, AppResources.DiceQuizFeedbackWrongFormat, feedback.CorrectAnswer),
            DiceQuizFeedback.NotRecognized => AppResources.DiceQuizNotRecognized,
            DiceQuizFeedback.Skipped => AppResources.DiceQuizFeedbackSkipped,
            _ => AppResources.DiceQuizFeedbackThanks
        };
        AnswerText = string.Empty;
        await SaveSessionAsync();
        if (_round.Phase == DiceQuizPhase.Recalling)
        {
            Stage = DiceQuizStage.Recall;
            ShowRecall();
        }
        else
        {
            ShowQuestion();
        }
    }

    private async Task FinishRoundAsync(string input)
    {
        if (_round is null || _roundPlayer is null || _isFinishing)
        {
            return;
        }

        _isFinishing = true;
        PauseClock();
        Voice.Stop();
        var recall = await _engine.EvaluateRecallAsync(_round, input);
        var score = DiceQuizScoring.Calculate(recall);
        var outcome = await _scoring.RecordRoundAsync(new QuizRoundResult(
            QuizType.DiceQuiz, _roundPlayer.Kind, _round.Level.Level, score, _playedBefore, _round.Questions.Count + 1, IsCompleted: true));
        await _engine.CompleteRoundAsync(_round, _roundPlayer.Kind, recall);
        await _sessions.DeleteAsync(_sessionId);

        var culture = CultureInfo.CurrentCulture;
        var wanted = string.Join(", ", _round.Items.Select(i => i.Name));
        if (recall.Outcome == MatchOutcome.Unknown)
        {
            ResultTitle = AppResources.DiceQuizNotRecognizedTitle;
            ResultText = string.Format(culture, AppResources.DiceQuizNotRecognizedResultFormat, wanted);
        }
        else
        {
            ResultTitle = score.ScoreValue >= 99.5 ? AppResources.DiceQuizPraiseGreat
                : score.ScoreValue >= 50 ? AppResources.DiceQuizPraiseGood
                : AppResources.DiceQuizPraiseDone;
            ResultText = string.Format(culture, AppResources.DiceQuizResultFormat, Math.Round(outcome.ScoreValue).ToString("0", culture), recall.Hits, recall.Expected, wanted);
        }

        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        FeedbackText = null;
        Options = [];
        BuildSampleReview(input);
        Stage = DiceQuizStage.Finished;
        if (outcome.IsRecorded)
        {
            await RefreshInvitationAsync();
        }
    }

    private async Task PlaySoundsAsync()
    {
        if (_round is null || !IsSoundMode)
        {
            return;
        }

        StopSound();
        var playing = new CancellationTokenSource();
        _playing = playing;
        IsPlayingSound = true;
        try
        {
            var played = true;
            foreach (var item in _round.Items)
            {
                var file = item.SoundAsset is null ? null : await _images.GetArtFileAsync(item.SoundAsset, playing.Token);
                played &= file is not null && await _audio.PlayAsync(file, playing.Token);
                await Task.Delay(SoundGap, _timeProvider, playing.Token);
            }

            if (!played)
            {
                // Without sound the names stand in, so the round stays playable.
                IsCaptionVisible = true;
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped by leaving the step.
        }
        finally
        {
            IsPlayingSound = false;
            if (ReferenceEquals(_playing, playing))
            {
                _playing = null;
            }

            playing.Dispose();
        }
    }

    /// <summary>Lists the searched animal sounds and, if the answer differs, the sounds the player named.</summary>
    private void BuildSampleReview(string input)
    {
        if (_round is null || !IsSoundMode)
        {
            return;
        }

        var searched = _round.Items;
        var named = _engine.ResolveNamedItems(_round, input);
        var sameAsSearched = named.Select(i => i.Key).Order(StringComparer.Ordinal)
            .SequenceEqual(searched.Select(i => i.Key).Order(StringComparer.Ordinal));
        TargetSamples = searched.Select(CreateSample).ToList();
        ChosenSamples = sameAsSearched ? [] : named.Select(CreateSample).ToList();
    }

    private DiceQuizSampleViewModel CreateSample(DiceQuizItem item) => new(item, PlaySampleAsync);

    /// <summary>
    /// Plays one sample of the result. A sample that still plays is stopped and awaited first, so sounds never overlap;
    /// a later tap during that wait wins.
    /// </summary>
    private async Task PlaySampleAsync(DiceQuizSampleViewModel sample)
    {
        if (!IsFinished)
        {
            return;
        }

        var ticket = ++_sampleTicket;
        StopSound();
        await _samplePlayback;
        if (ticket != _sampleTicket || !IsFinished)
        {
            return;
        }

        NoticeText = null;
        var playing = new CancellationTokenSource();
        _playing = playing;
        _samplePlayback = RunSampleAsync(sample, playing);
        await _samplePlayback;
    }

    private async Task RunSampleAsync(DiceQuizSampleViewModel sample, CancellationTokenSource playing)
    {
        sample.IsPlaying = true;
        try
        {
            var file = sample.SoundAsset is null ? null : await _images.GetArtFileAsync(sample.SoundAsset, playing.Token);
            var played = file is not null && await _audio.PlayAsync(file, playing.Token);
            if (!played && !playing.IsCancellationRequested)
            {
                NoticeText = AppResources.DiceQuizSampleUnavailable;
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped by another sample, the next round or leaving the page.
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Replaying a Durchgerüttelt sound failed");
            NoticeText = AppResources.DiceQuizSampleUnavailable;
        }
        finally
        {
            sample.IsPlaying = false;
            if (ReferenceEquals(_playing, playing))
            {
                _playing = null;
            }

            playing.Dispose();
        }
    }

    private async Task AbortAsync(GameAbortTrigger trigger, AbortReason? reason)
    {
        if (_round is null || _roundPlayer is null)
        {
            return;
        }

        PauseClock();
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.DiceQuiz, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
        await _sessions.DeleteAsync(_sessionId);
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

    private Task SaveSessionAsync() => _round is null || _roundPlayer is null || _isFinishing
        ? Task.CompletedTask
        : _sessions.SaveAsync(_round.ToSession(_sessionId, _roundPlayer.Kind, PlayTime, _startedAtUtc, _timeProvider.GetUtcNow().UtcDateTime));

    private TimeSpan Running() => _runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero;

    private void ResumeClock()
    {
        if (_runningSince is not null || !IsPlaying)
        {
            return;
        }

        _runningSince = _timeProvider.GetUtcNow();
        UpdateClock();
        // One-shot ticks re-armed after each tick never pile up while the dispatcher is busy.
        _clock = _timeProvider.CreateTimer(_ => _dispatcher.Post(OnTick), null, TickInterval, Timeout.InfiniteTimeSpan);
    }

    private void PauseClock()
    {
        _clock?.Dispose();
        _clock = null;
        if (_runningSince is null)
        {
            return;
        }

        var running = Running();
        _playedBefore += running;
        if (IsMemorizing)
        {
            _memorizedBefore += running;
        }

        _runningSince = null;
    }

    private async void OnTick()
    {
        try
        {
            if (!IsPlaying)
            {
                return;
            }

            UpdateClock();
            if (IsMemorizing && _round is not null && !IsPlayingSound && MemorizeTime() >= _round.Level.ViewingTime)
            {
                await ContinueAsync();
                return;
            }

            _clock?.Change(TickInterval, Timeout.InfiniteTimeSpan);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Moving on in the Durchgerüttelt failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private TimeSpan MemorizeTime() => _memorizedBefore + (IsMemorizing ? Running() : TimeSpan.Zero);

    private void UpdateClock()
    {
        if (IsMemorizing && _round is not null)
        {
            var seconds = Math.Max(0, (int)Math.Ceiling((_round.Level.ViewingTime - MemorizeTime()).TotalSeconds));
            TimeText = string.Format(CultureInfo.CurrentCulture, AppResources.DiceQuizSecondsLeftFormat, seconds);
            return;
        }

        TimeText = string.Empty;
    }

    private void StopReading() => _reading?.Cancel();

    private void StopSound() => _playing?.Cancel();

    private static string ModeTitle(DiceQuizMode mode) => mode switch
    {
        DiceQuizMode.Dice => AppResources.DiceQuizModeDice,
        DiceQuizMode.Symbols => AppResources.DiceQuizModeSymbols,
        DiceQuizMode.Colors => AppResources.DiceQuizModeColors,
        DiceQuizMode.Numbers => AppResources.DiceQuizModeNumbers,
        DiceQuizMode.Words => AppResources.DiceQuizModeWords,
        _ => AppResources.DiceQuizModeSounds
    };
}
