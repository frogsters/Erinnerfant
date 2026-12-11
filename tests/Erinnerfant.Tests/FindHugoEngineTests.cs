using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Covers the level table, the board, the engine and the scoring of "Finde Hugo" (issue #28).</summary>
public class FindHugoEngineTests
{
    [Fact]
    public void Catalog_GrowsFromTwoByTwoToFiveByFive()
    {
        var levels = FindHugoLevelCatalog.Levels;

        Assert.Equal(20, levels.Count);
        Assert.Equal(Enumerable.Range(1, 20), levels.Select(l => l.Level));
        Assert.Equal((2, 2), (levels[0].Columns, levels[0].Rows));
        Assert.Equal((2, 3), (levels[1].Columns, levels[1].Rows));
        Assert.Equal((5, 5), (levels[^1].Columns, levels[^1].Rows));
        Assert.All(levels, l => Assert.True(l.Rows >= l.Columns && l.Columns is >= 2 and <= 5 && l.Rows <= 5));
        Assert.All(levels.Zip(levels.Skip(1)), pair => Assert.True(pair.Second.CardCount >= pair.First.CardCount));
        Assert.Contains(levels, l => l.CardCount == 9);
        Assert.Contains(levels, l => l.CardCount == 12);
        Assert.Contains(levels, l => l.CardCount == 16);
        Assert.Contains(levels, l => l.CardCount == 20);
        Assert.Equal(25, levels.Max(l => l.CardCount));
    }

    [Fact]
    public void Catalog_TurnsByHandWithoutTimeInLevelsOneToFiveAndByTimeFromLevelSix()
    {
        var levels = FindHugoLevelCatalog.Levels;

        Assert.Equal(5, FindHugoLevelCatalog.LastManualFlipLevel);
        Assert.All(levels.Take(5), l => Assert.True(l.IsManualFlip && l.PreviewTime is null && l.CardCount <= 9));
        Assert.All(levels.Skip(5), l => Assert.True(!l.IsManualFlip && l.PreviewTime > TimeSpan.Zero));
        Assert.All(levels, l => Assert.InRange(l.TargetCopies, 1, 3));
        Assert.Contains(levels.Skip(5), l => l.TargetCopies == 3);
    }

    [Fact]
    public void Catalog_RejectsUnknownLevelsAndIsInTheQuizCatalog()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FindHugoLevelCatalog.Get(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FindHugoLevelCatalog.Get(21));
        var definition = QuizCatalog.Get(QuizType.FindHugo);
        Assert.Equal(CognitiveDimension.ShortTermMemory, definition.Dimension);
        Assert.Equal(20, definition.GetMaxSelectableLevel(false));
    }

    [Theory]
    [InlineData(1, 4, 0)]
    [InlineData(5, 8, 3)]
    [InlineData(12, 12, 4)]
    [InlineData(20, 12, 0)]
    public void Board_ShowsTheTargetExactlyAsOftenAsTheLevelSays(int levelNumber, int people, int preferred)
    {
        var level = FindHugoLevelCatalog.Get(levelNumber);
        for (var seed = 0; seed < 30; seed++)
        {
            var board = FindHugoBoard.Create(level, people, preferred, seed * 7919);

            Assert.Equal(level.CardCount, board.CardCount);
            Assert.Equal(level.TargetCopies, Enumerable.Range(0, board.CardCount).Count(board.IsTarget));
            Assert.All(Enumerable.Range(0, board.CardCount), c => Assert.InRange(board.GetPersonAt(c), 0, people - 1));
            if (preferred > 0)
            {
                Assert.InRange(board.TargetPerson, 0, preferred - 1);
            }
        }
    }

    [Fact]
    public void Board_IsTheSameForTheSameSeed()
    {
        var level = FindHugoLevelCatalog.Get(17);
        var a = FindHugoBoard.Create(level, 12, 0, 4711);
        var b = FindHugoBoard.Create(level, 12, 0, 4711);

        Assert.Equal(a.SaveState(), b.SaveState());
    }

    [Fact]
    public void Board_SearchesOnlyAfterTurningAndCompletesWithEveryCopy()
    {
        var level = FindHugoLevelCatalog.Get(12);
        var board = FindHugoBoard.Create(level, 12, 0, 99);
        var target = Enumerable.Range(0, board.CardCount).First(board.IsTarget);
        var other = Enumerable.Range(0, board.CardCount).First(c => !board.IsTarget(c));

        Assert.Equal(FindHugoReveal.Ignored, board.Reveal(target));
        Assert.True(board.FlipFaceDown());
        Assert.False(board.FlipFaceDown());

        Assert.Equal(FindHugoReveal.Miss, board.Reveal(other));
        Assert.Equal(FindHugoReveal.Ignored, board.Reveal(other));
        Assert.Equal(FindHugoCardState.Missed, board.GetStateAt(other));
        Assert.Equal(FindHugoReveal.Hit, board.Reveal(target));
        Assert.False(board.IsComplete);
        foreach (var card in Enumerable.Range(0, board.CardCount).Where(c => board.IsTarget(c) && board.GetStateAt(c) == FindHugoCardState.Hidden))
        {
            Assert.Equal(FindHugoReveal.Hit, board.Reveal(card));
        }

        Assert.True(board.IsComplete);
        Assert.Equal((3, 1, 4), (board.Hits, board.Misses, board.Moves));
    }

    [Fact]
    public void Board_RestoresItsState()
    {
        var level = FindHugoLevelCatalog.Get(8);
        var board = FindHugoBoard.Create(level, 11, 0, 5);
        board.FlipFaceDown();
        board.Reveal(Enumerable.Range(0, board.CardCount).First(board.IsTarget));
        board.Reveal(Enumerable.Range(0, board.CardCount).First(c => !board.IsTarget(c)));

        var restored = FindHugoBoard.Restore(level, 11, board.SaveState());

        Assert.Equal(board.SaveState(), restored.SaveState());
        Assert.Equal(FindHugoPhase.Searching, restored.Phase);
        Assert.Equal((1, 1), (restored.Hits, restored.Misses));
    }

    [Theory]
    [InlineData("")]
    [InlineData("broken")]
    [InlineData("1;0;0;0,1,2,3;0000")]
    [InlineData("1;1;0;0,1,1,1;2000")]
    [InlineData("9;0;0;0,1,1,1;0000")]
    public void Board_RejectsDamagedStates(string state)
    {
        Assert.Throws<FormatException>(() => FindHugoBoard.Restore(FindHugoLevelCatalog.Get(1), 4, state.Replace("0,1,2,3", "0,1,2,3,4")));
    }

    [Fact]
    public async Task Engine_TakesContactPhotosFromThePoolAndSearchesARealContact()
    {
        var pool = new FakeUserPhotoPoolService();
        pool.Contacts.Add(new PoolPhoto("content://contacts/1", PoolPhotoKind.ContactPhoto, "Maria"));
        pool.Contacts.Add(new PoolPhoto("content://contacts/2", PoolPhotoKind.ContactPhoto, "Josef"));
        var engine = CreateEngine(pool, 0.42);

        var round = await engine.CreateRoundAsync(4);

        Assert.Equal(new ContactPhotoRequest(9), Assert.Single(pool.ContactRequests));
        Assert.Equal(9, round.People.Count);
        Assert.Equal(["Maria", "Josef"], round.People.Take(2).Select(p => p.DisplayName));
        Assert.All(round.People.Skip(2), p => Assert.Equal(PoolPhotoKind.ComicPortrait, p.Kind));
        Assert.Equal(PoolPhotoKind.ContactPhoto, round.Target.Kind);
        Assert.Equal(FindHugoPhase.Memorizing, round.Board.Phase);
    }

    [Fact]
    public async Task Engine_FillsWithComicPortraitsWithoutContactsAndSkipsDoubleNames()
    {
        var pool = new FakeUserPhotoPoolService();
        pool.Contacts.Add(new PoolPhoto("content://contacts/1", PoolPhotoKind.ContactPhoto, "Hugo"));
        var engine = CreateEngine(pool, 0.1);

        var round = await engine.CreateRoundAsync(20);

        Assert.Equal(round.People.Count, round.People.Select(p => p.DisplayName).Distinct(StringComparer.CurrentCultureIgnoreCase).Count());
        Assert.Equal(25, round.Board.CardCount);
        Assert.Equal(PoolPhotoKind.ContactPhoto, round.People[0].Kind);
    }

    [Fact]
    public async Task Engine_UsesTheComicPortraitsWhenThePoolOffersNobody()
    {
        var engine = new FindHugoEngine(new EmptyPool(), new FixedRandomProvider(0.5), NullLogger<FindHugoEngine>.Instance);

        var round = await engine.CreateRoundAsync(1);

        Assert.Equal(4, round.People.Count);
        Assert.All(round.People, p => Assert.Equal(PoolPhotoKind.ComicPortrait, p.Kind));
        Assert.Equal("Hugo", round.People[0].DisplayName);
    }

    [Fact]
    public async Task Engine_RestoresAKeptGameWithItsPeople()
    {
        var pool = new FakeUserPhotoPoolService();
        pool.Contacts.Add(new PoolPhoto("content://contacts/7", PoolPhotoKind.ContactPhoto, "Anna | Müller, Tochter"));
        var engine = CreateEngine(pool, 0.7);
        var round = await engine.CreateRoundAsync(9);
        round.Board.FlipFaceDown();
        round.Board.Reveal(Enumerable.Range(0, round.Board.CardCount).First(round.Board.IsTarget));
        var session = round.ToSession(Guid.NewGuid(), PlayerKind.MainUser, TimeSpan.FromSeconds(12), DateTime.UtcNow, DateTime.UtcNow);

        var restored = engine.Restore(session);

        Assert.Equal(QuizType.FindHugo, session.QuizType);
        Assert.Equal(1, session.Moves);
        Assert.Equal(round.People, restored.People);
        Assert.Equal(round.Board.SaveState(), restored.Board.SaveState());
        Assert.Equal(round.TargetName, restored.TargetName);
    }

    [Fact]
    public void Engine_RejectsDamagedOrForeignGames()
    {
        var engine = CreateEngine(new FakeUserPhotoPoolService(), 0.5);

        Assert.Throws<FormatException>(() => engine.Restore(new GameSession { QuizType = QuizType.ImagePuzzle, DifficultyLevel = 1 }));
        Assert.Throws<FormatException>(() => engine.Restore(new GameSession { QuizType = QuizType.FindHugo, DifficultyLevel = 1, BoardState = "x" }));
        Assert.Throws<FormatException>(() => engine.Restore(new GameSession { QuizType = QuizType.FindHugo, DifficultyLevel = 99 }));
    }

    [Fact]
    public void Scoring_RewardsPrecisionAndSpeed()
    {
        var level = FindHugoLevelCatalog.Get(12);

        var perfect = FindHugoScoring.Calculate(level, 3, 0, TimeSpan.FromSeconds(5));
        var slow = FindHugoScoring.Calculate(level, 3, 0, level.ReferenceTime * 4);
        var sloppy = FindHugoScoring.Calculate(level, 3, 3, TimeSpan.FromSeconds(5));
        var none = FindHugoScoring.Calculate(level, 0, 0, TimeSpan.FromSeconds(5));

        Assert.Equal(100, perfect.ScoreValue);
        Assert.Equal(1, perfect.Accuracy);
        Assert.Equal(85, slow.ScoreValue);
        Assert.Equal(60, sloppy.ScoreValue);
        Assert.Equal(0.5, sloppy.Accuracy);
        Assert.Equal(0, none.ScoreValue);
        Assert.Throws<ArgumentOutOfRangeException>(() => FindHugoScoring.Calculate(level, 4, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Briefing_ExplainsCopiesAndHowTheCardsTurn()
    {
        var manual = FindHugoBriefing.For(FindHugoLevelCatalog.Get(1), "Hugo");
        var timed = FindHugoBriefing.For(FindHugoLevelCatalog.Get(12), "Frieda");

        Assert.Contains("4 Karten", manual, StringComparison.Ordinal);
        Assert.Contains("Hugo", manual, StringComparison.Ordinal);
        Assert.Contains("Karten umdrehen", manual, StringComparison.Ordinal);
        Assert.Contains("Frieda ist 3-mal dabei", timed, StringComparison.Ordinal);
        Assert.Contains("14 Sekunden", timed, StringComparison.Ordinal);
    }

    private static FindHugoEngine CreateEngine(IUserPhotoPoolService pool, double random) =>
        new(pool, new FixedRandomProvider(random), NullLogger<FindHugoEngine>.Instance);

    private sealed class EmptyPool : IUserPhotoPoolService
    {
        public Task<IReadOnlyList<PoolPhoto>> GetOwnPhotosAsync(OwnPhotoRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PoolPhoto>>([]);

        public Task<IReadOnlyList<PoolPhoto>> GetContactPhotosAsync(ContactPhotoRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PoolPhoto>>([]);
    }
}
