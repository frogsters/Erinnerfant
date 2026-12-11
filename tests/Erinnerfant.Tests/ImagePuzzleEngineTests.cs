using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class ImagePuzzleEngineTests
{
    private readonly FakeDataPoolService _dataPool = new();

    [Fact]
    public async Task PhotoSource_PicksARandomActiveContactPhoto()
    {
        _dataPool.Contacts.Add(Contact("Anna", "content://photos/anna"));
        _dataPool.Contacts.Add(Contact("Bert", photo: null));
        _dataPool.Contacts.Add(Contact("Clara", "content://photos/clara"));
        _dataPool.Contacts.Add(Contact("Old", "content://photos/old", isActive: false));

        var first = await Source(0.1).PickAsync();
        var last = await Source(0.99).PickAsync();

        Assert.Equal(new PuzzlePhoto("content://photos/anna", PuzzlePhotoKind.ContactPhoto), first);
        Assert.Equal(new PuzzlePhoto("content://photos/clara", PuzzlePhotoKind.ContactPhoto), last);
    }

    [Fact]
    public async Task PhotoSource_UsesABuiltInPhotoWithoutContactPhotos()
    {
        _dataPool.Contacts.Add(Contact("Bert", photo: null));

        var photo = await Source(0.5).PickAsync();

        Assert.Equal(PuzzlePhotoKind.BuiltIn, photo.Kind);
        Assert.Equal(GameArt.BuiltInPuzzlePhotos[1], photo.Source);
    }

    [Fact]
    public async Task PhotoSource_UsesABuiltInPhotoWhenTheDataPoolFails()
    {
        _dataPool.Failure = new InvalidOperationException("broken");

        Assert.Equal(PuzzlePhotoKind.BuiltIn, (await Source(0).PickAsync()).Kind);
    }

    [Theory]
    [InlineData(0, "games/puzzle_garden.jpg")]
    [InlineData(0.4, "games/puzzle_lake.jpg")]
    [InlineData(0.999, "games/puzzle_market.jpg")]
    [InlineData(1, "games/puzzle_market.jpg")]
    public void BuiltInPhoto_CoversEveryBundledPhoto(double random, string expected)
    {
        Assert.Equal(expected, GameArt.PickBuiltInPhoto(random).Source);
    }

    [Fact]
    public void GameArt_IsBundledWithTheApp()
    {
        var raw = Path.Combine(RepositoryRoot(), "Resources", "Raw");
        var assets = GameArt.BuiltInPuzzlePhotos.Concat([GameArt.ImagePuzzleTile, GameArt.SurpriseTile, GameArt.MenuBackground, GameArt.WoodTableBackground]);

        Assert.All(assets, asset => Assert.True(File.Exists(Path.Combine(raw, asset)), asset));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(9)]
    public async Task CreateRound_UsesTheFixedLevelAndAPhotoOfTheDataPool(int level)
    {
        _dataPool.Contacts.Add(Contact("Anna", "content://photos/anna"));
        var engine = new ImagePuzzleEngine(Source(0.25), new FixedRandomProvider(0.25));

        var round = await engine.CreateRoundAsync(level);

        Assert.Same(ImagePuzzleLevelCatalog.Get(level), round.Level);
        Assert.Equal(round.Level.PieceCount, round.Board.PieceCount);
        Assert.Equal(round.Level.RotatesPieces, round.Board.AllowsRotation);
        Assert.Equal((int)(0.25 * int.MaxValue), round.Seed);
        Assert.Equal(ImagePuzzleBoard.CreateShuffled(round.Level.GridSize, round.Level.RotatesPieces, round.Seed).SaveState(), round.Board.SaveState());
        Assert.Equal(PuzzlePhotoKind.ContactPhoto, round.Photo.Kind);
    }

    [Fact]
    public async Task KeptGame_IsRestoredExactly()
    {
        var engine = new ImagePuzzleEngine(Source(0.5), new FixedRandomProvider(0.7));
        var round = await engine.CreateRoundAsync(6);
        round.Board.Move(0, 1);
        round.Board.Rotate(2);
        var started = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);

        var session = round.ToSession(Guid.NewGuid(), PlayerKind.MainUser, TimeSpan.FromSeconds(42), started, started.AddMinutes(1));
        var restored = engine.Restore(session);

        Assert.Equal(QuizType.ImagePuzzle, session.QuizType);
        Assert.Equal(6, session.DifficultyLevel);
        Assert.Equal(42, session.ElapsedSeconds);
        Assert.Equal(2, session.Moves);
        Assert.Equal(round.Level, restored.Level);
        Assert.Equal(round.Seed, restored.Seed);
        Assert.Equal(round.Photo, restored.Photo);
        Assert.Equal(round.Board.SaveState(), restored.Board.SaveState());
        Assert.Equal(2, restored.Board.Moves);
    }

    [Fact]
    public void KeptGame_WithoutPhotoFallsBackToABuiltInPhoto()
    {
        var engine = new ImagePuzzleEngine(Source(0.5), new FixedRandomProvider(0.5));
        var board = ImagePuzzleBoard.CreateShuffled(3, false, 1);

        var restored = engine.Restore(new GameSession { QuizType = QuizType.ImagePuzzle, DifficultyLevel = 3, BoardState = board.SaveState() });

        Assert.Equal(PuzzlePhotoKind.BuiltIn, restored.Photo.Kind);
    }

    [Theory]
    [InlineData(QuizType.None, 3)]
    [InlineData(QuizType.ImagePuzzle, 0)]
    [InlineData(QuizType.ImagePuzzle, 13)]
    public void KeptGame_OfAnotherGameOrLevelIsRejected(QuizType quizType, int level)
    {
        var engine = new ImagePuzzleEngine(Source(0.5), new FixedRandomProvider(0.5));

        Assert.Throws<FormatException>(() => engine.Restore(new GameSession { QuizType = quizType, DifficultyLevel = level, BoardState = "x" }));
    }

    [Fact]
    public void KeptGame_WithADamagedBoardIsRejected()
    {
        var engine = new ImagePuzzleEngine(Source(0.5), new FixedRandomProvider(0.5));

        Assert.Throws<FormatException>(() => engine.Restore(new GameSession { QuizType = QuizType.ImagePuzzle, DifficultyLevel = 8, BoardState = "1|0:0" }));
    }

    [Fact]
    public void Briefing_HasTwoToThreeSentencesForEveryLevel()
    {
        foreach (var level in ImagePuzzleLevelCatalog.Levels)
        {
            var briefing = ImagePuzzleBriefing.For(level);
            var sentences = briefing.Split(['.', '!'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            Assert.InRange(sentences.Length, 2, 3);
            Assert.Contains(level.PieceCount.ToString(System.Globalization.CultureInfo.InvariantCulture), briefing, StringComparison.Ordinal);
            Assert.Equal(level.ShowsHelperGrid, briefing.Contains("grüner Rahmen", StringComparison.Ordinal));
            Assert.Equal(level.RotatesPieces, briefing.Contains("Drehen", StringComparison.Ordinal));
            Assert.Equal(!level.HasTimeLimit, briefing.Contains("kein Zeitlimit", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(180, "3 Minuten")]
    [InlineData(200, "3 Minuten und 20 Sekunden")]
    [InlineData(45, "45 Sekunden")]
    public void Briefing_SaysTheTimeLimitInWords(int seconds, string expected)
    {
        Assert.Equal(expected, ImagePuzzleBriefing.FormatDuration(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void QuizCatalog_KnowsThePicturePuzzleAsSpatialOrientation()
    {
        var definition = Assert.Single(QuizCatalog.All);

        Assert.Equal(QuizType.ImagePuzzle, definition.QuizType);
        Assert.Equal(CognitiveDimension.SpatialOrientation, definition.Dimension);
        Assert.Equal(10, definition.GetMaxSelectableLevel(false));
        Assert.Equal(ImagePuzzleLevelCatalog.MaxLevel, definition.GetMaxSelectableLevel(true));
        Assert.Throws<ArgumentOutOfRangeException>(() => QuizCatalog.Get(QuizType.None));
    }

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found.");
    }

    private PuzzlePhotoSource Source(double random) =>
        new(_dataPool, new FixedRandomProvider(random), NullLogger<PuzzlePhotoSource>.Instance);

    private static DataPoolContact Contact(string name, string? photo, bool isActive = true) =>
        new(Guid.NewGuid(), name, null, Models.ContactImportance.Unmarked, isActive, null, photo);
}
