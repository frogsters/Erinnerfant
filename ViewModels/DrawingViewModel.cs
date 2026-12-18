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
/// The drawing game "Malstunde" (issue #48): "Wer spielt?", the level briefing read aloud at every level start, on memory
/// levels a calm look at the template, then tracing the template with the finger on the square drawing area with
/// "Nochmal zeichnen" and "Fertig", and the friendly result with the drawing over the template, "Nächste Stufe",
/// "Nochmal" and "Zurück".
/// </summary>
/// <remarks>
/// A round is short and not kept: leaving the page pauses it, the drawing stays and a memory look starts again. Only
/// actively ending the round or another player taking over counts as an abort (issue #26).
/// </remarks>
public sealed partial class DrawingViewModel : ViewModelBase, IDisposable
{
    /// <summary>The query parameter with the level chosen by hand; without it the adaptive engine picks the level.</summary>
    internal const string LevelParameter = ImagePuzzleViewModel.LevelParameter;

    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    private readonly IDrawingGameEngine _engine;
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
    private DrawingRound? _round;
    private ActivePlayer? _roundPlayer;
    private ITimer? _step;
    private CancellationTokenSource? _reading;
    private DateTimeOffset? _runningSince;
    private TimeSpan _playedBefore;
    private int _memorizeSecondsLeft;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isPaused;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsMemorizing), nameof(IsDrawing), nameof(IsPlaying), nameof(IsFinished), nameof(IsCanvasVisible))]
    private DrawingStage stage = DrawingStage.Loading;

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
    private string canvasDescription = string.Empty;

    [ObservableProperty]
    private DrawingTemplate? template;

    [ObservableProperty]
    private DrawingGuideMode guideMode = DrawingGuideMode.Full;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FinishCommand), nameof(ClearCommand))]
    private bool hasDrawing;

    [ObservableProperty]
    private string resultTitle = string.Empty;

    [ObservableProperty]
    private string resultText = string.Empty;

    [ObservableProperty]
    private string partsText = string.Empty;

    [ObservableProperty]
    private bool isNewPersonalBest;

    [ObservableProperty]
    private bool isGuestResult;

    [ObservableProperty]
    private bool hasNextLevel;

    /// <summary>
    /// Initializes a new instance of the <see cref="DrawingViewModel"/> class.
    /// </summary>
    public DrawingViewModel(
        IDrawingGameEngine engine,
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
        ILogger<DrawingViewModel> logger,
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
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.Drawing, ct), logger);
        AttachScaffold(exitPlacement);
        Sketch.StrokeCompleted += OnStrokeCompleted;
    }

    /// <summary>Gets the persistent player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets the strokes of the drawing area; the drawing view feeds the finger positions into it.</summary>
    public DrawingSketch Sketch { get; } = new();

    /// <summary>Gets a value indicating whether the level briefing is shown.</summary>
    public bool IsBriefing => Stage == DrawingStage.Briefing;

    /// <summary>Gets a value indicating whether the template is shown to be remembered.</summary>
    public bool IsMemorizing => Stage == DrawingStage.Memorizing;

    /// <summary>Gets a value indicating whether the player draws.</summary>
    public bool IsDrawing => Stage == DrawingStage.Drawing;

    /// <summary>Gets a value indicating whether a round is running.</summary>
    public bool IsPlaying => IsMemorizing || IsDrawing;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == DrawingStage.Finished;

    /// <summary>Gets a value indicating whether the drawing area is shown: while playing and with the result.</summary>
    public bool IsCanvasVisible => IsPlaying || IsFinished;

    /// <summary>Gets the level of the shown round, or 0 before the first round.</summary>
    public int Level => _round?.Level.Level ?? 0;

    /// <summary>Gets the last evaluation of the drawing, or <c>null</c> before the first stroke.</summary>
    public DrawingEvaluation? Evaluation { get; private set; }

    /// <summary>Gets the playing time of the round without breaks.</summary>
    public TimeSpan PlayTime => _playedBefore + Running();

    /// <summary>Takes the level of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, DrawingLevelCatalog.MaxLevel) : null;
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
        Sketch.StrokeCompleted -= OnStrokeCompleted;
        CancelStep();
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
        BackgroundFile = await _images.GetArtFileAsync(GameArt.DrawingStudioBackground);
        Stage = DrawingStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null);
    });

    /// <summary>Starts the round after the briefing: with the look at the template on memory levels, else with drawing.</summary>
    [RelayCommand]
    private void Start()
    {
        if (Stage != DrawingStage.Briefing || _round is null)
        {
            return;
        }

        StopReading();
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        if (_round.Level.IsFromMemory)
        {
            BeginMemorizing();
        }
        else
        {
            BeginDrawing();
        }
    }

    /// <summary>Removes all strokes so the player can draw again.</summary>
    [RelayCommand(CanExecute = nameof(HasDrawing))]
    private void Clear()
    {
        if (IsDrawing)
        {
            Sketch.Clear();
        }
    }

    /// <summary>Hands in the drawing and shows the result.</summary>
    [RelayCommand(CanExecute = nameof(HasDrawing))]
    private Task FinishAsync() => RunSafeAsync(async () =>
    {
        if (IsDrawing && !Sketch.IsEmpty && !_isPaused)
        {
            await FinishRoundAsync();
        }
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
                    AppResources.DrawingLeaveTitle,
                    AppResources.DrawingLeaveMessage,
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
            await StartNewRoundAsync(_roundPlayer, Math.Min(_round.Level.Level + 1, DrawingLevelCatalog.MaxLevel));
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
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.Drawing)).Level : 1);
        var round = _engine.CreateRound(chosenLevel);
        _round = round;
        _roundPlayer = player;
        _playedBefore = TimeSpan.Zero;
        _runningSince = null;
        _isPaused = false;
        _isFinishing = false;
        PlayerBar.Player = player;
        Sketch.IsEnabled = false;
        Sketch.Clear();
        Evaluation = null;

        var culture = CultureInfo.CurrentCulture;
        var parameters = round.Level;
        var figure = DrawingBriefing.NameOf(round.Template.Figure);
        LevelText = string.Format(culture, AppResources.PuzzleLevelFormat, parameters.Level);
        BriefingHeadline = string.Format(culture, AppResources.DrawingBriefingHeadlineFormat, parameters.Level, figure);
        BriefingText = DrawingBriefing.For(parameters);
        CanvasDescription = string.Format(culture, AppResources.DrawingCanvasDescriptionFormat, figure);
        HasNextLevel = parameters.Level < DrawingLevelCatalog.MaxLevel;
        Template = round.Template;
        GuideMode = DrawingGuideMode.Full;
        UpdateProgress();
        OnPropertyChanged(nameof(Level));
        Stage = DrawingStage.Briefing;

        ReadBriefingAutomatically();
    }

    private void BeginMemorizing()
    {
        Sketch.IsEnabled = false;
        GuideMode = DrawingGuideMode.Full;
        _memorizeSecondsLeft = (int)Math.Ceiling(_round!.Level.MemorizeTime.TotalSeconds);
        PromptText = string.Format(CultureInfo.CurrentCulture, AppResources.DrawingPromptMemorizeFormat, _memorizeSecondsLeft);
        Stage = DrawingStage.Memorizing;
        Schedule(Tick);
    }

    private void BeginDrawing()
    {
        CancelStep();
        var level = _round!.Level;
        GuideMode = level.GuideMode;
        PromptText = string.Format(
            CultureInfo.CurrentCulture,
            level.IsFromMemory ? AppResources.DrawingPromptMemoryFormat : AppResources.DrawingPromptDrawFormat,
            DrawingBriefing.NameOf(level.Figure));
        Stage = DrawingStage.Drawing;
        Sketch.IsEnabled = true;
    }

    private void Step()
    {
        if (_round is null || _isPaused || !IsMemorizing)
        {
            return;
        }

        _memorizeSecondsLeft--;
        if (_memorizeSecondsLeft <= 0)
        {
            BeginDrawing();
            return;
        }

        PromptText = string.Format(CultureInfo.CurrentCulture, AppResources.DrawingPromptMemorizeFormat, _memorizeSecondsLeft);
        Schedule(Tick);
    }

    private void OnStrokeCompleted(object? sender, EventArgs e)
    {
        try
        {
            HasDrawing = !Sketch.IsEmpty;
            Evaluation = _round is null ? null : _engine.Evaluate(_round, Sketch.Strokes);
            UpdateProgress();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Checking the Malstunde drawing failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private async Task FinishRoundAsync()
    {
        if (_round is null || _roundPlayer is null || _isFinishing)
        {
            return;
        }

        _isFinishing = true;
        Sketch.IsEnabled = false;
        var playTime = PlayTime;
        _playedBefore = playTime;
        _runningSince = null;
        var evaluation = _engine.Evaluate(_round, Sketch.Strokes);
        Evaluation = evaluation;
        var level = _round.Level;
        var score = DrawingScoring.Calculate(evaluation, level);
        var outcome = await _scoring.RecordRoundAsync(
            new QuizRoundResult(QuizType.Drawing, _roundPlayer.Kind, level.Level, score, playTime, evaluation.StrokeCount, IsCompleted: true));
        if (_roundPlayer.IsMainUser)
        {
            await RecordStrokeHistoryAsync(_round, evaluation, playTime);
        }

        var culture = CultureInfo.CurrentCulture;
        var points = Math.Round(outcome.ScoreValue).ToString("0", culture);
        ResultTitle = outcome.ScoreValue >= 90 ? AppResources.DrawingPraiseGreat
            : outcome.ScoreValue >= 70 ? AppResources.DrawingPraiseGood
            : AppResources.DrawingPraiseDone;
        ResultText = string.Format(culture, AppResources.DrawingResultFormat, points, evaluation.CompletedParts, evaluation.Parts.Count);
        PartsText = DescribeParts(evaluation, level.Figure);
        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        GuideMode = DrawingGuideMode.Full;
        Stage = DrawingStage.Finished;

        if (outcome.IsRecorded)
        {
            await RefreshInvitationAsync();
        }
    }

    private async Task RecordStrokeHistoryAsync(DrawingRound round, DrawingEvaluation evaluation, TimeSpan playTime)
    {
        try
        {
            await _engine.RecordStrokeHistoryAsync(round, evaluation, playTime);
        }
        catch (Exception ex)
        {
            // The stroke history is a silent extra for the admin; the result stays on screen.
            Logger.LogError(ex, "Storing the Malstunde stroke history failed");
        }
    }

    private async Task AbortAsync(GameAbortTrigger trigger, AbortReason? reason)
    {
        if (_round is null || _roundPlayer is null)
        {
            return;
        }

        CancelStep();
        Sketch.IsEnabled = false;
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.Drawing, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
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
                Logger.LogInformation("The device cannot read the Malstunde briefing aloud");
            }
        }
        catch (OperationCanceledException)
        {
            // Reading was stopped by the player or by the start of the round.
        }
        catch (Exception ex)
        {
            // Reading aloud is a help; the briefing stays readable on screen.
            Logger.LogWarning(ex, "Reading the Malstunde briefing aloud failed");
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
        Sketch.EndStroke();
        Sketch.IsEnabled = false;
        _playedBefore += Running();
        _runningSince = null;
    }

    private void ResumeRound()
    {
        if (!_isPaused || !IsPlaying)
        {
            return;
        }

        // The drawing stays; an interrupted look at the template starts again from the beginning.
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        if (IsMemorizing)
        {
            BeginMemorizing();
        }
        else
        {
            Sketch.IsEnabled = true;
        }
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

    private void OnStep()
    {
        try
        {
            Step();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Advancing the Malstunde round failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private void UpdateProgress()
    {
        var total = _round?.Template.Parts.Count ?? 0;
        ProgressText = string.Format(CultureInfo.CurrentCulture, AppResources.DrawingProgressFormat, Evaluation?.CompletedParts ?? 0, total);
    }

    private TimeSpan Running() => _runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero;

    private static string DescribeParts(DrawingEvaluation evaluation, DrawingFigure figure)
    {
        var culture = CultureInfo.CurrentCulture;
        var lines = new List<string>();
        var done = evaluation.Parts.Where(p => p.IsComplete).Select(p => p.Part).ToList();
        var missing = evaluation.Parts.Where(p => !p.IsComplete).Select(p => p.Part).ToList();
        if (done.Count > 0)
        {
            lines.Add(string.Format(culture, AppResources.DrawingPartsDoneFormat, DrawingBriefing.PartList(done, figure)));
        }

        if (missing.Count > 0)
        {
            lines.Add(string.Format(culture, AppResources.DrawingPartsMissingFormat, DrawingBriefing.PartList(missing, figure)));
        }

        return string.Join(Environment.NewLine, lines);
    }
}
