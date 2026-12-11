using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

public sealed class QuizRepositoryTests : IAsyncDisposable
{
    private static readonly DateTime Noon = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);
    private readonly TestDatabase _db = new();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Scores_KeepTheMandatorySchemaAndSkipExcludedOnesByDefault()
    {
        var counted = Score(Noon, 80, level: 3);
        var excluded = Score(Noon.AddMinutes(5), 20, level: 3);
        excluded.IsExcludedFromScoring = true;
        await _db.Scores.AddScoreAsync(counted);
        await _db.Scores.AddScoreAsync(excluded);

        var stored = Assert.Single(await _db.Scores.GetScoresAsync(Noon.AddHours(-1)));
        Assert.Equal(counted.Id, stored.Id);
        Assert.Equal(80, stored.ScoreValue);
        Assert.Equal(CognitiveDimension.SpatialOrientation, stored.CognitiveDimension);
        Assert.Equal(ScoreSourceType.Quiz, stored.SourceType);
        Assert.Equal(QuizType.ImagePuzzle, stored.QuizType);
        Assert.Equal(3, stored.DifficultyLevel);
        Assert.Equal(Noon, stored.RecordedAtUtc);
        Assert.Equal(13, stored.LocalHourOfDay);
        Assert.Equal(2, (await _db.Scores.GetScoresAsync(Noon.AddHours(-1), includeExcluded: true)).Count);
    }

    [Fact]
    public async Task SetScoreExcluded_IsASoftFlagThatKeepsTheEntry()
    {
        var entry = Score(Noon, 70, level: 1);
        await _db.Scores.AddScoreAsync(entry);

        Assert.True(await _db.Scores.SetScoreExcludedAsync(entry.Id, isExcluded: true));
        Assert.False(await _db.Scores.SetScoreExcludedAsync(Guid.NewGuid(), isExcluded: true));

        Assert.Empty(await _db.Scores.GetLatestScoresAsync(QuizType.ImagePuzzle, 10));
        Assert.True(Assert.Single(await _db.Scores.GetScoresAsync(Noon.AddDays(-1), includeExcluded: true)).IsExcludedFromScoring);
    }

    [Fact]
    public async Task LatestScores_AreNewestFirstAndOnlyOfTheGame()
    {
        await _db.Scores.AddScoreAsync(Score(Noon, 50, level: 1));
        await _db.Scores.AddScoreAsync(Score(Noon.AddMinutes(10), 60, level: 2));
        await _db.Scores.AddScoreAsync(Score(Noon.AddMinutes(20), 70, level: 3));
        var other = Score(Noon.AddMinutes(30), 99, level: 1);
        other.QuizType = QuizType.None;
        other.SourceType = ScoreSourceType.CallRecall;
        await _db.Scores.AddScoreAsync(other);

        var latest = await _db.Scores.GetLatestScoresAsync(QuizType.ImagePuzzle, 2);

        Assert.Equal(new[] { 70d, 60d }, latest.Select(s => s.ScoreValue));
        Assert.Equal(4, (await _db.Scores.GetScoresAsync(Noon.AddDays(-1))).Count);
        Assert.Equal(3, (await _db.Scores.GetScoresAsync(Noon.AddDays(-1), QuizType.ImagePuzzle)).Count);
    }

    [Fact]
    public async Task Aborts_KeepTheOptionalReasonAndTheTrigger()
    {
        await _db.Scores.AddAbortAsync(new GameAbortEntry
        {
            Id = Guid.NewGuid(),
            QuizType = QuizType.ImagePuzzle,
            RecordedAtUtc = Noon,
            LocalHourOfDay = 13,
            DifficultyLevel = 5,
            AbortReason = AbortReason.TooHard,
            Trigger = GameAbortTrigger.EndedByUser
        });
        await _db.Scores.AddAbortAsync(new GameAbortEntry
        {
            Id = Guid.NewGuid(),
            QuizType = QuizType.ImagePuzzle,
            RecordedAtUtc = Noon.AddMinutes(1),
            LocalHourOfDay = 13,
            DifficultyLevel = 5,
            Trigger = GameAbortTrigger.ProfileSwitched
        });

        var aborts = await _db.Scores.GetAbortsAsync(Noon.AddHours(-1), QuizType.ImagePuzzle);

        Assert.Equal(new AbortReason?[] { AbortReason.TooHard, null }, aborts.Select(a => a.AbortReason));
        Assert.Equal(GameAbortTrigger.ProfileSwitched, aborts[1].Trigger);
    }

    [Fact]
    public async Task HighScores_AreKeptPerGame()
    {
        Assert.Null(await _db.HighScores.GetAsync(QuizType.ImagePuzzle));

        await _db.HighScores.SaveAsync(new QuizHighScore { QuizType = QuizType.ImagePuzzle, BestScore = 72, DifficultyLevel = 2, AchievedAtUtc = Noon });
        await _db.HighScores.SaveAsync(new QuizHighScore { QuizType = QuizType.ImagePuzzle, BestScore = 88, DifficultyLevel = 4, AchievedAtUtc = Noon });

        var best = await _db.HighScores.GetAsync(QuizType.ImagePuzzle);
        Assert.Equal(88, best?.BestScore);
        Assert.Equal(4, best?.DifficultyLevel);
    }

    [Fact]
    public async Task GameSessions_KeepOnlyOneGamePerQuizType()
    {
        var first = Session(Noon);
        var second = Session(Noon.AddMinutes(3));
        await _db.GameSessions.SaveAsync(first);
        await _db.GameSessions.SaveAsync(second);

        Assert.Equal(second.Id, (await _db.GameSessions.GetAsync(QuizType.ImagePuzzle))?.Id);
        Assert.Equal(second.Id, (await _db.GameSessions.GetLatestAsync())?.Id);

        second.Moves = 9;
        await _db.GameSessions.SaveAsync(second);
        Assert.Equal(9, (await _db.GameSessions.GetLatestAsync())?.Moves);

        await _db.GameSessions.DeleteAsync(second.Id);
        Assert.Null(await _db.GameSessions.GetLatestAsync());
    }

    [Fact]
    public async Task QuizControls_DefaultToAdaptiveAndKeepTheAdminsChoice()
    {
        var initial = await _db.QuizControls.GetAsync(QuizType.ImagePuzzle);
        Assert.False(initial.IsAdaptationPaused);
        Assert.Null(initial.ManualLevel);

        await _db.QuizControls.SaveAsync(new QuizControl { QuizType = QuizType.ImagePuzzle, IsAdaptationPaused = true, ManualLevel = 4 });

        var stored = await _db.QuizControls.GetAsync(QuizType.ImagePuzzle);
        Assert.True(stored.IsAdaptationPaused);
        Assert.Equal(4, stored.ManualLevel);
    }

    [Fact]
    public async Task OpeningADatabaseOfVersion17_KeepsItsDataAndAddsTheQuizTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v17-{Guid.NewGuid():N}.db3");
        var cardId = Guid.NewGuid();
        try
        {
            // The 1.7 schema without the quiz tables of #27.
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.CreateTablesAsync(CreateFlags.None, typeof(Person), typeof(Event), typeof(ProactiveCard), typeof(SocialContact));
            await legacy.InsertAsync(new ProactiveCard { Id = cardId, Title = "Mama anrufen", CreatedAtUtc = Noon, UpdatedAtUtc = Noon });
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                Assert.Equal("Mama anrufen", (await new CardRepository(provider).GetAsync(cardId))?.Title);

                var scores = new ScoreRepository(provider);
                await scores.AddScoreAsync(Score(Noon, 90, level: 1));
                Assert.Single(await scores.GetScoresAsync(Noon.AddDays(-1)));
                await new GameSessionRepository(provider).SaveAsync(Session(Noon));
                Assert.NotNull(await new GameSessionRepository(provider).GetLatestAsync());
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static ScoreEntry Score(DateTime atUtc, double value, int level) => new()
    {
        Id = Guid.NewGuid(),
        ScoreValue = value,
        CognitiveDimension = CognitiveDimension.SpatialOrientation,
        SourceType = ScoreSourceType.Quiz,
        QuizType = QuizType.ImagePuzzle,
        DifficultyLevel = level,
        RecordedAtUtc = atUtc,
        LocalHourOfDay = 13,
        Accuracy = 1,
        IsCompleted = true
    };

    private static GameSession Session(DateTime atUtc) => new()
    {
        Id = Guid.NewGuid(),
        QuizType = QuizType.ImagePuzzle,
        DifficultyLevel = 2,
        Seed = 17,
        BoardState = "0:0",
        StartedAtUtc = atUtc,
        UpdatedAtUtc = atUtc
    };
}
