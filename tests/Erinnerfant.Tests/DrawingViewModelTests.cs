using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

/// <summary>Covers the flow of "Malstunde" (issue #48).</summary>
public sealed class DrawingViewModelTests : IAsyncDisposable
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

    public DrawingViewModelTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_ShowsTheStudioAndAsksWhoIsPlaying()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(DrawingStage.ChoosingPlayer, vm.Stage);
        Assert.Equal("/cache/" + GameArt.DrawingStudioBackground, vm.BackgroundFile);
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

        Assert.Equal(DrawingStage.Briefing, vm.Stage);
        Assert.Equal("Maria Huber", vm.PlayerBar.Name);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal("Stufe 1: Kreis", vm.BriefingHeadline);
        Assert.Equal(DrawingBriefing.For(DrawingLevelCatalog.Get(1)), vm.BriefingText);
        Assert.Equal([vm.BriefingText], _speech.Spoken);

        await DrawAndFinishAsync(vm, jitter: 0);
        await vm.NextLevelCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Level);
        Assert.Equal(2, _speech.Spoken.Count);
        Assert.Equal(DrawingBriefing.For(DrawingLevelCatalog.Get(2)), _speech.Spoken[^1]);
    }

    [Fact]
    public async Task Start_OpensTheSheetWithTheTemplateAndOnlyThenTakesStrokes()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.Sketch.BeginStroke(new DrawingPoint(0.5, 0.5));
        Assert.True(vm.Sketch.IsEmpty);

        vm.StartCommand.Execute(null);

        Assert.True(vm.IsDrawing);
        Assert.True(vm.IsCanvasVisible);
        Assert.Equal(DrawingFigure.Circle, vm.Template!.Figure);
        Assert.Equal(DrawingGuideMode.Full, vm.GuideMode);
        Assert.Equal("Zeichne nach: Kreis", vm.PromptText);
        Assert.Equal("0 von 1 Teilen", vm.ProgressText);
        Assert.False(vm.FinishCommand.CanExecute(null));
        Assert.False(vm.ClearCommand.CanExecute(null));
    }

    [Fact]
    public async Task Strokes_UpdateTheProgressAndEnableFinishAndClear()
    {
        var vm = CreateViewModel();
        vm.Initialize(5);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        var trace = DrawingGameEngineTests.Trace(vm.Template!);

        Draw(vm, trace[0]);

        Assert.True(vm.HasDrawing);
        Assert.True(vm.FinishCommand.CanExecute(null));
        Assert.Equal("1 von 2 Teilen", vm.ProgressText);

        Draw(vm, trace[1]);
        Assert.Equal("2 von 2 Teilen", vm.ProgressText);

        vm.ClearCommand.Execute(null);

        Assert.True(vm.Sketch.IsEmpty);
        Assert.False(vm.HasDrawing);
        Assert.False(vm.FinishCommand.CanExecute(null));
        Assert.Equal("0 von 2 Teilen", vm.ProgressText);
        Assert.True(vm.IsDrawing);
    }

    [Fact]
    public async Task FinishingARound_RecordsAFineMotorScoreAndTheStrokeHistory()
    {
        var vm = CreateViewModel();
        vm.Initialize(5);
        await StartAsMainUserAsync(vm);

        await DrawAndFinishAsync(vm, jitter: 0);

        Assert.Equal(DrawingStage.Finished, vm.Stage);
        Assert.True(vm.IsCanvasVisible);
        Assert.Equal(DrawingGuideMode.Full, vm.GuideMode);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Equal(QuizType.Drawing, score.QuizType);
        Assert.Equal(CognitiveDimension.FineMotor, score.CognitiveDimension);
        Assert.Equal(5, score.DifficultyLevel);
        Assert.Equal(2, score.Moves);
        Assert.Equal(100, score.ScoreValue);
        Assert.True(vm.IsNewPersonalBest);
        Assert.Equal(AppResources.DrawingPraiseGreat, vm.ResultTitle);
        Assert.Equal("100 Punkte · 2 von 2 Teilen gezeichnet", vm.ResultText);
        Assert.Equal("Gut getroffen: Hauswand, Dach", vm.PartsText);
        var record = Assert.Single(await _db.DrawingRounds.GetRecentAsync(5));
        Assert.Equal(DrawingFigure.House, record.Figure);

        var adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.3), _time);
        var dimensions = await adaptive.GetDimensionScoresAsync();
        Assert.Equal(100, dimensions[CognitiveDimension.FineMotor]);
    }

    [Fact]
    public async Task AShakyDrawing_IsPraisedAndNamesWhatIsMissing()
    {
        var vm = CreateViewModel();
        vm.Initialize(7);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        var trace = DrawingGameEngineTests.Trace(vm.Template!, jitter: 0.03, seed: 7);

        foreach (var stroke in trace.Take(4))
        {
            Draw(vm, stroke);
        }

        _time.Advance(TimeSpan.FromSeconds(30));

        await vm.FinishCommand.ExecuteAsync(null);

        Assert.Equal("Beim nächsten Mal: Tür", vm.PartsText.Split(Environment.NewLine)[^1]);
        Assert.Equal(4, vm.Evaluation!.CompletedParts);
        Assert.True(Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue)).ScoreValue >= 60);
    }

    [Fact]
    public async Task TheMemoryLevel_ShowsTheTemplateThenHidesIt()
    {
        var vm = CreateViewModel();
        vm.Initialize(10);
        await StartAsMainUserAsync(vm);

        vm.StartCommand.Execute(null);

        Assert.True(vm.IsMemorizing);
        Assert.Equal(DrawingGuideMode.Full, vm.GuideMode);
        Assert.Equal("Schau dir das Bild gut an – noch 12 Sekunden.", vm.PromptText);
        vm.Sketch.BeginStroke(new DrawingPoint(0.5, 0.5));
        Assert.True(vm.Sketch.IsEmpty);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("Schau dir das Bild gut an – noch 11 Sekunden.", vm.PromptText);

        Advance(11);

        Assert.True(vm.IsDrawing);
        Assert.Equal(DrawingGuideMode.Memory, vm.GuideMode);
        Assert.Equal("Zeichne aus dem Gedächtnis: Haus mit Fenstern und Tür", vm.PromptText);
    }

    [Fact]
    public async Task Pausing_KeepsTheDrawingAndRestartsTheMemoryLook()
    {
        var vm = CreateViewModel();
        vm.Initialize(10);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        Advance(5);

        vm.Pause();
        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.True(vm.IsMemorizing);
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Schau dir das Bild gut an – noch 12 Sekunden.", vm.PromptText);
        Advance(12);
        Assert.True(vm.IsDrawing);
        Draw(vm, [new DrawingPoint(0.2, 0.2), new DrawingPoint(0.8, 0.2)]);

        vm.Pause();
        vm.Sketch.BeginStroke(new DrawingPoint(0.5, 0.5));
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Single(vm.Sketch.Strokes);
        Assert.True(vm.Sketch.IsEnabled);
        Assert.True(vm.PlayTime < TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Leave_WhileDrawing_AsksAndStaysOnRequest()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal((AppResources.DrawingLeaveTitle, AppResources.DrawingLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
        Assert.True(vm.IsDrawing);
        Assert.True(vm.Sketch.IsEnabled);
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
        Assert.Equal(QuizType.Drawing, abort.QuizType);
        Assert.Equal(AbortReason.TooHard, abort.AbortReason);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task KeepingOnPlaying_AfterEndGame_ContinuesDrawing()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.Choice = null;

        await vm.EndGameCommand.ExecuteAsync(null);

        Assert.True(vm.IsDrawing);
        Assert.True(vm.Sketch.IsEnabled);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Guests_PlayWithoutAScoreOrStrokeHistory()
    {
        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        await DrawAndFinishAsync(vm, jitter: 0);

        Assert.True(vm.IsGuestResult);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Empty(await _db.DrawingRounds.GetRecentAsync(5));
    }

    private void Advance(int seconds)
    {
        for (var i = 0; i < seconds; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
        }
    }

    private static void Draw(DrawingViewModel vm, IReadOnlyList<DrawingPoint> stroke)
    {
        vm.Sketch.BeginStroke(stroke[0]);
        foreach (var point in stroke.Skip(1))
        {
            vm.Sketch.ContinueStroke(point);
        }

        vm.Sketch.EndStroke();
    }

    private async Task DrawAndFinishAsync(DrawingViewModel vm, double jitter)
    {
        vm.StartCommand.Execute(null);
        foreach (var stroke in DrawingGameEngineTests.Trace(vm.Template!, jitter))
        {
            Draw(vm, stroke);
        }

        _time.Advance(TimeSpan.FromSeconds(30));
        await vm.FinishCommand.ExecuteAsync(null);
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

    private static async Task StartAsMainUserAsync(DrawingViewModel vm)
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
    }

    private DrawingViewModel CreateViewModel()
    {
        var random = new FixedRandomProvider(0.3);
        return new DrawingViewModel(
            new DrawingGameEngine(_db.DrawingRounds, _time),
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
            NullLogger<DrawingViewModel>.Instance);
    }
}
