using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

public sealed class ImagePuzzleViewModelTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeTextToSpeechService _speech = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly CardService _cards;

    public ImagePuzzleViewModelTests()
    {
        _cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_AsksWhoIsPlayingWithoutAWayAround()
    {
        var vm = CreateViewModel();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(PuzzleStage.ChoosingPlayer, vm.Stage);
        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.CanCancel);
        Assert.Equal("/cache/" + GameArt.WoodTableBackground, vm.BackgroundFile);
    }

    [Fact]
    public async Task ChoosingTheMainUser_ShowsTheBriefingOfTheAdaptiveLevelAndKeepsTheGame()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.Equal(PuzzleStage.Briefing, vm.Stage);
        Assert.False(vm.PlayerPicker.IsVisible);
        Assert.Equal("Maria Huber", vm.PlayerBar.Name);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal(ImagePuzzleBriefing.For(ImagePuzzleLevelCatalog.Get(1)), vm.BriefingText);
        Assert.Equal(9, vm.Pieces.Count);
        Assert.True(vm.ShowsHelperGrid);
        Assert.False(vm.AllowsRotation);
        Assert.NotNull(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task ReadBriefing_SpeaksTheBriefing()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);

        await vm.ReadBriefingCommand.ExecuteAsync(null);

        Assert.Equal([vm.BriefingText], _speech.Spoken);
        Assert.False(vm.IsReading);
    }

    [Fact]
    public async Task SolvingTheBoard_RecordsTheScoreAndThePersonalBestAndEndsTheKeptGame()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        Assert.True(vm.IsPlaying);
        Assert.True(vm.ShowsReference);

        _time.Advance(TimeSpan.FromSeconds(40));
        await SolveAsync(vm);

        Assert.Equal(PuzzleStage.Finished, vm.Stage);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.True(score.IsCompleted);
        Assert.Equal(1, score.DifficultyLevel);
        Assert.Equal(CognitiveDimension.SpatialOrientation, score.CognitiveDimension);
        Assert.Equal(40, score.DurationSeconds, 3);
        Assert.True(vm.IsNewPersonalBest);
        Assert.False(vm.IsGuestResult);
        Assert.True(vm.ShowsSolvedPicture);
        Assert.False(string.IsNullOrEmpty(vm.PhotoFile));
        Assert.Null(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
        Assert.Contains(await _cards.GetVisibleCardsAsync(), c => c.CardType == ProactiveCardType.QuizInvitation);
    }

    [Fact]
    public async Task TheSolvedPicture_StaysVisibleUntilTheNextRoundStarts()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        Assert.False(vm.ShowsSolvedPicture);

        await SolveAsync(vm);
        var photo = vm.PhotoFile;

        Assert.True(vm.ShowsSolvedPicture);
        Assert.Equal(photo, vm.PhotoFile);

        await vm.NextRoundCommand.ExecuteAsync(null);

        Assert.False(vm.ShowsSolvedPicture);
    }

    [Fact]
    public async Task SelectingTwoPieces_SwapsThem()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        var first = vm.Pieces[0];
        var second = vm.Pieces[1];
        var (a, b) = (first.PieceIndex, second.PieceIndex);

        await vm.SelectPieceCommand.ExecuteAsync(first);
        Assert.True(first.IsSelected);
        await vm.SelectPieceCommand.ExecuteAsync(second);

        Assert.Equal(b, first.PieceIndex);
        Assert.Equal(a, second.PieceIndex);
        Assert.False(first.IsSelected);
        Assert.Null(vm.SelectedPiece);
        Assert.Equal("1 Züge", vm.MovesText);
    }

    [Fact]
    public async Task GuestRounds_AreNeverStored()
    {
        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);
        vm.StartCommand.Execute(null);

        _time.Advance(TimeSpan.FromSeconds(40));
        await SolveAsync(vm);

        Assert.Equal(PuzzleStage.Finished, vm.Stage);
        Assert.True(vm.IsGuestResult);
        Assert.False(vm.IsNewPersonalBest);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue, includeExcluded: true));
        Assert.Null(await _db.HighScores.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task SwitchingThePlayerMidGame_EndsTheMainUsersGameAndStartsAFreshOneForTheGuest()
    {
        await RecordStrongRoundsAsync(level: 2);
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        Assert.Equal("Stufe 3", vm.LevelText);

        await vm.PlayerBar.SwitchCommand.ExecuteAsync(null);
        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.True(vm.PlayerPicker.CanCancel);
        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        var abort = Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue));
        Assert.Equal(GameAbortTrigger.ProfileSwitched, abort.Trigger);
        Assert.Equal(3, abort.DifficultyLevel);
        Assert.Equal(PuzzleStage.Briefing, vm.Stage);
        Assert.Equal("Stufe 1", vm.LevelText);
        Assert.Equal("Gast", vm.PlayerBar.Name);
        var kept = await _db.GameSessions.GetAsync(QuizType.ImagePuzzle);
        Assert.Equal(PlayerKind.Guest, kept?.Player);
    }

    [Fact]
    public async Task CancellingTheSwitch_KeepsTheGameRunning()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);

        await vm.PlayerBar.SwitchCommand.ExecuteAsync(null);
        await vm.PlayerPicker.CancelCommand.ExecuteAsync(null);

        Assert.False(vm.PlayerPicker.IsVisible);
        Assert.True(vm.IsPlaying);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task ContinueLater_KeepsTheBoardForTheNextVisit()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        await MoveOnePieceHomeAsync(vm);
        _time.Advance(TimeSpan.FromSeconds(20));
        var board = vm.Pieces.Select(p => p.PieceIndex).ToList();

        await vm.ContinueLaterCommand.ExecuteAsync(null);

        Assert.Equal(1, _navigation.BackCount);
        var kept = await _db.GameSessions.GetAsync(QuizType.ImagePuzzle);
        Assert.NotNull(kept);
        Assert.Equal(20, kept.ElapsedSeconds, 3);

        var next = CreateViewModel();
        await StartAsMainUserAsync(next);
        Assert.Equal(board, next.Pieces.Select(p => p.PieceIndex).ToList());
        Assert.Equal("1 Züge", next.MovesText);
        Assert.Equal(kept.Id, (await _db.GameSessions.GetAsync(QuizType.ImagePuzzle))?.Id);
    }

    [Fact]
    public async Task ADamagedKeptGame_IsReplacedWithANotice()
    {
        await _db.GameSessions.SaveAsync(new GameSession
        {
            Id = Guid.NewGuid(),
            QuizType = QuizType.ImagePuzzle,
            Player = PlayerKind.MainUser,
            DifficultyLevel = 1,
            BoardState = "broken",
            PhotoSource = GameArt.BuiltInPuzzlePhotos[0],
            StartedAtUtc = Now.UtcDateTime,
            UpdatedAtUtc = Now.UtcDateTime
        });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.HasNotice);
        Assert.Equal(PuzzleStage.Briefing, vm.Stage);
        Assert.Equal(9, vm.Pieces.Count);
    }

    [Fact]
    public async Task AChosenLevel_ReplacesTheKeptGame()
    {
        var first = CreateViewModel();
        await StartAsMainUserAsync(first);

        var vm = CreateViewModel();
        vm.Initialize(4);
        await StartAsMainUserAsync(vm);

        Assert.Equal("Stufe 4", vm.LevelText);
        Assert.Equal(4, (await _db.GameSessions.GetAsync(QuizType.ImagePuzzle))?.DifficultyLevel);
    }

    [Fact]
    public async Task TheTimeLimit_EndsTheRoundAsUnfinished()
    {
        var vm = CreateViewModel();
        vm.Initialize(7);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        Assert.True(vm.HasTimeLimit);
        Assert.True(vm.AllowsRotation);
        Assert.False(vm.ShowsReference);

        _time.Advance(ImagePuzzleLevelCatalog.Get(7).TimeLimit!.Value + TimeSpan.FromSeconds(1));
        await WaitUntilAsync(() => vm.IsFinished && !vm.IsBusy);

        Assert.Equal(PuzzleStage.Finished, vm.Stage);
        Assert.Equal("Die Zeit ist um", vm.ResultTitle);
        Assert.False(vm.ShowsSolvedPicture);
        var score = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.False(score.IsCompleted);
        Assert.Equal(ImagePuzzleLevelCatalog.Get(7).TimeLimit!.Value.TotalSeconds, score.DurationSeconds, 3);
    }

    [Fact]
    public async Task Rotate_TurnsOnlyTheSelectedPiece()
    {
        var vm = CreateViewModel();
        vm.Initialize(5);
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        Assert.False(vm.RotateCommand.CanExecute(null));
        var piece = vm.Pieces[0];
        var turns = piece.QuarterTurns;

        await vm.SelectPieceCommand.ExecuteAsync(piece);
        Assert.True(vm.RotateCommand.CanExecute(null));
        await vm.RotateCommand.ExecuteAsync(null);

        Assert.Equal((turns + 1) % 4, piece.QuarterTurns);
    }

    [Theory]
    [InlineData("Zu schwer", AbortReason.TooHard)]
    [InlineData("Einfach beenden", null)]
    public async Task EndGame_RecordsTheAbortWithTheOptionalReason(string choice, AbortReason? reason)
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.Choice = choice;

        await vm.EndGameCommand.ExecuteAsync(null);

        var abort = Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue));
        Assert.Equal(GameAbortTrigger.EndedByUser, abort.Trigger);
        Assert.Equal(reason, abort.AbortReason);
        Assert.Equal(1, _navigation.BackCount);
        Assert.Null(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task EndGame_CanBeTakenBack()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.Choice = null;

        await vm.EndGameCommand.ExecuteAsync(null);

        Assert.True(vm.IsPlaying);
        Assert.Equal(0, _navigation.BackCount);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task NextRound_StartsTheAdaptiveLevelAfterAFinishedRound()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(40));
        await SolveAsync(vm);

        await vm.NextRoundCommand.ExecuteAsync(null);

        Assert.Equal(PuzzleStage.Briefing, vm.Stage);
        Assert.NotNull(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65, "1:05")]
    [InlineData(59.2, "1:00")]
    public void FormatClock_ShowsMinutesAndSeconds(double seconds, string expected)
    {
        Assert.Equal(expected, ImagePuzzleViewModel.FormatClock(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public async Task Leave_WhilePlaying_AsksWithTheOpenGameHint()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal((AppResources.GameLeaveTitle, AppResources.GameLeaveMessage, "Wirklich verlassen", "Zurück zum Spiel"), _dialogs.LastConfirm);
    }

    [Fact]
    public async Task Leave_BackToTheGame_StaysAndKeepsTheClockRunning()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _dialogs.ConfirmResult = false;

        await vm.LeaveCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.True(vm.IsPlaying);
        Assert.Equal(0, _navigation.BackCount);
        Assert.Equal(5, vm.Elapsed.TotalSeconds, 3);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Leave_Confirmed_KeepsTheOpenGameAndLeavesOnce()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        _time.Advance(TimeSpan.FromSeconds(12));

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
        var kept = await _db.GameSessions.GetAsync(QuizType.ImagePuzzle);
        Assert.NotNull(kept);
        Assert.Equal(12, kept.ElapsedSeconds, 3);
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task Leave_OnTheBriefing_LeavesWithoutAsking()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task Leave_OnTheResult_LeavesWithoutAsking()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        await SolveAsync(vm);
        Assert.True(vm.IsFinished);

        await vm.LeaveCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task ContinueLaterAndEndGame_DoNotAskTheBackButtonQuestion()
    {
        var vm = CreateViewModel();
        await StartAsMainUserAsync(vm);
        vm.StartCommand.Execute(null);
        await vm.ContinueLaterCommand.ExecuteAsync(null);

        var next = CreateViewModel();
        await StartAsMainUserAsync(next);
        next.StartCommand.Execute(null);
        _dialogs.Choice = "Einfach beenden";
        await next.EndGameCommand.ExecuteAsync(null);

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal(2, _navigation.BackCount);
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

    [Fact]
    public async Task AKeptGame_IsContinuedWithoutALevelChoice()
    {
        var first = CreateViewModel();
        await StartAsMainUserAsync(first);
        var keptId = (await _db.GameSessions.GetAsync(QuizType.ImagePuzzle))?.Id;
        Assert.NotNull(keptId);

        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.PlayerPicker.IsVisible);
        Assert.False(vm.PlayerPicker.IsLevelSelectorVisible);
        await vm.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
        Assert.Equal(keptId, (await _db.GameSessions.GetAsync(QuizType.ImagePuzzle))?.Id);
        Assert.Equal(PuzzleStage.Briefing, vm.Stage);
    }

    [Fact]
    public async Task AGuest_StartsOnTheChosenLevelWithoutWritingTheMainUsersScores()
    {
        var vm = CreateViewModel();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.PlayerPicker.IncreaseLevelCommand.Execute(null);

        vm.PlayerPicker.ChooseGuestCommand.Execute(null);
        await vm.PlayerPicker.SkipGuestAgeCommand.ExecuteAsync(null);

        Assert.Equal("Stufe 2", vm.LevelText);
        Assert.Equal("Gast", vm.PlayerBar.Name);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue, includeExcluded: true));
        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    private static async Task StartAsMainUserAsync(ImagePuzzleViewModel vm)
    {
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.PlayerPicker.ChooseMainUserCommand.ExecuteAsync(null);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        // The clock ends the round on a timer callback, which stores the result asynchronously.
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }
    }

    private static async Task SolveAsync(ImagePuzzleViewModel vm)
    {
        for (var target = 0; target < vm.Pieces.Count && vm.IsPlaying; target++)
        {
            var from = vm.Pieces.Single(p => p.PieceIndex == target).Slot;
            if (from != target)
            {
                await vm.MovePieceCommand.ExecuteAsync(new PuzzleMove(from, target));
            }
        }
    }

    private static async Task MoveOnePieceHomeAsync(ImagePuzzleViewModel vm)
    {
        var piece = vm.Pieces.First(p => !p.IsCorrect);
        var from = vm.Pieces.Single(p => p.PieceIndex == piece.Slot).Slot;
        await vm.MovePieceCommand.ExecuteAsync(new PuzzleMove(from, piece.Slot));
    }

    private async Task RecordStrongRoundsAsync(int level)
    {
        await _db.Scores.AddScoreAsync(QuizTestData.Score(Now.UtcDateTime.AddHours(-2), 90, level));
        await _db.Scores.AddScoreAsync(QuizTestData.Score(Now.UtcDateTime.AddHours(-1), 92, level));
    }

    [Fact]
    public async Task Briefing_IsNotReadAloudByItself_WhenAutomaticReadingIsOff()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria Huber", IsPrimaryUser = true });
        var vm = CreateViewModel();

        await StartAsMainUserAsync(vm);

        Assert.True(vm.IsBriefing);
        Assert.Empty(_speech.Spoken);

        await vm.ReadBriefingCommand.ExecuteAsync(null);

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

    private ImagePuzzleViewModel CreateViewModel()
    {
        var random = new FixedRandomProvider(0.3);
        var scoring = new ScoringEngine(_db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance);
        var adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, random, _time);
        var engine = new ImagePuzzleEngine(new PuzzlePhotoSource([], random, NullLogger<PuzzlePhotoSource>.Instance), random);
        return new ImagePuzzleViewModel(
            engine,
            adaptive,
            scoring,
            _db.GameSessions,
            new PlayerService(_db.People, NullLogger<PlayerService>.Instance),
            new FakeGameImageStore(),
            _speech,
            _settings,
            new QuizInvitationService(_cards, _db.Scores, _features, _time),
            _navigation,
            _dialogs,
            new InlineUiDispatcher(),
            _time,
            NullLogger<ImagePuzzleViewModel>.Instance);
    }
}
