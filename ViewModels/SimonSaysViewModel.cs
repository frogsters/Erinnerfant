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
/// "Klangfolge" (Simon-Says, issue #46): "Wer spielt?", the level briefing read aloud at every level start, then per
/// sequence the four pads lighting up one after another with their own tones, the player tapping the sequence back in
/// the same order and the friendly result with "Nächste Stufe", "Nochmal" and "Zurück".
/// </summary>
/// <remarks>
/// After a slip the sequence is calmly played once more; a second slip moves on to the next sequence, without any error
/// sound. Only one tone plays at a time: every new tone stops and awaits the one before. A round is short and not kept:
/// leaving the page pauses it and the interrupted sequence is played again when the page is shown again. Only actively
/// ending the round or another player taking over counts as an abort (issue #26).
/// </remarks>
public sealed partial class SimonSaysViewModel : ViewModelBase, IDisposable
{
    /// <summary>The query parameter with the level chosen by hand; without it the adaptive engine picks the level.</summary>
    internal const string LevelParameter = ImagePuzzleViewModel.LevelParameter;

    private readonly ISimonSaysEngine _engine;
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
    private readonly List<SimonSaysSequenceResult> _results = [];
    private SimonSaysRound? _round;
    private ActivePlayer? _roundPlayer;
    private int _sequenceIndex;
    private int _attempt;
    private int _playIndex;
    private int _inputIndex;
    private int _correctTaps;
    private int _taps;
    private bool _continuesWithReplay;
    private DateTimeOffset _turnStartedAt;
    private ITimer? _step;
    private ITimer? _flash;
    private SimonSaysPadViewModel? _flashing;
    private CancellationTokenSource? _reading;
    private CancellationTokenSource? _tone;
    private Task _tonePlayback = Task.CompletedTask;
    private int _toneTicket;
    private DateTimeOffset? _runningSince;
    private TimeSpan _playedBefore;
    private int? _requestedLevel;
    private bool _isLoaded;
    private bool _isPaused;
    private bool _isFinishing;
    private bool _isConfirmingLeave;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsListening), nameof(IsRepeating), nameof(IsShowingFeedback), nameof(IsPlaying), nameof(IsFinished))]
    private SimonSaysStage stage = SimonSaysStage.Loading;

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
    /// Initializes a new instance of the <see cref="SimonSaysViewModel"/> class.
    /// </summary>
    public SimonSaysViewModel(
        ISimonSaysEngine engine,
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
        ILogger<SimonSaysViewModel> logger,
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
        Pads = new ReadOnlyCollection<SimonSaysPadViewModel>(SimonSaysRound.Pads.Select(p => new SimonSaysPadViewModel(p)).ToList());
        PlayerBar = new PlayerBarViewModel(SwitchPlayerAsync);
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, OnSwitchCancelledAsync, ct => adaptive.RecommendAsync(QuizType.SimonSays, ct), logger);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the persistent player bar.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets the four pads in their fixed order: top left, top right, bottom left, bottom right.</summary>
    public IReadOnlyList<SimonSaysPadViewModel> Pads { get; }

    /// <summary>Gets a value indicating whether the level briefing is shown.</summary>
    public bool IsBriefing => Stage == SimonSaysStage.Briefing;

    /// <summary>Gets a value indicating whether the app plays the sequence.</summary>
    public bool IsListening => Stage == SimonSaysStage.Listening;

    /// <summary>Gets a value indicating whether the player taps the sequence back.</summary>
    public bool IsRepeating => Stage == SimonSaysStage.Repeating;

    /// <summary>Gets a value indicating whether the feedback between two sequences is shown.</summary>
    public bool IsShowingFeedback => Stage == SimonSaysStage.Feedback;

    /// <summary>Gets a value indicating whether a round is running.</summary>
    public bool IsPlaying => IsListening || IsRepeating || IsShowingFeedback;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == SimonSaysStage.Finished;

    /// <summary>Gets a value indicating whether the feedback on the last sequence is shown.</summary>
    public bool HasFeedback => !string.IsNullOrEmpty(FeedbackText);

    /// <summary>Gets the level of the shown round, or 0 before the first round.</summary>
    public int Level => _round?.Level.Level ?? 0;

    /// <summary>Gets the index of the current sequence, starting at 0.</summary>
    public int SequenceIndex => _sequenceIndex;

    /// <summary>Gets the try of the current sequence, 1 or 2.</summary>
    public int Attempt => _attempt;

    /// <summary>Gets the sequence currently played or repeated, or <c>null</c> outside a round.</summary>
    public IReadOnlyList<SimonPad>? CurrentSequence =>
        _round is { } round && _sequenceIndex < round.Sequences.Count ? round.Sequences[_sequenceIndex] : null;

    /// <summary>Gets the results of the finished sequences of the running round.</summary>
    public IReadOnlyList<SimonSaysSequenceResult> Results => _results;

    /// <summary>Gets the playing time of the round without breaks.</summary>
    public TimeSpan PlayTime => _playedBefore + Running();

    /// <summary>Takes the level of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(int? level)
    {
        if (!_isLoaded)
        {
            _requestedLevel = level is { } value ? Math.Clamp(value, 1, SimonSaysLevelCatalog.MaxLevel) : null;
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
        CancelStep();
        CancelFlash();
        StopTone();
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
        BackgroundFile = await _images.GetArtFileAsync(GameArt.MusicGardenBackground);
        Stage = SimonSaysStage.ChoosingPlayer;
        await PlayerPicker.ShowAsync(canCancel: false, offerLevel: _requestedLevel is null);
    });

    /// <summary>Starts the round after the briefing with the first sequence.</summary>
    [RelayCommand]
    private void Start()
    {
        if (Stage != SimonSaysStage.Briefing || _round is null)
        {
            return;
        }

        StopReading();
        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        BeginSequence();
    }

    /// <summary>Takes a tapped pad as the next tone of the player's sequence; taps outside the player's turn are ignored.</summary>
    [RelayCommand]
    private Task TapPadAsync(SimonSaysPadViewModel? pad) => RunSafeAsync(async () =>
    {
        if (pad is null || !IsRepeating || _isPaused || CurrentSequence is not { } sequence)
        {
            return;
        }

        CancelStep();
        _taps++;
        Flash(pad);
        PlayTone(pad.Pad);
        if (pad.Pad != sequence[_inputIndex])
        {
            await SlipAsync();
            return;
        }

        _inputIndex++;
        _correctTaps = Math.Max(_correctTaps, _inputIndex);
        if (_inputIndex < sequence.Count)
        {
            Schedule(SimonSaysLevel.ResponseWindow);
            return;
        }

        var perTap = (_timeProvider.GetUtcNow() - _turnStartedAt) / sequence.Count;
        _results.Add(new SimonSaysSequenceResult(_sequenceIndex, sequence.Count, _attempt, IsSolved: true, _correctTaps, perTap));
        await CompleteSequenceAsync(AppResources.SimonSaysFeedbackCorrect);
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
                    AppResources.SimonSaysLeaveTitle,
                    AppResources.SimonSaysLeaveMessage,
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
            await StartNewRoundAsync(_roundPlayer, Math.Min(_round.Level.Level + 1, SimonSaysLevelCatalog.MaxLevel));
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
        StopTone();
        var chosenLevel = level ?? (player.IsMainUser ? (await _adaptive.RecommendAsync(QuizType.SimonSays)).Level : 1);
        var round = _engine.CreateRound(chosenLevel);
        _round = round;
        _roundPlayer = player;
        _sequenceIndex = 0;
        _attempt = 1;
        _taps = 0;
        _results.Clear();
        _playedBefore = TimeSpan.Zero;
        _runningSince = null;
        _isPaused = false;
        _isFinishing = false;
        PlayerBar.Player = player;

        var culture = CultureInfo.CurrentCulture;
        var parameters = round.Level;
        LevelText = string.Format(culture, AppResources.PuzzleLevelFormat, parameters.Level);
        BriefingHeadline = string.Format(culture, AppResources.SimonSaysBriefingHeadlineFormat, parameters.Level);
        BriefingText = SimonSaysBriefing.For(parameters);
        HasNextLevel = parameters.Level < SimonSaysLevelCatalog.MaxLevel;
        FeedbackText = null;
        UnlightAll();
        UpdateProgress();
        OnPropertyChanged(nameof(Level));
        Stage = SimonSaysStage.Briefing;

        ReadBriefingAutomatically();
    }

    private void BeginSequence()
    {
        _attempt = 1;
        _correctTaps = 0;
        BeginAttempt();
    }

    private void BeginAttempt()
    {
        CancelStep();
        CancelFlash();
        UnlightAll();
        _playIndex = -1;
        _inputIndex = 0;
        PromptText = AppResources.SimonSaysPromptListen;
        Stage = SimonSaysStage.Listening;
        UpdateProgress();
        OnPropertyChanged(nameof(CurrentSequence));
        OnPropertyChanged(nameof(SequenceIndex));
        OnPropertyChanged(nameof(Attempt));
        Schedule(SimonSaysLevel.LeadIn);
    }

    private async Task StepAsync()
    {
        if (_round is null || _isPaused || CurrentSequence is not { } sequence)
        {
            return;
        }

        switch (Stage)
        {
            case SimonSaysStage.Listening:
                PlayNextStep(sequence);
                break;
            case SimonSaysStage.Repeating:
                // No tap within the answer time counts like a slip, calmly and without an error sound.
                await SlipAsync();
                break;
            case SimonSaysStage.Feedback:
                ContinueAfterFeedback();
                break;
        }
    }

    private void PlayNextStep(IReadOnlyList<SimonPad> sequence)
    {
        if (_playIndex >= 0 && PadOf(sequence[_playIndex]) is { IsLit: true } lit)
        {
            lit.IsLit = false;
            if (_playIndex < sequence.Count - 1)
            {
                Schedule(SimonSaysLevel.ToneGap);
                return;
            }

            // The whole sequence was played: the player's turn starts.
            FeedbackText = null;
            PromptText = AppResources.SimonSaysPromptRepeat;
            _turnStartedAt = _timeProvider.GetUtcNow();
            Stage = SimonSaysStage.Repeating;
            Schedule(SimonSaysLevel.ResponseWindow);
            return;
        }

        _playIndex++;
        PadOf(sequence[_playIndex]).IsLit = true;
        PlayTone(sequence[_playIndex]);
        Schedule(SimonSaysLevel.ToneDuration);
    }

    private async Task SlipAsync()
    {
        CancelStep();
        if (_attempt < SimonSaysLevel.AttemptsPerSequence)
        {
            _attempt++;
            ShowFeedback(AppResources.SimonSaysFeedbackRetry, replay: true);
            return;
        }

        var sequence = CurrentSequence!;
        _results.Add(new SimonSaysSequenceResult(_sequenceIndex, sequence.Count, _attempt, IsSolved: false, _correctTaps, AverageTapTime: null));
        await CompleteSequenceAsync(AppResources.SimonSaysFeedbackNext);
    }

    private async Task CompleteSequenceAsync(string feedback)
    {
        if (_sequenceIndex + 1 >= _round!.Sequences.Count)
        {
            FeedbackText = feedback;
            await FinishRoundAsync();
            return;
        }

        ShowFeedback(feedback, replay: false);
    }

    private void ShowFeedback(string feedback, bool replay)
    {
        _continuesWithReplay = replay;
        FeedbackText = feedback;
        PromptText = feedback;
        Stage = SimonSaysStage.Feedback;
        Schedule(SimonSaysLevel.FeedbackPause);
    }

    private void ContinueAfterFeedback()
    {
        if (_continuesWithReplay)
        {
            BeginAttempt();
            return;
        }

        _sequenceIndex++;
        BeginSequence();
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
        var score = SimonSaysScoring.Calculate(level, _results);
        var summary = SimonSaysScoring.Summarize(_results);
        var outcome = await _scoring.RecordRoundAsync(
            new QuizRoundResult(QuizType.SimonSays, _roundPlayer.Kind, level.Level, score, playTime, _taps, IsCompleted: true));

        var culture = CultureInfo.CurrentCulture;
        var points = Math.Round(outcome.ScoreValue).ToString("0", culture);
        var perTap = (summary.AverageTapTime ?? TimeSpan.Zero).TotalSeconds.ToString("0.0", culture);
        ResultTitle = outcome.ScoreValue >= 90 ? AppResources.SimonSaysPraiseGreat
            : outcome.ScoreValue >= 70 ? AppResources.SimonSaysPraiseGood
            : AppResources.SimonSaysPraiseDone;
        ResultText = string.Format(culture, AppResources.SimonSaysResultFormat, points, summary.Solved, summary.Total, perTap);
        IsNewPersonalBest = outcome.IsNewPersonalBest;
        IsGuestResult = !_roundPlayer.IsMainUser;
        Stage = SimonSaysStage.Finished;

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
        await _scoring.RecordAbortAsync(new QuizAbort(QuizType.SimonSays, _roundPlayer.Kind, _round.Level.Level, trigger, reason));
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

    /// <summary>Plays the tone of a pad. A tone that still plays is stopped and awaited first, so tones never overlap.</summary>
    private void PlayTone(SimonPad pad) => _ = PlayToneAsync(pad);

    private async Task PlayToneAsync(SimonPad pad)
    {
        var ticket = ++_toneTicket;
        StopTone();
        await _tonePlayback;
        if (ticket != _toneTicket)
        {
            return;
        }

        var tone = new CancellationTokenSource();
        _tone = tone;
        _tonePlayback = RunToneAsync(pad, tone);
        await _tonePlayback;
    }

    private async Task RunToneAsync(SimonPad pad, CancellationTokenSource tone)
    {
        try
        {
            var file = await _images.GetArtFileAsync(GameArt.SimonSaysTone(pad), tone.Token);
            var played = file is not null && await _audio.PlayAsync(file, tone.Token);
            if (!played && !tone.IsCancellationRequested)
            {
                // The lit pads keep the game playable without sound.
                Logger.LogInformation("The Klangfolge tone of {Pad} could not be played", pad);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped by the next tone, a pause or leaving the page.
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Playing a Klangfolge tone failed");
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

    private void StopTone() => _tone?.Cancel();

    private void Flash(SimonSaysPadViewModel pad)
    {
        CancelFlash();
        pad.IsLit = true;
        _flashing = pad;
        _flash = _timeProvider.CreateTimer(_ => _dispatcher.Post(EndFlash), null, SimonSaysLevel.TapFlash, Timeout.InfiniteTimeSpan);
    }

    private void EndFlash()
    {
        if (_flashing is { } pad)
        {
            pad.IsLit = false;
        }

        _flashing = null;
    }

    private void CancelFlash()
    {
        _flash?.Dispose();
        _flash = null;
        EndFlash();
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
                Logger.LogInformation("The device cannot read the Klangfolge briefing aloud");
            }
        }
        catch (OperationCanceledException)
        {
            // Reading was stopped by the player or by the start of the round.
        }
        catch (Exception ex)
        {
            // Reading aloud is a help; the briefing stays readable on screen.
            Logger.LogWarning(ex, "Reading the Klangfolge briefing aloud failed");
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
        CancelFlash();
        StopTone();
        UnlightAll();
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

        _isPaused = false;
        _runningSince = _timeProvider.GetUtcNow();
        if (IsShowingFeedback)
        {
            Schedule(SimonSaysLevel.FeedbackPause);
            return;
        }

        // The interrupted sequence is played again, so no tap time contains the break.
        BeginAttempt();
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
            Logger.LogError(ex, "Advancing the Klangfolge round failed");
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private void UnlightAll()
    {
        foreach (var pad in Pads)
        {
            pad.IsLit = false;
        }
    }

    private void UpdateProgress()
    {
        var count = _round?.Sequences.Count ?? 0;
        ProgressText = string.Format(CultureInfo.CurrentCulture, AppResources.SimonSaysProgressFormat, Math.Min(_sequenceIndex + 1, count), count);
    }

    private TimeSpan Running() => _runningSince is { } since ? _timeProvider.GetUtcNow() - since : TimeSpan.Zero;

    private SimonSaysPadViewModel PadOf(SimonPad pad) => Pads.First(p => p.Pad == pad);
}
