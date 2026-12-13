using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ScoringEngineTests : IAsyncDisposable
{
    // 15:30 in Vienna (UTC+1) on a winter afternoon.
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 14, 30, 0, TimeSpan.Zero);
    private readonly TestDatabase _db = new();
    private readonly ScoringEngine _engine;

    public ScoringEngineTests()
    {
        var time = new FixedTimeProvider(Now, QuizTestData.Vienna);
        var adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), time);
        _engine = new ScoringEngine(_db.Scores, _db.HighScores, adaptive, time, NullLogger<ScoringEngine>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task MainUserRound_IsStoredInTheMandatorySchema()
    {
        var outcome = await _engine.RecordRoundAsync(Round(PlayerKind.MainUser, 87.5, level: 4, seconds: 75, moves: 12));

        var entry = Assert.Single(await _db.Scores.GetScoresAsync(Now.UtcDateTime.AddDays(-1)));
        Assert.Equal(87.5, entry.ScoreValue);
        Assert.Equal(CognitiveDimension.SpatialOrientation, entry.CognitiveDimension);
        Assert.Equal(ScoreSourceType.Quiz, entry.SourceType);
        Assert.Equal(QuizType.ImagePuzzle, entry.QuizType);
        Assert.Equal(4, entry.DifficultyLevel);
        Assert.Equal(Now.UtcDateTime, entry.RecordedAtUtc);
        Assert.Equal(15, entry.LocalHourOfDay);
        Assert.Equal(75, entry.DurationSeconds);
        Assert.Equal(12, entry.Moves);
        Assert.Equal(1, entry.Accuracy);
        Assert.True(entry.IsCompleted);
        Assert.False(entry.IsExcludedFromScoring);
        Assert.True(outcome.IsRecorded);
        Assert.True(outcome.IsNewPersonalBest);
    }

    [Fact]
    public async Task GuestRound_IsNeverStoredNorAPersonalBest()
    {
        var outcome = await _engine.RecordRoundAsync(Round(PlayerKind.Guest, 99, level: 1));

        Assert.Equal(99, outcome.ScoreValue);
        Assert.False(outcome.IsRecorded);
        Assert.False(outcome.IsNewPersonalBest);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue, includeExcluded: true));
        Assert.Null(await _db.HighScores.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task ImplausiblyFastRound_IsKeptButExcludedAndNoPersonalBest()
    {
        var outcome = await _engine.RecordRoundAsync(Round(PlayerKind.MainUser, 100, level: 2, seconds: 1));

        var entry = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue, includeExcluded: true));
        Assert.True(entry.IsExcludedFromScoring);
        Assert.Empty(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.False(outcome.IsNewPersonalBest);
        Assert.Null(await _db.HighScores.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task PersonalBest_OnlyImprovesButTheHighestLevelAlwaysGrows()
    {
        await _engine.RecordRoundAsync(Round(PlayerKind.MainUser, 90, level: 2));
        var lower = await _engine.RecordRoundAsync(Round(PlayerKind.MainUser, 70, level: 5));
        var higher = await _engine.RecordRoundAsync(Round(PlayerKind.MainUser, 95, level: 3));

        Assert.False(lower.IsNewPersonalBest);
        Assert.Equal(90, lower.PersonalBest!.BestScore);
        Assert.True(higher.IsNewPersonalBest);
        var best = await _engine.GetPersonalBestAsync(QuizType.ImagePuzzle);
        Assert.Equal(95, best!.BestScore);
        Assert.Equal(3, best.DifficultyLevel);
        Assert.Equal(5, best.HighestLevelCompleted);
    }

    [Fact]
    public async Task TimedOutRound_IsScoredButNeverAPersonalBest()
    {
        var outcome = await _engine.RecordRoundAsync(Round(PlayerKind.MainUser, 40, level: 7, isCompleted: false));

        Assert.True(outcome.IsRecorded);
        Assert.False(outcome.IsNewPersonalBest);
        Assert.False(Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue)).IsCompleted);
        Assert.Null(await _db.HighScores.GetAsync(QuizType.ImagePuzzle));
    }

    [Fact]
    public async Task MainUserAbort_IsTrackedWithTriggerReasonLevelAndHour()
    {
        Assert.True(await _engine.RecordAbortAsync(new QuizAbort(QuizType.ImagePuzzle, PlayerKind.MainUser, 6, GameAbortTrigger.EndedByUser, AbortReason.TooHard)));
        Assert.True(await _engine.RecordAbortAsync(new QuizAbort(QuizType.ImagePuzzle, PlayerKind.MainUser, 6, GameAbortTrigger.ProfileSwitched, null)));

        var aborts = await _db.Scores.GetAbortsAsync(DateTime.MinValue);
        Assert.Equal(2, aborts.Count);
        Assert.All(aborts, a => Assert.Equal(15, a.LocalHourOfDay));
        Assert.All(aborts, a => Assert.Equal(6, a.DifficultyLevel));
        Assert.Contains(aborts, a => a.Trigger == GameAbortTrigger.EndedByUser && a.AbortReason == AbortReason.TooHard);
        Assert.Contains(aborts, a => a.Trigger == GameAbortTrigger.ProfileSwitched && a.AbortReason is null);
    }

    [Fact]
    public async Task GuestAbort_IsIgnored()
    {
        Assert.False(await _engine.RecordAbortAsync(new QuizAbort(QuizType.ImagePuzzle, PlayerKind.Guest, 1, GameAbortTrigger.EndedByUser, AbortReason.NoMood)));

        Assert.Empty(await _db.Scores.GetAbortsAsync(DateTime.MinValue, includeExcluded: true));
    }

    [Fact]
    public async Task UnplayableQuizType_IsRejected()
    {
        var round = Round(PlayerKind.MainUser, 50, 1) with { QuizType = QuizType.None };

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _engine.RecordRoundAsync(round));
    }

    private static QuizRoundResult Round(PlayerKind player, double score, int level, double seconds = 60, int moves = 10, bool isCompleted = true) =>
        new(QuizType.ImagePuzzle, player, level, new QuizRoundScore(score, isCompleted ? 1 : 0.5), TimeSpan.FromSeconds(seconds), moves, isCompleted);
}
