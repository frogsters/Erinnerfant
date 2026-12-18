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
/// "Finde Hugo" (issue #28): "Wer spielt?", the level briefing with read-aloud, the face-up cards to memorize (turned by
/// hand in levels 1–5, by themselves after a calm preview from level 6), the search for the named person and the
/// friendly result with "Nächste Stufe", "Nochmal" and "Zurück".
/// </summary>
/// <remarks>
/// The game is kept after every turned card, so leaving it for the start page loses nothing. A game left while
/// memorizing starts its preview again. It only counts as an abort when the player actively ends it or another player
/// takes over (issue #26).
/// </remarks>
public sealed partial class FindHugoViewModel : ViewModelBase, IDisposable
{
    /// <summary>The query parameter with the level chosen by hand; without it a kept game is continued.</summary>
    internal const string LevelParameter = ImagePuzzleViewModel.LevelParameter;

    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly IFindHugoEngine _engine;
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
    private FindHugoRound? _round;
    private ActivePlayer? _roundPlayer;
    private Guid _sessionId;
    private DateTime _startedAtUtc;
    private TimeSpan _searchBefore;
    private TimeSpan _previewBefore;
    private DateTimeOffset? _runningSince;
    private ITimer? _clock;
    private CancellationTokenSource? _reading;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsMemorizing), nameof(IsSearching), nameof(IsPlaying), nameof(IsFinished), nameof(ShowsBoard), nameof(CanFlipByHand))]
    private FindHugoStage stage = FindHugoStage.Loading;

    [ObservableProperty]
    private IReadOnlyList<FindHugoCardViewModel> cards = [];

    [ObservableProperty]
    private string? backgroundFile;

    [ObservableProperty]
    private int columns = 2;

    [ObservableProperty]
    private int rows = 2;

    [ObservableProperty]
    private bool isScattered;

    [ObservableProperty]
    private int layoutSeed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanFlipByHand))]
    private bool isManualFlip;

    [ObservableProperty]
    private string targetName = string.Empty;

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
    /// Initializes a new instance of the <see cref="FindHugoViewModel"/> class.
    /// </summary>
    public FindHugoViewModel(
        IFindHugoEngine engine,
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
        ILogger<FindHugoViewModel> logger,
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
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.FindHugo, ct), logger);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the persistent player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets a value indicating whether the level briefing is shown.</summary>
    public bool IsBriefing => Stage == FindHugoStage.Briefing;

    /// <summary>Gets a value indicating whether the face-up cards are memorized.</summary>
    public bool IsMemorizing => Stage == FindHugoStage.Memorizing;

    /// <summary>Gets a value indicating whether the person is searched.</summary>
    public bool IsSearching => Stage == FindHugoStage.Searching;

    /// <summary>Gets a value indicating whether a round is running, i.e. memorized or searched.</summary>
    public bool IsPlaying => IsMemorizing || IsSearching;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == FindHugoStage.Finished;

    /// <summary>Gets a value indicating whether the cards are on the table.</summary>
    public bool ShowsBoard => IsPlaying || IsFinished;

    /// <summary>Gets a value indicating whether "Karten umdrehen" is offered: while memorizing a level turned by hand.</summary>
    public bool CanFlipByHand => IsMemorizing && IsManualFlip;

    /// <summary>Gets a value indicating whether a notice is shown.</summary>
    public bool HasNotice => !string.IsNullOrEmpty(NoticeText);

    /// <summary>Gets the level of the shown round, or 0 before the first round.</summary>
    public int Level => _round?.Level.Level ?? 0;

    /// <summary>Gets the search time of the round without breaks.</summary>
    public TimeSpan SearchTime => _searchBefore + (IsSearching ? Running() : TimeSpan.Zero);

    /// <summary>Gets the time the face-up cards were looked at in this visit, without breaks.</summary>
    public TimeSpan PreviewTime => _previewBefore + (IsMemorizing ? Running() : TimeSpan.Zero);

    /// <summary>Takes the level of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, FindHugoLevelCatalog.MaxLevel) : null;
        }
    }

    /// <summary>Pauses the clock and keeps the game, e.g. when the page is left or the app goes to the background.</summary>
    public async Task PauseAsync()
    {
        StopReading();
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
            Logger.LogError(ex, "Keeping the Finde Hugo game failed");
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
            if (IsPlaying && !PlayerPicker.IsVisible)
            {
                ResumeClock();
            }

            return;
        }

        _isLoaded = true;
        BackgroundFile = await _images.GetArtFileAsync(GameArt.WoodTableBackground);
        Stage = FindHugoStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null && await _sessions.GetAsync(QuizType.FindHugo) is null);
    });

    /// <summary>Lays the cards on the table after the briefing: face up to memorize, or face down to continue a search.</summary>
    [RelayCommand]
    private void Start()
    {
        if (Stage != FindHugoStage.Briefing || _round is null)
        {
            return;
        }

        StopReading();
        _previewBefore = TimeSpan.Zero;
        Stage = _round.Board.Phase == FindHugoPhase.Memorizing ? FindHugoStage.Memorizing : FindHugoStage.Searching;
        RefreshCards();
        ResumeClock();
    }

    /// <summary>Turns the cards face down by hand; on timed levels the preview does it by itself.</summary>
    [RelayCommand]
    private Task FlipCardsAsync() => RunSafeAsync(async () =>
    {
        if (!IsMemorizing || _round is null || !_round.Board.FlipFaceDown())
        {
            return;
        }

        PauseClock();
        Stage = FindHugoStage.Searching;
        RefreshCards();
        ResumeClock();
        await SaveSessionAsync();
    });

    /// <summary>Turns a face-down card while searching.</summary>
    [RelayCommand]
    private Task RevealCardAsync(FindHugoCardViewModel? card) => RunSafeAsync(async () =>
    {
        if (card is null || !IsSearching || _round is null)
        {
            return;
        }

        if (_round.Board.Reveal(card.Index) == FindHugoReveal.Ignored)
        {
            return;
        }

        RefreshCards();
        if (_round.Board.IsComplete)
        {
            await FinishRoundAsync();
        }
        else
        {
            await SaveSessionAsync();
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

    /// <summary>Plays the next level after a round.</summary>
    [RelayCommand]
    private Task NextLevelAsync() => RunSafeAsync(async () =>
    {
        if (_roundPlayer is not null && _round is not null)
        {
            await StartNewRoundAsync(_roundPlayer, Math.Min(_round.Level.Level + 1, FindHugoLevelCatalog.MaxLevel));
        }
    });

    /// <summary>Plays the same level again with newly shuffled cards.</summary>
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

        // Another player takes over: the running game counts as aborted and is dealt anew for the new player.
        if (IsBriefing || IsPlaying)
        {
            await AbortAsync(GameAbortTrigger.ProfileSwitched, reason: null);
        }

        await StartNewRoundAsync(player, level: null);
    });

    private async Task PrepareFirstRoundAsync(ActivePlayer player)
    {
        var kept = await _sessions.GetAsync(QuizType.FindHugo);
        if (kept is not null && _requestedLevel is null)
        {
            if (kept.Player == player.Kind)
            {
                try
                {
                    var restored = _engine.Restore(kept);
                    await ShowRoundAsync(restored, player, kept.Id, kept.StartedAtUtc, TimeSpan.FromSeconds(kept.ElapsedSeconds));
                    Stage = FindHugoStage.Briefing;
                    ReadBriefingAutomatically();
                    return;
                }
                catch (FormatException ex)
                {
                    Logger.LogError(ex, "A kept Finde Hugo game was damaged and is replaced");
                    NoticeText = AppResources.FindHugoRestoreFailed;
                }
            }
            else
            {
                // The kept game belonged to the other player, so it ends with the profile switch.
                await _scoring.RecordAbortAsync(new QuizAbort(QuizType.FindHugo, kept.Player, kept.DifficultyLevel, GameAbortTrigger.ProfileSwitched, null));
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
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.FindHugo)).Level : 1);
        var round = await _engine.CreateRoundAsync(chosenLevel);
        await ShowRoundAsync(round, player, Guid.NewGuid(), _timeProvider.GetUtcNow().UtcDateTime, TimeSpan.Zero);
        await SaveSessionAsync();
        Stage = FindHugoStage.Briefing;
        ReadBriefingAutomatically();
    }

    private async Task ShowRoundAsync(FindHugoRound round, ActivePlayer player, Guid sessionId, DateTime startedAtUtc, TimeSpan searchTime)
    {
        PauseClock();
        _round = round;
        _roundPlayer = player;
        _sessionId = sessionId;
        _startedAtUtc = startedAtUtc;
        _searchBefore = searchTime;
        _previewBefore = TimeSpan.Zero;
        _isFinishing = false;
        PlayerBar.Player = player;

        var files = new Dictionary<int, string?>();
        for (var person = 0; person < round.People.Count; person++)
        {
            files[person] = await _images.GetPoolPhotoFileAsync(round.People[person]);
        }

        var level = round.Level;
        var culture = CultureInfo.CurrentCulture;
        Columns = level.Columns;
        Rows = level.Rows;
        IsScattered = level.IsScattered;
        LayoutSeed = round.Seed;
        IsManualFlip = level.IsManualFlip;
        TargetName = round.TargetName;
        LevelText = string.Format(culture, AppResources.PuzzleLevelFormat, level.Level);
        BriefingHeadline = string.Format(culture, AppResources.FindHugoBriefingHeadlineFormat, level.Level, round.TargetName);
        BriefingText = FindHugoBriefing.For(level, round.TargetName);
        HasNextLevel = level.Level < FindHugoLevelCatalog.MaxLevel;
        Cards = new ReadOnlyCollection<FindHugoCardViewModel>(Enumerable.Range(0, level.CardCount)
            .Select(card =>
            {
                var person = round.Board.GetPersonAt(card);
                return new FindHugoCardViewModel(card, round.People[person].DisplayName ?? string.Empty, files[person]);
            })
            .ToList());
        OnPropertyChanged(nameof(Level));
        RefreshCards();
        UpdateClock();
    }

    private void RefreshCards()
    {
        if (_round is null)
        {
            return;
        }

        var board = _round.Board;
        var faceUp = Stage is FindHugoStage.Memorizing or FindHugoStage.Finished or FindHugoStage.Briefing;
        foreach (var card in Cards)
        {
            card.State = board.GetStateAt(card.Index);
            card.IsFaceUp = faceUp || card.State != FindHugoCardState.Hidden;
        }

        PromptText = Stage == FindHugoStage.Memorizing
            ? (IsManualFlip ? AppResources.FindHugoMemorizeManual : PromptText)
            : board.TargetCopies == 1
                ? string.Format(CultureInfo.CurrentCulture, AppResources.FindHugoSearchFormat, _round.TargetName)
                : string.Format(CultureInfo.CurrentCulture, AppResources.FindHugoSearchCopiesFormat, _round.TargetName, board.Hits, board.TargetCopies);
        UpdateClock();
    }

    private async Task FinishRoundAsync()
    {
        if (_round is null || _roundPlayer is null || _isFinishing)
        {
            return;
        }

        PauseClock();
        _isFinishing = true;
        var level = _round.Level;
        var board = _round.Board;
        var searchTime = _searchBefore;
        var score = FindHugoScoring.Calculate(level, board.Hits, board.Misses, searchTime);
        var outcome = await _scoring.RecordRoundAsync(
            new QuizRoundResult(QuizType.FindHugo, _roundPlayer.Kind, level.Level, score, searchTime, board.Moves, IsCompleted: true));
        await _sessions.DeleteAsync(_sessionId);

        var culture = CultureInfo.CurrentCulture;
        var points = Math.Round(outcome.ScoreValue).ToString("0", culture);
        ResultTitle = outcome.ScoreValue >= 90 ? AppResources.FindHugoPraiseGreat
            : outcome.ScoreValue >= 70 ? AppResources.FindHugoPraiseGood
            : AppResources.FindHugoPraiseDone;
        ResultText = string.Format(culture, AppResources.FindHugoResultFormat, points, board.Hits, board.Moves, ImagePuzzleViewModel.FormatClock(searchTime));
        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        Stage = FindHugoStage.Finished;
        RefreshCards();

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
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.FindHugo, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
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
        : _sessions.SaveAsync(_round.ToSession(_sessionId, _roundPlayer.Kind, SearchTime, _startedAtUtc, _timeProvider.GetUtcNow().UtcDateTime));

    private TimeSpan Running() => _runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero;

    private void ResumeClock()
    {
        if (_runningSince is not null || !IsPlaying)
        {
            return;
        }

        _runningSince = _timeProvider.GetUtcNow();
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

        if (IsSearching)
        {
            _searchBefore += Running();
        }
        else if (IsMemorizing)
        {
            _previewBefore += Running();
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
            if (IsMemorizing && _round?.Level.PreviewTime is { } preview && PreviewTime >= preview)
            {
                await FlipCardsAsync();
                return;
            }

            _clock?.Change(TickInterval, Timeout.InfiniteTimeSpan);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Turning the Finde Hugo cards failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private void UpdateClock()
    {
        if (IsMemorizing && _round?.Level.PreviewTime is { } preview)
        {
            var seconds = Math.Max(0, (int)Math.Ceiling((preview - PreviewTime).TotalSeconds));
            PromptText = string.Format(CultureInfo.CurrentCulture, AppResources.FindHugoMemorizeTimedFormat, seconds);
            TimeText = string.Empty;
            return;
        }

        TimeText = IsSearching || IsFinished
            ? string.Format(CultureInfo.CurrentCulture, AppResources.PuzzleTimeElapsedFormat, ImagePuzzleViewModel.FormatClock(SearchTime))
            : string.Empty;
    }

    private void StopReading()
    {
        _reading?.Cancel();
    }
}
