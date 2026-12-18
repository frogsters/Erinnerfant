using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Speech;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The "Erinnerungs-Quiz" (issue #49) in the unified game frame: five calm prompts from the question source chosen at
/// launch, e.g. the diary of yesterday and the last week in the morning routine, each answered by tapping a large chip,
/// with friendly feedback, read-aloud and no time pressure. The round is scored for the main user, and a morning
/// routine round marks the day's routine completed; it can be played again at any time.
/// </summary>
public sealed partial class RecallQuizViewModel : ViewModelBase, IDisposable
{
    /// <summary>The prompts of one round.</summary>
    public const int PromptCount = 5;

    private readonly IQuizQuestionSourceResolver _sources;
    private readonly IScoringEngine _scoring;
    private readonly IPlayerService _players;
    private readonly IMorningRoutineService _morningRoutine;
    private readonly ITextToSpeechService _speech;
    private readonly ISettingsService _settings;
    private readonly IQuizInvitationService _invitations;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly TimeProvider _timeProvider;
    private readonly IPhotoViewTracker? _photoViewTracker;
    private readonly List<bool> _results = [];
    private IReadOnlyList<QuizPrompt> _prompts = [];
    private QuizLaunchRequest? _launch;
    private ActivePlayer? _player;
    private CancellationTokenSource? _reading;
    private DateTimeOffset _startedAt;
    private int _index;
    private int _variant;
    private bool _isLoaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBriefing), nameof(IsAsking), nameof(IsAnswered), nameof(IsPlaying), nameof(IsFinished), nameof(ShowTextOptions), nameof(ShowImageOptions), nameof(CanTapDontKnow))]
    private RecallQuizStage stage = RecallQuizStage.Loading;

    [ObservableProperty]
    private string briefingText = string.Empty;

    [ObservableProperty]
    private string instructionText = string.Empty;

    [ObservableProperty]
    private string promptText = string.Empty;

    [ObservableProperty]
    private string progressText = string.Empty;

    [ObservableProperty]
    private string feedbackText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<RecallQuizOptionViewModel> options = [];

    [ObservableProperty]
    private string resultTitle = string.Empty;

    [ObservableProperty]
    private string resultText = string.Empty;

    [ObservableProperty]
    private bool isGuestResult;

    [ObservableProperty]
    private bool isReading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPromptImage))]
    private string? promptImagePath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTextOptions), nameof(ShowTextOptions), nameof(ShowImageOptions))]
    private bool hasOptionImages;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTapDontKnow))]
    private bool supportsDontKnow;

    [ObservableProperty]
    private string gameTitle = AppResources.RecallQuizTitle;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecallQuizViewModel"/> class.
    /// </summary>
    public RecallQuizViewModel(
        IQuizQuestionSourceResolver sources,
        IScoringEngine scoring,
        IPlayerService players,
        IMorningRoutineService morningRoutine,
        ITextToSpeechService speech,
        ISettingsService settings,
        IQuizInvitationService invitations,
        INavigationService navigation,
        IDialogService dialogs,
        TimeProvider timeProvider,
        ILogger<RecallQuizViewModel> logger,
        IGameExitPlacementPolicy? exitPlacement = null,
        IPhotoViewTracker? photoViewTracker = null)
        : base(logger)
    {
        _sources = sources;
        _scoring = scoring;
        _players = players;
        _morningRoutine = morningRoutine;
        _speech = speech;
        _settings = settings;
        _invitations = invitations;
        _navigation = navigation;
        _dialogs = dialogs;
        _timeProvider = timeProvider;
        _photoViewTracker = photoViewTracker;
        PlayerBar = new PlayerBarViewModel(SwitchPlayerAsync);
        PlayerPicker = new PlayerPickerViewModel(players, OnPlayerChosenAsync, () => Task.CompletedTask);
        AttachScaffold(exitPlacement);
    }

    /// <summary>Gets the persistent player chip of the game header.</summary>
    public PlayerBarViewModel PlayerBar { get; }

    /// <summary>Gets the "Wer spielt?" screen, shown only when the player is switched.</summary>
    public PlayerPickerViewModel PlayerPicker { get; }

    /// <summary>Gets the launch of the round.</summary>
    public QuizLaunchRequest Launch => _launch ?? new QuizLaunchRequest(QuizQuestionSourceKind.Catalog, Today);

    /// <summary>Gets the prompts of the round.</summary>
    public IReadOnlyList<QuizPrompt> Prompts => _prompts;

    /// <summary>Gets the prompt currently shown, or <c>null</c>.</summary>
    public QuizPrompt? CurrentPrompt => _index < _prompts.Count && (IsAsking || IsAnswered) ? _prompts[_index] : null;

    /// <summary>Gets whether each answer of the round was right.</summary>
    public IReadOnlyList<bool> Results => _results;

    /// <summary>Gets a value indicating whether the briefing is shown.</summary>
    public bool IsBriefing => Stage == RecallQuizStage.Briefing;

    /// <summary>Gets a value indicating whether a prompt waits for an answer.</summary>
    public bool IsAsking => Stage == RecallQuizStage.Asking;

    /// <summary>Gets a value indicating whether the feedback on an answer is shown.</summary>
    public bool IsAnswered => Stage == RecallQuizStage.Answered;

    /// <summary>Gets a value indicating whether the round is running.</summary>
    public bool IsPlaying => IsAsking || IsAnswered;

    /// <summary>Gets a value indicating whether the result is shown.</summary>
    public bool IsFinished => Stage == RecallQuizStage.Finished;

    /// <summary>Gets a value indicating whether the current prompt shows a photo above the answer options.</summary>
    public bool HasPromptImage => IsPlaying && !string.IsNullOrEmpty(PromptImagePath);

    /// <summary>Gets a value indicating whether the text answer chips are visible.</summary>
    public bool HasTextOptions => !HasOptionImages;

    /// <summary>Gets a value indicating whether the text answer chips are visible.</summary>
    public bool ShowTextOptions => IsPlaying && !HasOptionImages;

    /// <summary>Gets a value indicating whether the photo option grid is visible.</summary>
    public bool ShowImageOptions => IsPlaying && HasOptionImages;

    /// <summary>Gets a value indicating whether the neutral "Kenne ich nicht" button can be tapped.</summary>
    public bool CanTapDontKnow => IsAsking && SupportsDontKnow;

    /// <summary>Gets the current local day.</summary>
    public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Takes the launch of the navigation parameters; applies only before the page is loaded.</summary>
    public void Initialize(QuizLaunchRequest launch)
    {
        ArgumentNullException.ThrowIfNull(launch);
        if (!_isLoaded)
        {
            _launch = launch;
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

    /// <summary>Takes the main user as player and prepares the round on the first visit.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (_isLoaded)
        {
            return;
        }

        _isLoaded = true;

        // The diary belongs to the main user, so the round starts without "Wer spielt?"; the chip can switch.
        var player = (await _players.GetChoicesAsync()).MainUser;
        _players.Select(player);
        _player = player;
        PlayerBar.Player = player;
        await StartRoundAsync();
    });

    /// <summary>Shows the first prompt after the briefing.</summary>
    [RelayCommand]
    private void Start()
    {
        if (!IsBriefing || _prompts.Count == 0)
        {
            return;
        }

        StopReading();
        _startedAt = _timeProvider.GetUtcNow();
        ShowPrompt();
    }

    /// <summary>Takes the tapped option as the answer.</summary>
    [RelayCommand]
    private void Choose(RecallQuizOptionViewModel? option)
    {
        if (option is null || !IsAsking || CurrentPrompt is not { } prompt)
        {
            return;
        }

        StopReading();
        var isCorrect = option.Index == prompt.CorrectIndex;
        _results.Add(isCorrect);
        foreach (var item in Options)
        {
            item.State = item.Index == prompt.CorrectIndex ? RecallQuizOptionState.Correct
                : item == option ? RecallQuizOptionState.Wrong
                : RecallQuizOptionState.Neutral;
        }

        FeedbackText = isCorrect
            ? AppResources.RecallQuizFeedbackCorrect
            : string.Format(CultureInfo.CurrentCulture, AppResources.RecallQuizFeedbackWrongFormat, prompt.CorrectOption);
        Stage = RecallQuizStage.Answered;
    }

    /// <summary>Excludes the current picture-riddle photo without counting an error ("Kenne ich nicht", issue #142).</summary>
    [RelayCommand]
    private Task DontKnowAsync() => RunSafeAsync(async () =>
    {
        if (!IsAsking || CurrentPrompt is not { SupportsDontKnow: true } prompt)
        {
            return;
        }

        StopReading();
        if (prompt.PhotoId is { } photoId && _photoViewTracker is not null)
        {
            await _photoViewTracker.ExcludeFromRiddleAsync(photoId);
        }

        FeedbackText = AppResources.PictureRiddleDontKnowFeedback;
        Stage = RecallQuizStage.Answered;
    });

    /// <summary>Shows the next prompt or the result.</summary>
    [RelayCommand]
    private Task NextAsync() => RunSafeAsync(async () =>
    {
        if (!IsAnswered)
        {
            return;
        }

        _index++;
        if (_index >= _prompts.Count)
        {
            await FinishAsync();
            return;
        }

        ShowPrompt();
    });

    /// <summary>Reads the briefing or the current prompt with its options aloud, or stops reading.</summary>
    [RelayCommand]
    private void ReadAloud()
    {
        if (IsReading)
        {
            StopReading();
            return;
        }

        var text = CurrentPrompt is { } prompt
            ? string.Join(" ", prompt.Instruction, prompt.Text, string.Join(", ", prompt.Options))
            : BriefingText;
        _ = SpeakAsync(text);
    }

    /// <summary>Plays a new round of the same source.</summary>
    [RelayCommand]
    private Task PlayAgainAsync() => RunSafeAsync(() =>
    {
        _variant++;
        return StartRoundAsync();
    });

    /// <summary>Leaves after the result: the morning routine returns to the start page, other launches go back.</summary>
    [RelayCommand]
    private Task DoneAsync() => RunSafeAsync(() =>
    {
        StopReading();
        return Launch.IsMorningRoutine ? _navigation.GoToAsync(Routes.Main) : _navigation.GoBackAsync();
    });

    /// <summary>Leaves the game by the back button; a running round asks first.</summary>
    [RelayCommand]
    private Task LeaveAsync() => RunSafeAsync(async () =>
    {
        if (IsPlaying && !await ConfirmLeaveAsync())
        {
            return;
        }

        StopReading();
        await _navigation.GoBackAsync();
    });

    /// <summary>Ends the running round early; counts as an abort of the main user.</summary>
    [RelayCommand]
    private Task EndGameAsync() => RunSafeAsync(async () =>
    {
        if (!(IsBriefing || IsPlaying) || !await ConfirmLeaveAsync())
        {
            return;
        }

        StopReading();
        await RecordAbortAsync(GameAbortTrigger.EndedByUser);
        await _navigation.GoBackAsync();
    });

    private Task<bool> ConfirmLeaveAsync() => _dialogs.ConfirmAsync(
        AppResources.RecallQuizLeaveTitle,
        AppResources.RecallQuizLeaveMessage,
        AppResources.GameLeaveConfirm,
        AppResources.GameLeaveStay);

    private async Task StartRoundAsync()
    {
        StopReading();
        Stage = RecallQuizStage.Loading;
        _index = 0;
        _results.Clear();
        var launch = Launch;
        GameTitle = launch.Source == QuizQuestionSourceKind.PictureRiddle
            ? AppResources.PictureRiddleTitle
            : AppResources.RecallQuizTitle;
        Scaffold.GameTitle = GameTitle;
        _prompts = await _sources.Resolve(launch.Source).GetPromptsAsync(new QuizQuestionRequest(launch.Day, PromptCount, _variant));
        OnPropertyChanged(nameof(Prompts));
        if (_prompts.Count == 0)
        {
            ResultTitle = launch.Source == QuizQuestionSourceKind.PictureRiddle
                ? AppResources.PictureRiddleTitle
                : AppResources.RecallQuizEmptyTitle;
            ResultText = launch.Source == QuizQuestionSourceKind.PictureRiddle
                ? AppResources.PictureRiddleEmptyMessage
                : AppResources.RecallQuizEmptyText;
            IsGuestResult = false;
            Stage = RecallQuizStage.Finished;
            return;
        }

        BriefingText = launch.Source switch
        {
            QuizQuestionSourceKind.Diary => AppResources.RecallQuizDiaryBriefing,
            QuizQuestionSourceKind.PictureRiddle => AppResources.PictureRiddleBriefing,
            _ => AppResources.RecallQuizCatalogBriefing
        };
        UpdateProgress();
        Stage = RecallQuizStage.Briefing;
        ReadBriefingAutomatically();
    }

    private void ShowPrompt()
    {
        var prompt = _prompts[_index];
        InstructionText = prompt.Instruction;
        PromptText = prompt.Text;
        PromptImagePath = prompt.ImagePath;
        HasOptionImages = prompt.HasOptionImages;
        SupportsDontKnow = prompt.SupportsDontKnow;
        FeedbackText = string.Empty;
        Options = prompt.Options
            .Select((text, index) => new RecallQuizOptionViewModel(
                index,
                text,
                Choose,
                prompt.OptionImagePaths is not null && index < prompt.OptionImagePaths.Count ? prompt.OptionImagePaths[index] : null))
            .ToList();
        Stage = RecallQuizStage.Asking;
        UpdateProgress();
        OnPropertyChanged(nameof(CurrentPrompt));
    }

    private async Task FinishAsync()
    {
        var player = _player!;
        var launch = Launch;
        var score = DiaryRecallScoring.Calculate(_results);
        var duration = _timeProvider.GetUtcNow() - _startedAt;
        await _scoring.RecordRoundAsync(new QuizRoundResult(QuizType.DiaryRecall, player.Kind, 1, score, duration, _results.Count, IsCompleted: true));
        if (launch.IsMorningRoutine && player.IsMainUser)
        {
            await _morningRoutine.MarkCompletedAsync(launch.Day);
        }

        var correct = _results.Count(r => r);
        if (_results.Count == 0)
        {
            ResultTitle = AppResources.RecallQuizPraiseDone;
            ResultText = AppResources.PictureRiddleDontKnowFeedback;
        }
        else
        {
            ResultTitle = correct == _results.Count ? AppResources.RecallQuizPraiseGreat
                : correct * 2 >= _results.Count ? AppResources.RecallQuizPraiseGood
                : AppResources.RecallQuizPraiseDone;
            ResultText = string.Format(CultureInfo.CurrentCulture, AppResources.RecallQuizResultFormat, correct, _results.Count);
        }
        IsGuestResult = !player.IsMainUser;
        Stage = RecallQuizStage.Finished;
        OnPropertyChanged(nameof(CurrentPrompt));
        await RefreshInvitationAsync();
    }

    private async Task RecordAbortAsync(GameAbortTrigger trigger)
    {
        if (_player is { } player)
        {
            await _scoring.RecordAbortAsync(new QuizAbort(QuizType.DiaryRecall, player.Kind, 1, trigger, Reason: null));
        }
    }

    private async Task SwitchPlayerAsync() => await RunSafeAsync(() => PlayerPicker.ShowAsync(canCancel: true));

    private Task OnPlayerChosenAsync(ActivePlayer player) => RunSafeAsync(async () =>
    {
        var previous = _player;
        _player = player;
        PlayerBar.Player = player;
        if (previous is not null && previous.Kind != player.Kind && IsPlaying)
        {
            // Another player takes over: the running round counts as aborted for the previous player and starts anew.
            _player = previous;
            await RecordAbortAsync(GameAbortTrigger.ProfileSwitched);
            _player = player;
            await StartRoundAsync();
        }
    });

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

    private void UpdateProgress() =>
        ProgressText = string.Format(CultureInfo.CurrentCulture, AppResources.RecallQuizProgressFormat, Math.Min(_index + 1, _prompts.Count), _prompts.Count);

    /// <summary>
    /// Reads the briefing aloud when the round reaches it only if the admin enabled automatic reading of game
    /// briefings (issue #125); the round never waits for it. The manual "Vorlesen" button works either way.
    /// </summary>
    private void ReadBriefingAutomatically()
    {
        if (_settings.Current.AutoReadGameInstructions)
        {
            _ = SpeakAsync(BriefingText);
        }
    }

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
                Logger.LogInformation("The device cannot read the recall quiz aloud");
            }
        }
        catch (OperationCanceledException)
        {
            // Reading was stopped by the player or by the next step.
        }
        catch (Exception ex)
        {
            // Reading aloud is a help; the text stays readable on screen.
            Logger.LogWarning(ex, "Reading the recall quiz aloud failed");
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
