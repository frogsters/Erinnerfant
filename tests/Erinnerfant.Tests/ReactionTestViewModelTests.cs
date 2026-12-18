using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Covers the flow of "Blitzschnell" (issue #47).</summary>
public sealed class ReactionTestViewModelTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeTextToSpeechService _speech = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeGameImageStore _images = new();
    private readonly RecordingTonePlayer _audio = new();
    private readonly CardService _cards;

    public ReactionTestViewModelTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_ShowsTheMeadowAndAsksWhoIsPlaying()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(ReactionTestStage.ChoosingPlayer, vm.Stage);
        Assert.Equal("/cache/" + GameArt.MeadowBackground, vm.BackgroundFile);
        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.CanCancel);
    }

    [Fact]
    public async Task EveryLevelStart_ReadsTheShortBriefingAloudWhenEnabled()
    {
        _settings.Save(_settings.Current with { AutoReadGameInstructions = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.Equal(ReactionTestStage.Briefing, vm.Stage);
        Assert.Equal("Maria Huber", vm.PlayerBar.Name);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal("Stufe 1: Tippe flink auf das rote Feld!", vm.BriefingHeadline);
        Assert.Equal(ReactionTestBriefing.For(ReactionTestLevelCatalog.Get(1)), vm.BriefingText);
        Assert.Equal([vm.BriefingText], _speech.Spoken);

        await PlayRoundAsync(vm, TimeSpan.FromMilliseconds(400));
        await PlayRoundAsync(vm, TimeSpan.FromMilliseconds(400));
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Level);
        Assert.Equal(2, _speech.Spoken.Count);
        Assert.Equal(ReactionTestBriefing.For(ReactionTestLevelCatalog.Get(2)), _speech.Spoken[^1]);
    }

    [Fact]
    public async Task TheRedField_AppearsAfterTheDeterministicWaitWithAGentleTone()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);

        vm.StartCommand.Execute(null);

        var trial = vm.CurrentTrial!;
        Assert.True(vm.IsWaiting);
        Assert.False(vm.IsTargetVisible);
        Assert.Equal("Feld 1 von 6", vm.ProgressText);
        Assert.Equal(AppResources.ReactionTestPromptWaiting, vm.PromptText);
        Assert.Equal(AppResources.ReactionTestBoardWaitingDescription, vm.BoardDescription);

        _time.Advance(trial.Wait - TimeSpan.FromMilliseconds(1));
        Assert.True(vm.IsWaiting);
        _time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.True(vm.IsResponding);
        Assert.True(vm.IsTargetVisible);
        Assert.Equal((trial.TargetX, trial.TargetY, ReactionTestLevelCatalog.Get(1).TargetSize), (vm.TargetX, vm.TargetY, vm.TargetSize));
        Assert.Equal(AppResources.ReactionTestPromptGo, vm.PromptText);
        Assert.Equal(AppResources.ReactionTestBoardTargetDescription, vm.BoardDescription);
        Assert.Equal(["/cache/" + GameArt.ReactionGoTone], _audio.Played);
    }

    [Fact]
    public async Task TappingTheRedField_MeasuresTheReactionTimeInMilliseconds()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ShowTarget(vm);

        _time.Advance(TimeSpan.FromMilliseconds(437));
        await vm.TapTargetCommand.ExecuteAsync(null);

        var answer = Assert.Single(vm.Answers);
        Assert.Equal(TimeSpan.FromMilliseconds(437), answer.ReactionTime);
        Assert.Equal("437 Millisekunden – prima!", vm.FeedbackText);
        Assert.True(vm.IsWaiting);
        Assert.Equal(1, vm.TrialIndex);
        Assert.Equal("Feld 2 von 6", vm.ProgressText);
    }

    [Fact]
    public async Task AnEarlyTap_ShowsACalmHintAndRestartsTheSameWait()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        var trial = vm.CurrentTrial!;

        _time.Advance(TimeSpan.FromMilliseconds(800));
        vm.TapBoardCommand.Execute(null);

        Assert.Equal(1, vm.EarlyTaps);
        Assert.Equal(AppResources.ReactionTestFeedbackEarly, vm.FeedbackText);
        Assert.Equal("Zu früh getippt – warte auf das Signal.", vm.FeedbackText);
        Assert.Empty(vm.Answers);
        Assert.Same(trial, vm.CurrentTrial);
        Assert.True(vm.IsWaiting);

        _time.Advance(trial.Wait - TimeSpan.FromMilliseconds(800));
        Assert.True(vm.IsWaiting);
        _time.Advance(TimeSpan.FromMilliseconds(800));
        Assert.True(vm.IsResponding);
        Assert.Null(vm.FeedbackText);
    }

    [Fact]
    public async Task TapsRightAfterATrialStarts_AreIgnoredAsTheEndOfThePreviousTap()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        _time.Advance(TimeSpan.FromMilliseconds(100));
        vm.TapBoardCommand.Execute(null);
        await vm.TapTargetCommand.ExecuteAsync(null);

        Assert.Equal(0, vm.EarlyTaps);
        Assert.Null(vm.FeedbackText);
    }

    [Fact]
    public async Task TheYellowFlash_ComesAndGoesAndATapOnItIsAnEarlyTap()
    {
        var vm = CreateViewModel();
        vm.Initialize(6);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        while (!vm.CurrentTrial!.HasFlash)
        {
            ShowTarget(vm);
            _time.Advance(TimeSpan.FromMilliseconds(500));
            await vm.TapTargetCommand.ExecuteAsync(null);
        }

        var trial = vm.CurrentTrial!;
        var flash = trial.Flash!;
        var duration = ReactionTestLevelCatalog.Get(6).FlashDuration;
        _time.Advance(flash.Offset);
        Assert.True(vm.IsFlashVisible);
        Assert.Equal((flash.X, flash.Y), (vm.FlashX, vm.FlashY));
        Assert.Equal(AppResources.ReactionTestBoardFlashDescription, vm.BoardDescription);
        Assert.False(vm.IsTargetVisible);

        _time.Advance(duration);
        Assert.False(vm.IsFlashVisible);
        Assert.True(vm.IsWaiting);

        _time.Advance(trial.Wait - flash.Offset - duration);
        Assert.True(vm.IsResponding);

        // Again, but this time the player taps the flash.
        await vm.TapTargetCommand.ExecuteAsync(null);
        while (!vm.CurrentTrial!.HasFlash)
        {
            ShowTarget(vm);
            _time.Advance(TimeSpan.FromMilliseconds(500));
            await vm.TapTargetCommand.ExecuteAsync(null);
        }

        var early = vm.EarlyTaps;
        _time.Advance(vm.CurrentTrial!.Flash!.Offset);
        vm.TapBoardCommand.Execute(null);

        Assert.Equal(early + 1, vm.EarlyTaps);
        Assert.Equal(AppResources.ReactionTestFeedbackFlash, vm.FeedbackText);
        Assert.False(vm.IsFlashVisible);
        Assert.True(vm.IsWaiting);
    }

    [Fact]
    public async Task ATapBesideTheRedField_OnlyHints()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ShowTarget(vm);

        vm.TapBoardCommand.Execute(null);

        Assert.Equal(AppResources.ReactionTestFeedbackMissed, vm.FeedbackText);
        Assert.Empty(vm.Answers);
        Assert.Equal(0, vm.EarlyTaps);
        Assert.True(vm.IsResponding);
    }

    [Fact]
    public async Task AnUntappedField_CountsAsTooLateAfterTheAnswerTime()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ShowTarget(vm);

        _time.Advance(ReactionTestLevelCatalog.Get(1).ResponseWindow);

        var answer = Assert.Single(vm.Answers);
        Assert.True(answer.IsTimeout);
        Assert.Equal(AppResources.ReactionTestFeedbackTimeout, vm.FeedbackText);
        Assert.True(vm.IsWaiting);
        Assert.False(vm.IsTargetVisible);
    }

    [Fact]
    public async Task FinishingARound_RecordsAReactionScoreForTheAdaptiveEngine()
    {
        var vm = CreateViewModel();
        vm.Initialize(2);
        await StartAsMainUserAsync(vm);

        await PlayRoundAsync(vm, TimeSpan.FromMilliseconds(500));

        Assert.Equal(ReactionTestStage.Finished, vm.Stage);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Equal(QuizType.ReactionTest, score.QuizType);
        Assert.Equal(CognitiveDimension.Reaction, score.CognitiveDimension);
        Assert.Equal(2, score.DifficultyLevel);
        Assert.Equal(6, score.Moves);
        Assert.Equal(100, score.ScoreValue);
        Assert.True(score.IsCompleted);
        Assert.True(vm.IsNewPersonalBest);
        Assert.Equal("100 Punkte · 6 von 6 getroffen · im Schnitt 500 ms · am schnellsten 500 ms", vm.ResultText);
        Assert.Equal(AppResources.ReactionTestPraiseGreat, vm.ResultTitle);

        var adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.3), _time);
        var dimensions = await adaptive.GetDimensionScoresAsync();
        Assert.Equal(100, dimensions[CognitiveDimension.Reaction]);
    }

    [Fact]
    public async Task EarlyTaps_AppearCalmlyInTheResult()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _time.Advance(TimeSpan.FromMilliseconds(500));
        vm.TapBoardCommand.Execute(null);

        while (!vm.IsFinished)
        {
            ShowTarget(vm);
            _time.Advance(TimeSpan.FromMilliseconds(400));
            await vm.TapTargetCommand.ExecuteAsync(null);
        }

        Assert.EndsWith("1-mal zu früh getippt.", vm.ResultText, StringComparison.Ordinal);
        Assert.Equal(98, Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue)).ScoreValue);
    }

    [Fact]
    public async Task Pausing_RestartsTheInterruptedTrialWithItsWait()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ShowTarget(vm);

        vm.Pause();
        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.Empty(vm.Answers);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsWaiting);
        Assert.False(vm.IsTargetVisible);
        Assert.Equal(0, vm.TrialIndex);
        Assert.Empty(vm.Answers);
    }

    [Fact]
    public async Task Leave_WhileRunning_AsksAndStaysOnRequest()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal((AppResources.ReactionTestLeaveTitle, AppResources.ReactionTestLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
        Assert.True(vm.IsWaiting);
        Assert.Equal(0, _navigation.BackCount);

        _dialogs.ConfirmResult = true;
        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _navigation.BackCount);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Leave_OnTheBriefing_ClosesWithoutAsking()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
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
        Assert.Equal(QuizType.ReactionTest, abort.QuizType);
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
        ShowTarget(vm);

        Assert.True(vm.IsResponding);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Guests_PlayWithoutAScore()
    {
        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        await PlayRoundAsync(vm, TimeSpan.FromMilliseconds(400));

        Assert.True(vm.IsGuestResult);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue));
    }

    [Fact]
    public async Task AFailingTone_NeverStopsTheRound()
    {
        _audio.Throws = true;
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        ShowTarget(vm);

        Assert.True(vm.IsTargetVisible);
        Assert.False(vm.HasError);
    }

    private void ShowTarget(ReactionTestViewModel vm)
    {
        var step = TimeSpan.FromMilliseconds(50);
        while (vm.IsWaiting)
        {
            _time.Advance(step);
        }

        Assert.True(vm.IsResponding);
    }

    private async Task PlayRoundAsync(ReactionTestViewModel vm, TimeSpan reaction)
    {
        vm.StartCommand.Execute(null);
        while (!vm.IsFinished)
        {
            ShowTarget(vm);
            _time.Advance(reaction);
            await vm.TapTargetCommand.ExecuteAsync(null);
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

    private static async Task StartAsMainUserAsync(ReactionTestViewModel vm)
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
        await PlayRoundAsync(vm, TimeSpan.FromMilliseconds(400));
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
        await PlayRoundAsync(vm, TimeSpan.FromMilliseconds(400));
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Equal(2, _speech.Spoken.Count);
        Assert.Equal(vm.BriefingText, _speech.Spoken[^1]);

    }

    private ReactionTestViewModel CreateViewModel()
    {
        var random = new FixedRandomProvider(0.3);
        return new ReactionTestViewModel(
            new ReactionTestEngine(),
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
            NullLogger<ReactionTestViewModel>.Instance);
    }

    private sealed class RecordingTonePlayer : IAudioClipPlayer
    {
        public List<string> Played { get; } = [];

        public bool Throws { get; set; }

        public Task<bool> PlayAsync(string file, CancellationToken cancellationToken = default)
        {
            if (Throws)
            {
                throw new InvalidOperationException("No audio");
            }

            Played.Add(file);
            return Task.FromResult(true);
        }
    }
}
