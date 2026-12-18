using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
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
/// The picture puzzle (issue #27): "Wer spielt?", the level briefing with read-aloud, the board with drag and drop, tap
/// to swap and quarter turns, the clock with the optional time limit, and the friendly result.
/// </summary>
/// <remarks>
/// The game is kept after every move, so leaving it for the start page loses nothing: the start page offers to continue
/// it. It only counts as an abort when the player actively ends it or another player takes over (issue #26).
/// </remarks>
public sealed partial class ImagePuzzleViewModel : ViewModelBase, IDisposable
{
    /// <summary>The query parameter with the level chosen by hand; without it a kept game is continued.</summary>
    internal const string LevelParameter = "level";

    /// <summary>The remaining time from which the clock is highlighted.</summary>
    public static readonly TimeSpan LowTimeWarning = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly IImagePuzzleEngine _engine;
    private readonly IAdaptiveEngine _adaptive;
    private readonly IScoringEngine _scoring;
    private readonly IGameSessionRepository _sessions;
    private readonly IGameImageStore _images;
    private readonly ITextToSpeechService _speech;
    private readonly ISettingsService _settings;
    private readonly IQuizInvitationService _invitations;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private ImagePuzzleRound? _round;
    private ActivePlayer? _roundPlayer;
    private Guid _sessionId;
    private DateTime _startedAtUtc;
    private TimeSpan _elapsedBefore;
    private DateTimeOffset? _runningSince;
    private ITimer? _clock;
    private CancellationTokenSource? _reading;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsPlaying), nameof(IsFinished), nameof(ShowsReference), nameof(ShowsSolvedPicture), nameof(CanRotate))]
    [NotifyCanExecuteChangedFor(nameof(RotateCommand))]
    private PuzzleStage stage = PuzzleStage.Loading;

    [ObservableProperty]
    private IReadOnlyList<PuzzlePieceViewModel> pieces = [];

    [ObservableProperty]
    private string? photoFile;

    [ObservableProperty]
    private string? backgroundFile;

    [ObservableProperty]
    private int gridSize = 3;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsReference))]
    private bool showsHelperGrid;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRotate))]
    [NotifyCanExecuteChangedFor(nameof(RotateCommand))]
    private bool allowsRotation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRotate))]
    [NotifyCanExecuteChangedFor(nameof(RotateCommand))]
    private PuzzlePieceViewModel? selectedPiece;

    [ObservableProperty]
    private string levelText = string.Empty;

    [ObservableProperty]
    private string briefingHeadline = string.Empty;

    [ObservableProperty]
    private string briefingText = string.Empty;

    [ObservableProperty]
    private string movesText = string.Empty;

    [ObservableProperty]
    private string correctText = string.Empty;

    [ObservableProperty]
    private string timeText = string.Empty;

    [ObservableProperty]
    private bool hasTimeLimit;

    [ObservableProperty]
    private bool isTimeLow;

    [ObservableProperty]
    private bool isReading;

    [ObservableProperty]
    private string resultTitle = string.Empty;

    [ObservableProperty]
    private string resultText = string.Empty;

    [ObservableProperty]
    private bool isNewPersonalBest;

    [ObservableProperty]
    private bool isGuestResult;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPhotoCaption))]
    private string? photoCaption;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string? noticeText;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImagePuzzleViewModel"/> class.
    /// </summary>
    public ImagePuzzleViewModel(
        IImagePuzzleEngine engine,
        IAdaptiveEngine adaptive,
        IScoringEngine scoring,
        IGameSessionRepository sessions,
        IPlayerService players,
        IGameImageStore images,
        ITextToSpeechService speech,
        ISettingsService settings,
        IQuizInvitationService invitations,
        INavigationService navigation,
        IDialogService dialogs,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ILogger<ImagePuzzleViewModel> logger,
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
        _invitations = invitations;
        _navigation = navigation;
        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        PlayerBar = new PlayerBarViewModel(SwitchPlayerAsync);
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.ImagePuzzle, ct), logger);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the persistent player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets a value indicating whether the level briefing is shown.</summary>
    public bool IsBriefing => Stage == PuzzleStage.Briefing;

    /// <summary>Gets a value indicating whether the board is played.</summary>
    public bool IsPlaying => Stage == PuzzleStage.Playing;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == PuzzleStage.Finished;

    /// <summary>Gets a value indicating whether the finished picture is shown next to the board, on the helper levels.</summary>
    public bool ShowsReference => ShowsHelperGrid && IsPlaying;

    /// <summary>
    /// Gets a value indicating whether the solved picture stays on screen above the result: after a solved round, whole
    /// and without piece gaps. A round ended by the time limit does not show it.
    /// </summary>
    public bool ShowsSolvedPicture => IsFinished && _round?.Board.IsSolved == true;

    /// <summary>Gets a value indicating whether a notice is shown.</summary>
    public bool HasNotice => !string.IsNullOrEmpty(NoticeText);

    /// <summary>Gets a value indicating whether the solved gallery photo carries a personal description (issue #128).</summary>
    public bool HasPhotoCaption => !string.IsNullOrWhiteSpace(PhotoCaption);

    /// <summary>Gets a value indicating whether the selected piece can be turned.</summary>
    public bool CanRotate => AllowsRotation && SelectedPiece is not null && IsPlaying;

    /// <summary>Gets the playing time of the round without breaks.</summary>
    public TimeSpan Elapsed => _elapsedBefore + (_runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero);

    /// <summary>Creates the navigation parameters of the page.</summary>
    /// <param name="level">The level chosen by hand, or <c>null</c> to continue a kept game or let the adaptive engine decide.</param>
    public static IDictionary<string, object> CreateParameters(int? level)
    {
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal);
        if (level is { } value)
        {
            parameters[LevelParameter] = value;
        }

        return parameters;
    }

    /// <summary>Formats a playing time as minutes and seconds, e.g. "2:05".</summary>
    public static string FormatClock(TimeSpan time)
    {
        var seconds = Math.Max(0, (int)Math.Ceiling(time.TotalSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    }

    /// <summary>Takes the level of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, ImagePuzzleLevelCatalog.MaxLevel) : null;
        }
    }

    /// <summary>Pauses the clock and keeps the game, e.g. when the page is left or the app goes to the background.</summary>
    public async Task PauseAsync()
    {
        StopReading();
        if (Stage != PuzzleStage.Playing)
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
            Logger.LogError(ex, "Keeping the picture puzzle failed");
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
    }

    /// <summary>Asks "Wer spielt?" on the first visit and resumes the clock when the page is shown again.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (_isLoaded)
        {
            if (Stage == PuzzleStage.Playing && !PlayerPicker.IsVisible)
            {
                ResumeClock();
            }

            return;
        }

        _isLoaded = true;
        BackgroundFile = await _images.GetArtFileAsync(GameArt.WoodTableBackground);
        Stage = PuzzleStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null && await _sessions.GetAsync(QuizType.ImagePuzzle) is null);
    });

    /// <summary>Starts playing after the briefing.</summary>
    [RelayCommand]
    private void Start()
    {
        if (Stage != PuzzleStage.Briefing)
        {
            return;
        }

        StopReading();
        Stage = PuzzleStage.Playing;
        OnPropertyChanged(nameof(CanRotate));
        ResumeClock();
    }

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

    /// <summary>Reads the briefing aloud, or stops reading.</summary>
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

    /// <summary>Selects a piece; tapping a second piece swaps the two, tapping the selected one again deselects it.</summary>
    [RelayCommand]
    private Task SelectPieceAsync(PuzzlePieceViewModel? piece) => RunSafeAsync(async () =>
    {
        if (piece is null || !IsPlaying || _round is null)
        {
            return;
        }

        if (SelectedPiece is null)
        {
            Select(piece);
            return;
        }

        var from = SelectedPiece.Slot;
        Select(null);
        if (from != piece.Slot)
        {
            await ApplyAsync(_round.Board.Move(from, piece.Slot));
        }
    });

    /// <summary>Moves a dragged piece onto the slot it was dropped on; the piece lying there takes the freed slot.</summary>
    [RelayCommand]
    private Task MovePieceAsync(PuzzleMove? move) => RunSafeAsync(async () =>
    {
        if (move is null || !IsPlaying || _round is null || move.FromSlot == move.ToSlot)
        {
            return;
        }

        Select(null);
        await ApplyAsync(_round.Board.Move(move.FromSlot, move.ToSlot));
    });

    /// <summary>Turns the selected piece a quarter clockwise.</summary>
    [RelayCommand(CanExecute = nameof(CanRotate))]
    private Task RotateAsync() => RunSafeAsync(async () =>
    {
        if (_round is null || SelectedPiece is null)
        {
            return;
        }

        await ApplyAsync(_round.Board.Rotate(SelectedPiece.Slot));
    });

    /// <summary>Leaves the game without ending it; the start page offers to continue it.</summary>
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

    /// <summary>Ends the game early after asking for an optional reason; counts as an abort of the main user.</summary>
    [RelayCommand]
    private Task EndGameAsync() => RunSafeAsync(async () =>
    {
        if (_round is null || _roundPlayer is null || Stage is not (PuzzleStage.Briefing or PuzzleStage.Playing))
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

    /// <summary>Starts the next round: the adaptive level for the main user, the same level for a guest.</summary>
    [RelayCommand]
    private Task NextRoundAsync() => RunSafeAsync(async () =>
    {
        if (_roundPlayer is null)
        {
            return;
        }

        var level = _roundPlayer.IsMainUser ? (int?)null : _round?.Level.Level;
        await StartNewRoundAsync(_roundPlayer, level);
    });

    /// <summary>Returns to the games menu after a round.</summary>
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

        // Another player takes over: the running game counts as aborted and is shuffled anew for the new player.
        if (Stage is PuzzleStage.Briefing or PuzzleStage.Playing)
        {
            await AbortAsync(GameAbortTrigger.ProfileSwitched, reason: null);
        }

        await StartNewRoundAsync(player, level: null);
    });

    private async Task PrepareFirstRoundAsync(ActivePlayer player)
    {
        var kept = await _sessions.GetAsync(QuizType.ImagePuzzle);
        if (kept is not null && _requestedLevel is null)
        {
            if (kept.Player == player.Kind)
            {
                try
                {
                    var restored = _engine.Restore(kept);
                    await ShowRoundAsync(restored, player, kept.Id, kept.StartedAtUtc, TimeSpan.FromSeconds(kept.ElapsedSeconds));
                    Stage = PuzzleStage.Briefing;
                    ReadBriefingAutomatically();
                    return;
                }
                catch (FormatException ex)
                {
                    Logger.LogError(ex, "A kept picture puzzle was damaged and is replaced");
                    NoticeText = AppResources.PuzzleRestoreFailed;
                }
            }
            else
            {
                // The kept game belonged to the other player, so it ends with the profile switch.
                await _scoring.RecordAbortAsync(new QuizAbort(QuizType.ImagePuzzle, kept.Player, kept.DifficultyLevel, GameAbortTrigger.ProfileSwitched, null));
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
        Select(null);
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.ImagePuzzle)).Level : 1);
        var round = await _engine.CreateRoundAsync(chosenLevel);
        await ShowRoundAsync(round, player, Guid.NewGuid(), _timeProvider.GetUtcNow().UtcDateTime, TimeSpan.Zero);
        await SaveSessionAsync();
        Stage = PuzzleStage.Briefing;
        ReadBriefingAutomatically();
    }

    private async Task ShowRoundAsync(ImagePuzzleRound round, ActivePlayer player, Guid sessionId, DateTime startedAtUtc, TimeSpan elapsed)
    {
        PauseClock();
        _round = round;
        _roundPlayer = player;
        _sessionId = sessionId;
        _startedAtUtc = startedAtUtc;
        _elapsedBefore = elapsed;
        _isFinishing = false;
        PlayerBar.Player = player;
        PhotoFile = await _images.GetPhotoFileAsync(round.Photo);
        PhotoCaption = null;

        var level = round.Level;
        GridSize = level.GridSize;
        ShowsHelperGrid = level.ShowsHelperGrid;
        AllowsRotation = level.RotatesPieces;
        HasTimeLimit = level.HasTimeLimit;
        LevelText = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleLevelFormat, level.Level);
        BriefingHeadline = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleBriefingHeadlineFormat, level.Level);
        BriefingText = ImagePuzzleBriefing.For(level);
        Pieces = new ReadOnlyCollection<PuzzlePieceViewModel>(
            Enumerable.Range(0, level.PieceCount).Select(slot => new PuzzlePieceViewModel(slot, level.GridSize, level.ShowsHelperGrid)).ToList());
        RefreshBoard();
        UpdateClock();
    }

    private async Task ApplyAsync(bool changed)
    {
        if (!changed || _round is null)
        {
            return;
        }

        RefreshBoard();
        if (_round.Board.IsSolved)
        {
            await FinishRoundAsync(isCompleted: true);
        }
        else
        {
            await SaveSessionAsync();
        }
    }

    private void RefreshBoard()
    {
        if (_round is null)
        {
            return;
        }

        var board = _round.Board;
        foreach (var piece in Pieces)
        {
            piece.Update(board.GetPieceAt(piece.Slot), board.GetQuarterTurnsAt(piece.Slot), board.IsCorrect(piece.Slot));
        }

        MovesText = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleMovesFormat, board.Moves);
        CorrectText = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleCorrectFormat, board.CorrectCount, board.PieceCount);
    }

    private async Task FinishRoundAsync(bool isCompleted)
    {
        if (_round is null || _roundPlayer is null || _isFinishing)
        {
            return;
        }

        _isFinishing = true;
        PauseClock();
        Select(null);
        var level = _round.Level;
        var board = _round.Board;
        var elapsed = level.TimeLimit is { } limit && !isCompleted ? limit : _elapsedBefore;
        var score = SpatialOrientationScoring.Calculate(level, board.CorrectCount, board.Moves, board.MinimumMoves, elapsed);
        var outcome = await _scoring.RecordRoundAsync(
            new QuizRoundResult(QuizType.ImagePuzzle, _roundPlayer.Kind, level.Level, score, elapsed, board.Moves, isCompleted));
        await _sessions.DeleteAsync(_sessionId);

        var culture = CultureInfo.CurrentCulture;
        var points = Math.Round(outcome.ScoreValue).ToString("0", culture);
        ResultTitle = !isCompleted ? AppResources.PuzzleTimeUpTitle
            : outcome.ScoreValue >= 90 ? AppResources.PuzzlePraiseGreat
            : outcome.ScoreValue >= 70 ? AppResources.PuzzlePraiseGood
            : AppResources.PuzzlePraiseDone;
        ResultText = isCompleted
            ? string.Format(culture, AppResources.PuzzleResultFormat, points, board.Moves, FormatClock(elapsed))
            : string.Format(culture, AppResources.PuzzleTimeUpFormat, board.CorrectCount, board.PieceCount, points);
        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        PhotoCaption = isCompleted && !string.IsNullOrWhiteSpace(_round.Photo.Caption)
            ? _round.Photo.Caption.Trim()
            : null;
        Stage = PuzzleStage.Finished;
        OnPropertyChanged(nameof(CanRotate));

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

        PauseClock();
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.ImagePuzzle, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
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
        : _sessions.SaveAsync(_round.ToSession(_sessionId, _roundPlayer.Kind, Elapsed, _startedAtUtc, _timeProvider.GetUtcNow().UtcDateTime));

    private void Select(PuzzlePieceViewModel? piece)
    {
        if (SelectedPiece is not null)
        {
            SelectedPiece.IsSelected = false;
        }

        SelectedPiece = piece;
        if (piece is not null)
        {
            piece.IsSelected = true;
        }
    }

    private void ResumeClock()
    {
        if (_runningSince is not null)
        {
            return;
        }

        _runningSince = _timeProvider.GetUtcNow();
        _clock = _timeProvider.CreateTimer(_ => _dispatcher.Post(OnTick), null, TickInterval, TickInterval);
    }

    private void PauseClock()
    {
        _clock?.Dispose();
        _clock = null;
        if (_runningSince is not null)
        {
            _elapsedBefore = Elapsed;
            _runningSince = null;
        }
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
            if (_round?.Level.TimeLimit is { } limit && Elapsed >= limit)
            {
                await FinishRoundAsync(isCompleted: false);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Ending the picture puzzle round failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private void UpdateClock()
    {
        var elapsed = Elapsed;
        if (_round?.Level.TimeLimit is { } limit)
        {
            var remaining = limit - elapsed;
            TimeText = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleTimeLeftFormat, FormatClock(remaining));
            IsTimeLow = remaining <= LowTimeWarning;
        }
        else
        {
            TimeText = string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleTimeElapsedFormat, FormatClock(elapsed));
            IsTimeLow = false;
        }
    }

    private void StopReading()
    {
        _reading?.Cancel();
    }
}
