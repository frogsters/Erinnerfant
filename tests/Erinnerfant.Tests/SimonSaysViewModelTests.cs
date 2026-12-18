using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Covers the flow of "Klangfolge" (Simon-Says, issue #46).</summary>
public sealed class SimonSaysViewModelTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(50);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeTextToSpeechService _speech = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeGameImageStore _images = new();
    private readonly ToneRecorder _audio = new();
    private readonly CardService _cards;

    public SimonSaysViewModelTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_ShowsTheMusicGardenAndAsksWhoIsPlaying()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(SimonSaysStage.ChoosingPlayer, vm.Stage);
        Assert.Equal("/cache/" + GameArt.MusicGardenBackground, vm.BackgroundFile);
        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.Equal(SimonSaysRound.Pads, vm.Pads.Select(p => p.Pad));
        Assert.Equal("Knopf Rot, tiefer Ton", vm.Pads[0].Description);
        Assert.Equal(4, vm.Pads.Select(p => p.Symbol).Distinct().Count());
    }

    [Fact]
    public async Task EveryLevelStart_ReadsTheShortBriefingAloudWhenEnabled()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.Equal(SimonSaysStage.Briefing, vm.Stage);
        Assert.Equal("Maria Huber", vm.PlayerBar.Name);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal("Stufe 1: Hör gut zu!", vm.BriefingHeadline);
        Assert.Equal([SimonSaysBriefing.For(SimonSaysLevelCatalog.Get(1))], _speech.Spoken);

        await PlayRoundAsync(vm, _ => true);
        await PlayRoundAsync(vm, _ => true);
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Level);
        Assert.Equal(SimonSaysBriefing.For(SimonSaysLevelCatalog.Get(2)), _speech.Spoken[^1]);
    }

    [Fact]
    public async Task TheSequence_LightsEveryPadWithItsToneOneAfterAnother()
    {
        var vm = CreateViewModel();
        vm.Initialize(4);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        var sequence = vm.CurrentSequence!;
        var lit = new List<SimonPad>();
        var wasDark = true;

        Assert.True(vm.IsListening);
        Assert.Equal("Folge 1 von 3", vm.ProgressText);
        Assert.Equal(AppResources.SimonSaysPromptListen, vm.PromptText);
        while (vm.IsListening)
        {
            _time.Advance(Tick);
            Assert.True(vm.Pads.Count(p => p.IsLit) <= 1);
            var pad = vm.Pads.SingleOrDefault(p => p.IsLit);
            if (pad is not null && wasDark)
            {
                lit.Add(pad.Pad);
            }

            wasDark = pad is null;
        }

        Assert.Equal(sequence, lit);
        Assert.Equal(sequence.Select(GameArt.SimonSaysTone).Select(f => "/cache/" + f), _audio.Played);
        Assert.True(vm.IsRepeating);
        Assert.Equal(AppResources.SimonSaysPromptRepeat, vm.PromptText);
        Assert.All(vm.Pads, p => Assert.False(p.IsLit));
    }

    [Fact]
    public async Task TapsWhileTheSequencePlays_AreIgnored()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        await vm.TapPadCommand.ExecuteAsync(vm.Pads[0]);

        Assert.True(vm.IsListening);
        Assert.Empty(_audio.Played);
        Assert.Empty(vm.Results);
    }

    [Fact]
    public async Task RepeatingTheExactSequence_SolvesItAndLightsTheTappedPad()
    {
        var vm = CreateViewModel();
        vm.Initialize(3);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ListenToTheEnd(vm);
        var sequence = vm.CurrentSequence!;

        var first = vm.Pads.Single(p => p.Pad == sequence[0]);
        await vm.TapPadCommand.ExecuteAsync(first);
        Assert.True(first.IsLit);
        Assert.Equal("/cache/" + GameArt.SimonSaysTone(sequence[0]), _audio.Played[^1]);
        _time.Advance(SimonSaysLevel.TapFlash);
        Assert.False(first.IsLit);

        foreach (var pad in sequence.Skip(1))
        {
            await vm.TapPadCommand.ExecuteAsync(vm.Pads.Single(p => p.Pad == pad));
        }

        var result = Assert.Single(vm.Results);
        Assert.True(result.IsSolvedAtFirstTry);
        Assert.Equal(3, result.CorrectTaps);
        Assert.True(vm.IsShowingFeedback);
        Assert.Equal(AppResources.SimonSaysFeedbackCorrect, vm.FeedbackText);

        _time.Advance(SimonSaysLevel.FeedbackPause);

        Assert.True(vm.IsListening);
        Assert.Equal(1, vm.SequenceIndex);
        Assert.Equal("Folge 2 von 3", vm.ProgressText);
    }

    [Fact]
    public async Task AFirstSlip_ReplaysTheSequenceCalmlyAndASecondMovesOn()
    {
        var vm = CreateViewModel();
        vm.Initialize(2);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ListenToTheEnd(vm);
        var sequence = vm.CurrentSequence!;
        var wrong = vm.Pads.First(p => p.Pad != sequence[0]);

        await vm.TapPadCommand.ExecuteAsync(wrong);

        Assert.Equal(AppResources.SimonSaysFeedbackRetry, vm.FeedbackText);
        Assert.Equal(2, vm.Attempt);
        Assert.Empty(vm.Results);
        _time.Advance(SimonSaysLevel.FeedbackPause);
        Assert.True(vm.IsListening);
        Assert.Equal(0, vm.SequenceIndex);

        ListenToTheEnd(vm);
        await vm.TapPadCommand.ExecuteAsync(vm.Pads.Single(p => p.Pad == sequence[0]));
        await vm.TapPadCommand.ExecuteAsync(vm.Pads.First(p => p.Pad != sequence[1]));

        var result = Assert.Single(vm.Results);
        Assert.False(result.IsSolved);
        Assert.Equal((2, 1), (result.Attempts, result.CorrectTaps));
        Assert.Equal(AppResources.SimonSaysFeedbackNext, vm.FeedbackText);
        _time.Advance(SimonSaysLevel.FeedbackPause);
        Assert.Equal(1, vm.SequenceIndex);
        Assert.Equal(1, vm.Attempt);
    }

    [Fact]
    public async Task NoTapWithinTheAnswerTime_CountsLikeASlip()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ListenToTheEnd(vm);

        _time.Advance(SimonSaysLevel.ResponseWindow);

        Assert.True(vm.IsShowingFeedback);
        Assert.Equal(2, vm.Attempt);
        Assert.Equal(AppResources.SimonSaysFeedbackRetry, vm.FeedbackText);
    }

    [Fact]
    public async Task FinishingARound_RecordsAnAuditoryWorkingMemoryScoreForTheAdaptiveEngine()
    {
        var vm = CreateViewModel();
        vm.Initialize(5);
        await StartAsMainUserAsync(vm);

        await PlayRoundAsync(vm, _ => true);

        Assert.Equal(SimonSaysStage.Finished, vm.Stage);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Equal(QuizType.SimonSays, score.QuizType);
        Assert.Equal(CognitiveDimension.AuditoryWorkingMemory, score.CognitiveDimension);
        Assert.Equal(5, score.DifficultyLevel);
        Assert.Equal(15, score.Moves);
        Assert.Equal(100, score.ScoreValue);
        Assert.False(score.IsExcludedFromScoring);
        Assert.True(vm.IsNewPersonalBest);
        Assert.Equal(AppResources.SimonSaysPraiseGreat, vm.ResultTitle);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.SimonSaysResultFormat, "100", 3, 3, 0.5.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture)), vm.ResultText);

        var adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.3), _time);
        Assert.Equal(100, (await adaptive.GetDimensionScoresAsync())[CognitiveDimension.AuditoryWorkingMemory]);
    }

    [Fact]
    public async Task EveryLevel_PlaysSequencesOfItsLength()
    {
        for (var level = 1; level <= SimonSaysLevelCatalog.MaxLevel; level++)
        {
            var vm = CreateViewModel();
            vm.Initialize(level);
            await StartAsMainUserAsync(vm);
            vm.StartCommand.Execute(null);

            Assert.Equal(level, vm.CurrentSequence!.Count);
            Assert.Equal(new SimonSaysEngine().CreateRound(level).Sequences[0], vm.CurrentSequence);
        }
    }

    [Fact]
    public async Task TonesNeverOverlap_ANewToneStopsAndAwaitsThePreviousOne()
    {
        _audio.Blocking = true;
        var vm = CreateViewModel();
        vm.Initialize(3);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ListenToTheEnd(vm);
        var sequence = vm.CurrentSequence!;

        await vm.TapPadCommand.ExecuteAsync(vm.Pads.Single(p => p.Pad == sequence[0]));
        await vm.TapPadCommand.ExecuteAsync(vm.Pads.Single(p => p.Pad == sequence[1]));

        Assert.Equal(1, _audio.MaxConcurrent);
        Assert.Equal(1, _audio.Active);
        Assert.Equal(sequence.Count + 2, _audio.Played.Count);
        Assert.Equal(sequence.Count + 1, _audio.Cancelled);
    }

    [Fact]
    public async Task WithoutSound_TheLitPadsKeepTheGamePlayable()
    {
        _audio.Succeeds = false;
        var vm = CreateViewModel();
        vm.Initialize(2);
        await StartAsMainUserAsync(vm);

        await PlayRoundAsync(vm, _ => true);

        Assert.True(vm.IsFinished);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task Pausing_StopsTheToneAndReplaysTheInterruptedSequence()
    {
        _audio.Blocking = true;
        var vm = CreateViewModel();
        vm.Initialize(3);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _time.Advance(SimonSaysLevel.LeadIn);
        Assert.Equal(1, _audio.Active);

        vm.Pause();
        Assert.Equal(0, _audio.Active);
        Assert.All(vm.Pads, p => Assert.False(p.IsLit));
        _time.Advance(TimeSpan.FromMinutes(5));
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsListening);
        Assert.Equal(0, vm.SequenceIndex);
        Assert.All(vm.Pads, p => Assert.False(p.IsLit));
    }

    [Fact]
    public async Task Leave_WhileRunning_AsksAndStaysOnRequest()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal((AppResources.SimonSaysLeaveTitle, AppResources.SimonSaysLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
        Assert.True(vm.IsListening);
        Assert.Equal(0, _navigation.BackCount);

        _dialogs.ConfirmResult = true;
        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _navigation.BackCount);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task EndingTheGame_RecordsAnAbortWithTheReason()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.Choice = "Zu schwer";

        await vm.EndGameCommand.ExecuteAsync(null);

        var abort = Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue));
        Assert.Equal(QuizType.SimonSays, abort.QuizType);
        Assert.Equal(AbortReason.TooHard, abort.AbortReason);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task KeepingOnPlaying_AfterEndGame_ContinuesTheRound()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.Choice = null;

        await vm.EndGameCommand.ExecuteAsync(null);
        ListenToTheEnd(vm);

        Assert.True(vm.IsRepeating);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Guests_PlayWithoutAScore()
    {
        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        await PlayRoundAsync(vm, _ => true);

        Assert.True(vm.IsGuestResult);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue));
    }

    private void ListenToTheEnd(SimonSaysViewModel vm)
    {
        for (var i = 0; i < 1000 && vm.IsListening; i++)
        {
            _time.Advance(Tick);
        }

        Assert.True(vm.IsRepeating);
    }

    private async Task PlayRoundAsync(SimonSaysViewModel vm, Func<int, bool> isRight)
    {
        vm.StartCommand.Execute(null);
        while (!vm.IsFinished)
        {
            ListenToTheEnd(vm);
            foreach (var pad in vm.CurrentSequence!)
            {
                _time.Advance(TimeSpan.FromMilliseconds(500));
                var chosen = isRight(vm.SequenceIndex) ? pad : vm.Pads.First(p => p.Pad != pad).Pad;
                await vm.TapPadCommand.ExecuteAsync(vm.Pads.Single(p => p.Pad == chosen));
            }

            if (vm.IsShowingFeedback)
            {
                _time.Advance(SimonSaysLevel.FeedbackPause);
            }
        }
    }

    [Fact]
    public async Task TheWerSpieltScreen_OffersTheRecommendedLevelAndStartsTheRoundOnTheChosenOne()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        var picker = vm.PlayerPicker;
        Assert.True(picker.IsLevelSelectorVisible);
        Assert.Equal(1, picker.SelectedLevel);
        Assert.Equal("Empfohlen: Stufe 1", picker.RecommendedLevelText);
        picker.IncreaseLevelCommand.Execute(null);
        picker.IncreaseLevelCommand.Execute(null);
        await picker.ChooseMainUserCommand.ExecuteAsync(null);

        Assert.Equal("Stufe 3", vm.LevelText);
    }

    [Fact]
    public async Task ASwitchInTheMiddleOfTheGame_ShowsNoLevelChoice()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);

        await vm.PlayerBar.SwitchCommand.ExecuteAsync(null);

        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.IsLevelSelectorVisible);
        Assert.Null(vm.PlayerPicker.ChosenLevel);
    }

    private static async Task StartAsMainUserAsync(SimonSaysViewModel vm)
    {
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Briefing_IsNotReadAloudByItself_WhenAutomaticReadingIsOff()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.IsBriefing);
        Assert.Empty(_speech.Spoken);
        await PlayRoundAsync(vm, _ => true);
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Empty(_speech.Spoken);


        vm.ReadBriefingCommand.Execute(null);

        Assert.Equal(vm.BriefingText, _speech.Spoken[^1]);
    }

    [Fact]
    public async Task Briefing_IsReadAloudByItself_WhenAutomaticReadingIsOn()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.IsBriefing);
        Assert.Equal([vm.BriefingText], _speech.Spoken);
        await PlayRoundAsync(vm, _ => true);
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Equal(2, _speech.Spoken.Count);
        Assert.Equal(vm.BriefingText, _speech.Spoken[^1]);

    }

    private SimonSaysViewModel CreateViewModel()
    {
        var random = new FixedRandomProvider(0.3);
        return new SimonSaysViewModel(
            new SimonSaysEngine(),
            new AdaptiveEngine(_db.Scores, _db.QuizControls, random, _time),
            new ScoringEngine(_db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance),
            new PlayerService(_db.People, NullLogger<PlayerService>.Instance),
            _images,
            _audio,
            _speech,
            _settings,
            new QuizInvitationService(_cards, _db.Scores, _features, _time),
            _navigation,
            _dialogs,
            new InlineUiDispatcher(),
            _time,
            NullLogger<SimonSaysViewModel>.Instance);
    }

    /// <summary>An <see cref="IAudioClipPlayer"/> recording the tones; when blocking, a tone plays until it is cancelled.</summary>
    private sealed class ToneRecorder : IAudioClipPlayer
    {
        private readonly List<string> _played = [];

        public bool Blocking { get; set; }

        public bool Succeeds { get; set; } = true;

        public IReadOnlyList<string> Played => _played;

        public int Active { get; private set; }

        public int MaxConcurrent { get; private set; }

        public int Cancelled { get; private set; }

        public async Task<bool> PlayAsync(string file, CancellationToken cancellationToken = default)
        {
            _played.Add(file);
            Active++;
            MaxConcurrent = Math.Max(MaxConcurrent, Active);
            try
            {
                if (!Blocking)
                {
                    return Succeeds;
                }

                var stopped = new TaskCompletionSource();
                await using (cancellationToken.Register(() => stopped.TrySetResult()))
                {
                    await stopped.Task;
                }

                Cancelled++;
                return false;
            }
            finally
            {
                Active--;
            }
        }
    }
}
