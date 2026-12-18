using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Covers the flow of "Startampel" (issue #45).</summary>
public sealed class StroopViewModelTests : IAsyncDisposable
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
    private readonly CardService _cards;

    public StroopViewModelTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_ShowsTheRacetrackAndAsksWhoIsPlaying()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(StroopStage.ChoosingPlayer, vm.Stage);
        Assert.Equal("/cache/" + GameArt.RacetrackBackground, vm.BackgroundFile);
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

        Assert.Equal(StroopStage.Briefing, vm.Stage);
        Assert.Equal("Maria Huber", vm.PlayerBar.Name);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal("Stufe 1: Welche Farbe hat die Schrift?", vm.BriefingHeadline);
        Assert.Equal(StroopBriefing.For(StroopLevelCatalog.Get(1)), vm.BriefingText);
        Assert.Equal([vm.BriefingText], _speech.Spoken);

        await PlayRoundAsync(vm, _ => true);
        await PlayRoundAsync(vm, _ => true);
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Level);
        Assert.Equal(2, _speech.Spoken.Count);
        Assert.Equal(StroopBriefing.For(StroopLevelCatalog.Get(2)), _speech.Spoken[^1]);
    }

    [Fact]
    public async Task TheStartingLights_GoOnOneByOneAndOutWhenTheWordAppears()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        var interval = StroopLevelCatalog.Get(1).LightInterval;

        vm.StartCommand.Execute(null);

        Assert.True(vm.IsCountingDown);
        Assert.Equal((0, 5), (vm.LitLights, vm.ActiveLights));
        Assert.Equal("Wort 1 von 8", vm.ProgressText);
        Assert.Equal(string.Empty, vm.WordText);
        for (var lamp = 1; lamp <= 5; lamp++)
        {
            _time.Advance(interval);
            Assert.Equal(lamp, vm.LitLights);
        }

        _time.Advance(interval);

        Assert.True(vm.IsResponding);
        Assert.Equal(0, vm.LitLights);
        var trial = vm.CurrentTrial!;
        Assert.Equal(StroopBriefing.NameOf(trial.Word), vm.WordText);
        Assert.Equal(trial.Ink, vm.WordInk);
        Assert.Equal(trial.Buttons, vm.ColorOptions.Select(o => o.Color));
        Assert.Equal("Startampel: 0 von 5 Lampen leuchten", vm.LightsDescription);
    }

    [Fact]
    public async Task TappingTheInkColor_CountsAndTheWordMeaningDoesNot()
    {
        var vm = CreateViewModel();
        vm.Initialize(3);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        while (!vm.IsFinished)
        {
            ShowWord(vm);
            var trial = vm.CurrentTrial!;
            var chosen = trial.IsCongruent ? trial.Ink : trial.Word;
            await vm.ChooseColorCommand.ExecuteAsync(vm.ColorOptions.Single(o => o.Color == chosen));
            if (!vm.IsFinished)
            {
                Assert.Equal(
                    trial.IsCongruent ? AppResources.StroopFeedbackCorrect : $"Die Schrift war {StroopBriefing.NameOf(trial.Ink)}.",
                    vm.FeedbackText);
            }
        }

        var level = StroopLevelCatalog.Get(3);
        Assert.Equal(level.CongruentCount, vm.Answers.Count(a => a.IsCorrect));
        Assert.All(vm.Answers.Where(a => !a.Trial.IsCongruent), a => Assert.False(a.IsCorrect));
    }

    [Fact]
    public async Task FinishingARound_RecordsAnExecutiveControlScoreForTheAdaptiveEngine()
    {
        var vm = CreateViewModel();
        vm.Initialize(2);
        await StartAsMainUserAsync(vm);

        await PlayRoundAsync(vm, _ => true);

        Assert.Equal(StroopStage.Finished, vm.Stage);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Equal(QuizType.Stroop, score.QuizType);
        Assert.Equal(CognitiveDimension.ExecutiveControl, score.CognitiveDimension);
        Assert.Equal(2, score.DifficultyLevel);
        Assert.Equal(8, score.Moves);
        Assert.Equal(100, score.ScoreValue);
        Assert.True(score.IsCompleted);
        Assert.True(vm.IsNewPersonalBest);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResources.StroopResultFormat, "100", 8, 8, 0.5.ToString("0.0", System.Globalization.CultureInfo.CurrentCulture)), vm.ResultText);
        Assert.Equal(AppResources.StroopPraiseGreat, vm.ResultTitle);

        var adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.3), _time);
        var dimensions = await adaptive.GetDimensionScoresAsync();
        Assert.Equal(100, dimensions[CognitiveDimension.ExecutiveControl]);
    }

    [Fact]
    public async Task AnUnansweredWord_CountsAsTooLateAfterTheAnswerTime()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ShowWord(vm);

        _time.Advance(StroopLevelCatalog.Get(1).ResponseWindow);

        var answer = Assert.Single(vm.Answers);
        Assert.True(answer.IsTimeout);
        Assert.Equal(AppResources.StroopFeedbackTimeout, vm.FeedbackText);
        Assert.True(vm.IsCountingDown);
        Assert.Equal("Wort 2 von 8", vm.ProgressText);
    }

    [Fact]
    public async Task TapsOutsideTheAnswerTime_AreIgnored()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        await vm.ChooseColorCommand.ExecuteAsync(vm.ColorOptions[0]);

        Assert.Empty(vm.Answers);
        Assert.True(vm.IsCountingDown);
    }

    [Fact]
    public async Task Pausing_RestartsTheInterruptedWordWithItsStartingLights()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        ShowWord(vm);

        vm.Pause();
        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.Empty(vm.Answers);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsCountingDown);
        Assert.Equal(0, vm.TrialIndex);
        Assert.Equal(0, vm.LitLights);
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
        Assert.Equal((AppResources.StroopLeaveTitle, AppResources.StroopLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
        Assert.True(vm.IsCountingDown);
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
        Assert.Equal(QuizType.Stroop, abort.QuizType);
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
        ShowWord(vm);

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

        await PlayRoundAsync(vm, _ => true);

        Assert.True(vm.IsGuestResult);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue));
    }

    private void ShowWord(StroopViewModel vm)
    {
        var interval = StroopLevelCatalog.Get(vm.Level).LightInterval;
        while (vm.IsCountingDown)
        {
            _time.Advance(interval);
        }

        Assert.True(vm.IsResponding);
    }

    private async Task PlayRoundAsync(StroopViewModel vm, Func<StroopTrial, bool> isRight)
    {
        vm.StartCommand.Execute(null);
        while (!vm.IsFinished)
        {
            ShowWord(vm);
            _time.Advance(TimeSpan.FromMilliseconds(500));
            var trial = vm.CurrentTrial!;
            var chosen = isRight(trial) ? trial.Ink : vm.ColorOptions.First(o => o.Color != trial.Ink).Color;
            await vm.ChooseColorCommand.ExecuteAsync(vm.ColorOptions.Single(o => o.Color == chosen));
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

    private static async Task StartAsMainUserAsync(StroopViewModel vm)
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

    private StroopViewModel CreateViewModel()
    {
        var random = new FixedRandomProvider(0.3);
        return new StroopViewModel(
            new StroopEngine(),
            new AdaptiveEngine(_db.Scores, _db.QuizControls, random, _time),
            new ScoringEngine(_db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance),
            new PlayerService(_db.People, NullLogger<PlayerService>.Instance),
            _images,
            _speech,
            _settings,
            new QuizInvitationService(_cards, _db.Scores, _features, _time),
            _navigation,
            _dialogs,
            new InlineUiDispatcher(),
            _time,
            NullLogger<StroopViewModel>.Instance);
    }
}
