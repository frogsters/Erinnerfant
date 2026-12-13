using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class GamesViewModelTests : IAsyncDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now, QuizTestData.Vienna);
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeSystemAccessibilityService _accessibility = new();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Load_ShowsAnIllustratedTilePerGameWithLevelAndPersonalBest()
    {
        await _db.HighScores.SaveAsync(new QuizHighScore { QuizType = QuizType.ImagePuzzle, BestScore = 87.4, DifficultyLevel = 2, AchievedAtUtc = Now.UtcDateTime });
        var vm = CreateGames();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Bilder-Puzzle", "Finde Hugo", "Durchgerüttelt", "Startampel", "Klangfolge", "Blitzschnell", "Malstunde"], vm.Tiles.Select(t => t.Title));
        Assert.Equal("/cache/" + GameArt.DiceQuizTile, vm.Tiles[2].ImageFile);
        Assert.Equal("/cache/" + GameArt.FindHugoTile, vm.Tiles[1].ImageFile);
        var tile = vm.Tiles[0];
        Assert.Equal("Bilder-Puzzle", tile.Title);
        Assert.Equal("/cache/" + GameArt.ImagePuzzleTile, tile.ImageFile);
        Assert.Equal("Deine Stufe: 1", tile.LevelText);
        Assert.Equal("Bestleistung: 87 Punkte auf Stufe 2", tile.PersonalBestText);
        Assert.Equal("/cache/" + GameArt.MenuBackground, vm.BackgroundFile);
        Assert.Equal("/cache/" + GameArt.SurpriseTile, vm.SurpriseImageFile);
    }

    [Fact]
    public void Tiles_FillTwoColumnsRowByRow()
    {
        var vm = CreateGames();

        Assert.Equal(2, GamesViewModel.DefaultTileColumns);
        Assert.Equal([(0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0)], vm.Tiles.Select(t => (t.GridRow, t.GridColumn)));
    }

    [Fact]
    public async Task Play_OpensThePuzzleAtTheAdaptiveLevel()
    {
        var vm = CreateGames();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Tiles[0].PlayCommand.ExecuteAsync(null);

        var (route, parameters) = Assert.Single(_navigation.Pushed);
        Assert.Equal(Routes.ImagePuzzle, route);
        Assert.Empty(parameters!);
    }

    [Fact]
    public void Tile_OffersNoSeparateLevelChoice()
    {
        var vm = CreateGames();

        // The level is chosen on the "Wer spielt?" screen after "Spielen" (issue #56), not on the tile.
        Assert.All(vm.Tiles, tile => Assert.Null(typeof(GameTileViewModel).GetProperty("ChooseLevelCommand")));
        Assert.Equal(["PlayCommand"], typeof(GameTileViewModel).GetProperties().Where(p => p.Name.EndsWith("Command", StringComparison.Ordinal)).Select(p => p.Name));
        Assert.Null(typeof(GamesViewModel).GetProperty("ChooseLevelCommand"));
    }

    [Fact]
    public async Task Play_NeverPassesALevelBecauseThePlayerPickerAsks()
    {
        var vm = CreateGames();
        await vm.LoadCommand.ExecuteAsync(null);

        foreach (var tile in vm.Tiles)
        {
            await tile.PlayCommand.ExecuteAsync(null);
        }

        Assert.Equal(vm.Tiles.Count, _navigation.Pushed.Count);
        Assert.All(_navigation.Pushed, pushed => Assert.Empty(pushed.Parameters!));
        Assert.Empty(_dialogs.LastOptions);
    }

    [Fact]
    public async Task Surprise_OpensAGame()
    {
        var vm = CreateGames();

        await vm.SurpriseCommand.ExecuteAsync(null);

        Assert.Contains(Assert.Single(_navigation.Pushed).Route, new[] { Routes.ImagePuzzle, Routes.FindHugo, Routes.DiceQuiz, Routes.Stroop, Routes.SimonSays, Routes.ReactionTest, Routes.Drawing });
    }

    [Fact]
    public async Task AKeptGame_CanBeContinued()
    {
        await KeepGameAsync();
        var vm = CreateGames();
        _dialogs.Choice = "Weiterspielen";

        await vm.Tiles[0].PlayCommand.ExecuteAsync(null);

        Assert.Empty(Assert.Single(_navigation.Pushed).Parameters!);
        Assert.NotNull(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task AKeptGame_EndsAsAnAbortWhenANewOneIsStarted()
    {
        await KeepGameAsync();
        var vm = CreateGames();
        _dialogs.Choice = "Neu beginnen";

        await vm.Tiles[0].PlayCommand.ExecuteAsync(null);

        Assert.Single(_navigation.Pushed);
        Assert.Null(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
        Assert.Equal(GameAbortTrigger.EndedByUser, Assert.Single(await _db.Scores.GetAbortsAsync(DateTime.MinValue)).Trigger);
    }

    [Fact]
    public async Task AKeptGame_StaysWhenTheQuestionIsCancelled()
    {
        await KeepGameAsync();
        var vm = CreateGames();
        _dialogs.Choice = null;

        await vm.Tiles[0].PlayCommand.ExecuteAsync(null);

        Assert.Empty(_navigation.Pushed);
        Assert.NotNull(await _db.GameSessions.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task OpenGameCard_ShowsTheKeptGameAndContinuesIt()
    {
        var session = await KeepGameAsync();
        var card = CreateCard();

        await card.LoadCommand.ExecuteAsync(null);
        await card.ContinueCommand.ExecuteAsync(null);

        Assert.True(card.HasOpenGame);
        var board = ImagePuzzleBoard.Restore(3, false, session.BoardState, session.Moves);
        Assert.Equal($"Bilder-Puzzle, Stufe 1: {board.CorrectCount} von 9 Teilen liegen schon richtig.", card.Text);
        Assert.Equal([Routes.GamesImagePuzzle], _navigation.Visited);
    }

    [Fact]
    public async Task OpenGameCard_IsHiddenWithoutAKeptGameOrWithTheGamesOff()
    {
        var card = CreateCard();
        await card.LoadCommand.ExecuteAsync(null);
        Assert.False(card.HasOpenGame);

        await KeepGameAsync();
        _features.Disabled.Add(FeatureNames.Games);
        await card.LoadCommand.ExecuteAsync(null);
        Assert.False(card.HasOpenGame);
    }

    private async Task<GameSession> KeepGameAsync()
    {
        var round = await CreateEngine().CreateRoundAsync(1);
        var session = round.ToSession(Guid.NewGuid(), PlayerKind.MainUser, TimeSpan.FromSeconds(30), Now.UtcDateTime, Now.UtcDateTime);
        await _db.GameSessions.SaveAsync(session);
        return session;
    }

    private static ImagePuzzleEngine CreateEngine()
    {
        var random = new FixedRandomProvider(0.6);
        return new ImagePuzzleEngine(new PuzzlePhotoSource([], random, NullLogger<PuzzlePhotoSource>.Instance), random);
    }

    [Fact]
    public async Task OpenGameCard_ShowsAKeptFindHugoGameAndContinuesIt()
    {
        var round = await CreateFindHugoEngine().CreateRoundAsync(12);
        round.Board.FlipFaceDown();
        round.Board.Reveal(Enumerable.Range(0, round.Board.CardCount).First(round.Board.IsTarget));
        await _db.GameSessions.SaveAsync(round.ToSession(Guid.NewGuid(), PlayerKind.MainUser, TimeSpan.FromSeconds(5), Now.UtcDateTime, Now.UtcDateTime));
        var card = CreateCard();

        await card.LoadCommand.ExecuteAsync(null);
        await card.ContinueCommand.ExecuteAsync(null);

        Assert.True(card.HasOpenGame);
        Assert.Equal("Finde Hugo, Stufe 12: 1 von 3 Karten gefunden.", card.Text);
        Assert.Equal([Routes.GamesFindHugo], _navigation.Visited);
    }

    [Fact]
    public async Task PlayFindHugo_OpensItsPage()
    {
        var vm = CreateGames();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Tiles[1].PlayCommand.ExecuteAsync(null);

        Assert.Equal(Routes.FindHugo, Assert.Single(_navigation.Pushed).Route);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 2)]
    [InlineData(TextScale.Small, 2)]
    [InlineData(TextScale.Normal, 2)]
    [InlineData(TextScale.Large, 1)]
    [InlineData(TextScale.ExtraLarge, 1)]
    public void Tiles_FollowTheColumnCountOfTheTextSize(TextScale scale, int columns)
    {
        _settings.Save(new AppSettings { TextScale = scale });
        var vm = CreateGames();

        Assert.Equal(columns, vm.TileColumns);
        Assert.Equal(columns == 2 ? 4 : 7, vm.TileRows);
        Assert.Equal(Enumerable.Range(0, vm.Tiles.Count).Select(i => (i / columns, i % columns)), vm.Tiles.Select(t => (t.GridRow, t.GridColumn)));
        Assert.All(vm.Tiles, t => Assert.Equal(columns == 1, t.IsWide));
        Assert.All(vm.Tiles, t => Assert.Equal(columns != 1, t.IsCompact));
    }

    [Fact]
    public void Tiles_RearrangeLiveWhenTheTextSizeChanges()
    {
        var vm = CreateGames();
        vm.Activate();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        vm.Tiles[2].PropertyChanged += (_, e) => changed.Add("tile:" + e.PropertyName);

        _settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });

        Assert.Equal(1, vm.TileColumns);
        Assert.Equal(7, vm.TileRows);
        Assert.Equal([(0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (5, 0), (6, 0)], vm.Tiles.Select(t => (t.GridRow, t.GridColumn)));
        Assert.Contains(nameof(GamesViewModel.TileColumns), changed);
        Assert.Contains(nameof(GamesViewModel.TileRows), changed);
        Assert.Contains("tile:" + nameof(GameTileViewModel.GridRow), changed);
        Assert.Contains("tile:" + nameof(GameTileViewModel.IsWide), changed);

        _settings.Save(new AppSettings { TextScale = TextScale.Small });

        Assert.Equal(2, vm.TileColumns);
        Assert.Equal([(0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0)], vm.Tiles.Select(t => (t.GridRow, t.GridColumn)));
        Assert.All(vm.Tiles, t => Assert.True(t.IsCompact));
    }

    [Fact]
    public void Tiles_FollowTheTextSizeOnAppearingButNotAfterLeaving()
    {
        var vm = CreateGames();
        _settings.Save(new AppSettings { TextScale = TextScale.Large });
        vm.Activate();
        Assert.Equal(1, vm.TileColumns);

        vm.Deactivate();
        _settings.Save(new AppSettings { TextScale = TextScale.Normal });
        Assert.Equal(1, vm.TileColumns);

        vm.Activate();
        Assert.Equal(2, vm.TileColumns);
    }

    [Fact]
    public void Decorations_ShowTheMenuBackgroundInTheNormalView()
    {
        var vm = CreateGames();

        Assert.True(vm.ShowDecorations);
    }

    [Theory]
    [InlineData(true, ContrastMode.Normal)]
    [InlineData(false, ContrastMode.High)]
    public void Decorations_HideTheMenuBackgroundInTheSimpleViewAndWithHighContrast(bool simpleView, ContrastMode contrast)
    {
        _settings.Save(new AppSettings { SimpleView = simpleView, Contrast = contrast });

        var vm = CreateGames();

        Assert.False(vm.ShowDecorations);
    }

    [Fact]
    public void Decorations_HideTheMenuBackgroundWithSystemHighContrast()
    {
        _settings.Save(new AppSettings { Contrast = ContrastMode.System });
        _accessibility.Current = new SystemAccessibilityState(IsHighContrastEnabled: true);

        var vm = CreateGames();

        Assert.False(vm.ShowDecorations);
    }

    [Fact]
    public void Decorations_FollowTheDisplayModeLiveWhileTheMenuIsShown()
    {
        var vm = CreateGames();
        var changes = new List<bool>();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GamesViewModel.ShowDecorations))
            {
                changes.Add(vm.ShowDecorations);
            }
        };
        vm.Activate();

        _settings.Save(_settings.Current with { SimpleView = true });
        Assert.False(vm.ShowDecorations);

        _settings.Save(_settings.Current with { SimpleView = false });
        Assert.True(vm.ShowDecorations);
        Assert.Equal([false, true], changes);

        vm.Deactivate();
        _settings.Save(_settings.Current with { SimpleView = true });
        Assert.True(vm.ShowDecorations);

        vm.Activate();
        Assert.False(vm.ShowDecorations);
    }

    private OpenGameCardViewModel CreateCard() =>
        new(_db.GameSessions, CreateEngine(), CreateFindHugoEngine(), _features, _navigation, NullLogger<OpenGameCardViewModel>.Instance);

    private static FindHugoEngine CreateFindHugoEngine() =>
        new(new FakeUserPhotoPoolService(), new FixedRandomProvider(0.6), NullLogger<FindHugoEngine>.Instance);

    private GamesViewModel CreateGames() => new(
        new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time),
        new ScoringEngine(_db.Scores, _db.HighScores, new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time), _time, NullLogger<ScoringEngine>.Instance),
        _db.GameSessions,
        new FakeGameImageStore(),
        _navigation,
        _dialogs,
        _settings,
        new InlineUiDispatcher(),
        _accessibility,
        NullLogger<GamesViewModel>.Instance);
}
