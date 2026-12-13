using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;
using static Erinnerfant.Tests.QuizTestData;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #57: levels chosen by hand are damped by the adaptive engine, and every score stores its figures relative to
/// the reference values of its level.
/// </summary>
public sealed class Issue57Tests : IAsyncDisposable
{
    private static readonly DateTime NowUtc = new(2026, 12, 11, 14, 0, 0, DateTimeKind.Utc);
    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(NowUtc), Vienna);
    private readonly AdaptiveEngine _adaptive;
    private readonly ScoringEngine _scoring;

    public Issue57Tests()
    {
        _adaptive = new AdaptiveEngine(_db.Scores, _db.QuizControls, new FixedRandomProvider(0.5), _time);
        _scoring = new ScoringEngine(_db.Scores, _db.HighScores, _adaptive, _time, NullLogger<ScoringEngine>.Instance);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Theory]
    [InlineData(30, true)]
    [InlineData(44.9, true)]
    [InlineData(90, false)]
    public async Task ManualJumpUp_ThatFailsOrIsUnfinished_KeepsTheRecommendedLevel(double score, bool isCompleted)
    {
        await AddAsync(Manual(score, level: 10, recommended: 4, isCompleted: isCompleted));

        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(4, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.KeptAfterManualLevel, recommendation.Reason);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(70)]
    [InlineData(100)]
    public async Task ManualJumpUp_ThatSucceeds_RaisesTheRecommendedLevelByOneOnly(double score)
    {
        await AddAsync(Manual(score, level: 10, recommended: 4));

        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(5, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.RaisedAfterManualLevel, recommendation.Reason);
    }

    [Fact]
    public async Task ManualStepDown_ThatSucceeds_KeepsTheRecommendedLevel()
    {
        await AddAsync(Manual(95, level: 2, recommended: 6));

        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(6, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.KeptAfterManualLevel, recommendation.Reason);
    }

    [Fact]
    public async Task ManualStepDown_ThatFails_EasesBelowTheLevelPlayed()
    {
        await AddAsync(Manual(20, level: 3, recommended: 6));

        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(2, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.Eased, recommendation.Reason);
    }

    [Fact]
    public async Task AbortsAfterAManualJump_EaseFromTheRecommendedLevel()
    {
        await AddAsync(Manual(90, level: 9, recommended: 4, minutesAgo: 30));
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddMinutes(-20), 9));
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddMinutes(-10), 9));

        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(3, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.EasedAfterAborts, recommendation.Reason);
    }

    [Fact]
    public async Task PausedAdaptationAfterAManualJump_KeepsTheRecommendedLevel()
    {
        await AddAsync(Manual(90, level: 9, recommended: 4));
        await _db.QuizControls.SaveAsync(new QuizControl { QuizType = QuizType.ImagePuzzle, IsAdaptationPaused = true });

        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(4, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.Paused, recommendation.Reason);
    }

    [Fact]
    public async Task RecommendedFlow_IsUnchanged()
    {
        await AddAsync(Score(NowUtc.AddMinutes(-3), 90, 3), Score(NowUtc.AddMinutes(-2), 85, 3));
        Assert.Equal((4, QuizRecommendationReason.Raised), await RecommendAsync());

        await AddAsync(Score(NowUtc.AddMinutes(-1), 30, 4));
        Assert.Equal((3, QuizRecommendationReason.Eased), await RecommendAsync());
    }

    [Fact]
    public async Task LegacyRowsWithoutRecommendedLevel_CountWithTheLevelPlayed()
    {
        var legacy = Score(NowUtc.AddMinutes(-1), 30, 8);
        legacy.IsManualLevel = true;
        await AddAsync(legacy);

        Assert.Equal((7, QuizRecommendationReason.Eased), await RecommendAsync());
    }

    [Fact]
    public async Task ScoringEngine_MarksARoundOnAnotherLevelThanTheRecommendedOneAsManual()
    {
        await _scoring.RecordRoundAsync(Round(level: 1, score: 90));
        await _scoring.RecordRoundAsync(Round(level: 6, score: 90));

        var entries = (await _db.Scores.GetScoresAsync(DateTime.MinValue)).OrderBy(e => e.DifficultyLevel).ToList();
        Assert.False(entries[0].IsManualLevel);
        Assert.Equal(1, entries[0].RecommendedLevel);
        Assert.True(entries[1].IsManualLevel);
        Assert.Equal(1, entries[1].RecommendedLevel);
    }

    [Fact]
    public async Task ManualLevel8WhenLevel2WasRecommended_ThatFails_ReturnsToLevel2NotLevel7()
    {
        await AddAsync(Score(NowUtc.AddMinutes(-3), 90, 1), Score(NowUtc.AddMinutes(-2), 90, 1));
        Assert.Equal(2, (await _adaptive.RecommendAsync(QuizType.ImagePuzzle)).Level);

        await _scoring.RecordRoundAsync(Round(level: 8, score: 30));

        Assert.Equal((2, QuizRecommendationReason.KeptAfterManualLevel), await RecommendAsync());
    }

    [Fact]
    public async Task ManualLevel8WhenLevel2WasRecommended_ThatSucceeds_RaisesToLevel3()
    {
        await AddAsync(Score(NowUtc.AddMinutes(-3), 90, 1), Score(NowUtc.AddMinutes(-2), 90, 1));

        await _scoring.RecordRoundAsync(Round(level: 8, score: 75));

        Assert.Equal((3, QuizRecommendationReason.RaisedAfterManualLevel), await RecommendAsync());
    }

    [Fact]
    public async Task ScoringEngine_StoresTheRelativeValuesOfTheRound()
    {
        var score = new QuizRoundScore(80, 1, new QuizRelativeValues(Moves: 1.4, Time: 0.9, Deviation: null));

        await _scoring.RecordRoundAsync(new QuizRoundResult(QuizType.ImagePuzzle, PlayerKind.MainUser, 1, score, TimeSpan.FromSeconds(60), 14, true));

        var entry = Assert.Single(await _db.Scores.GetScoresAsync(DateTime.MinValue));
        Assert.Equal(1.4, entry.RelativeMoves);
        Assert.Equal(0.9, entry.RelativeTime);
        Assert.Null(entry.RelativeDeviation);
    }

    [Fact]
    public async Task StrongRoundsFarAboveTheReference_DoNotRaiseTheLevel()
    {
        var slow = Score(NowUtc.AddMinutes(-2), 90, 3);
        slow.RelativeTime = AdaptiveEngine.RaiseMaxRelativeValue + 0.5;
        await AddAsync(slow, Score(NowUtc.AddMinutes(-1), 90, 3));

        Assert.Equal((3, QuizRecommendationReason.Kept), await RecommendAsync());
    }

    [Fact]
    public void IsWithinReference_IgnoresMissingValues()
    {
        var entry = Score(NowUtc, 90, 3);
        Assert.True(AdaptiveEngine.IsWithinReference(entry));

        entry.RelativeMoves = AdaptiveEngine.RaiseMaxRelativeValue;
        Assert.True(AdaptiveEngine.IsWithinReference(entry));

        entry.RelativeDeviation = AdaptiveEngine.RaiseMaxRelativeValue + 0.01;
        Assert.False(AdaptiveEngine.IsWithinReference(entry));
    }

    [Fact]
    public void PicturePuzzle_RelatesMovesToTheMinimumAndTimeToTheReference()
    {
        var level = ImagePuzzleLevelCatalog.Get(1);

        var score = SpatialOrientationScoring.Calculate(level, level.PieceCount, moves: 15, minimumMoves: 10, level.ReferenceTime * 2);

        Assert.Equal(new QuizRelativeValues(Moves: 1.5, Time: 2.0), score.Relative);
    }

    [Fact]
    public void FindHugo_RelatesTurnedCardsToTheCopiesAndTimeToTheReference()
    {
        var level = FindHugoLevelCatalog.Get(1);

        var score = FindHugoScoring.Calculate(level, level.TargetCopies, misses: level.TargetCopies, level.ReferenceTime);

        Assert.Equal(new QuizRelativeValues(Moves: 2.0, Time: 1.0), score.Relative);
    }

    [Fact]
    public void ReactionTest_RelatesTheMeanReactionTimeToTheReference()
    {
        var level = ReactionTestLevelCatalog.Get(1);
        var answers = Enumerable.Range(0, level.TrialCount)
            .Select(i => new ReactionTestAnswer(new ReactionTestTrial(i, TimeSpan.FromSeconds(1), 0.5, 0.5, null), level.ReferenceReactionTime * 1.5))
            .ToList();

        var score = ReactionTestScoring.Calculate(level, answers, earlyTaps: 0);

        Assert.Equal(new QuizRelativeValues(Time: 1.5), score.Relative);
    }

    [Fact]
    public void Stroop_RelatesTheMeanReactionTimeToTheReference()
    {
        var level = StroopLevelCatalog.Get(1);
        var color = default(StroopColor);
        var answers = Enumerable.Range(0, level.TrialCount)
            .Select(i => new StroopAnswer(new StroopTrial(i, color, color, 0, [color], false), color, level.ReferenceReactionTime * 0.5))
            .ToList();

        var score = StroopScoring.Calculate(level, answers);

        Assert.Equal(new QuizRelativeValues(Time: 0.5), score.Relative);
    }

    [Fact]
    public void SimonSays_RelatesTheMeanTapTimeToTheReference()
    {
        var level = SimonSaysLevelCatalog.Get(1);
        var results = Enumerable.Range(0, SimonSaysLevel.SequencesPerRound)
            .Select(i => new SimonSaysSequenceResult(i, 3, 1, true, 3, SimonSaysLevel.ReferenceTapTime))
            .ToList();

        var score = SimonSaysScoring.Calculate(level, results);

        Assert.Equal(new QuizRelativeValues(Time: 1.0), score.Relative);
    }

    [Fact]
    public void Drawing_RelatesTheMeanDeviationToTheTolerance()
    {
        var level = DrawingLevelCatalog.Get(1);
        var evaluation = new DrawingEvaluation([new DrawingPartResult(default, 1, true)], 1, 1, level.Tolerance / 2, 0, 1, 1, 10);

        Assert.Equal(new QuizRelativeValues(Deviation: 0.5), DrawingScoring.Calculate(evaluation, level).Relative);
        Assert.Null(DrawingScoring.Calculate(evaluation).Relative);
    }

    [Fact]
    public void GamesWithoutReferenceValues_StoreNoRelativeValues()
    {
        Assert.Null(DiaryRecallScoring.Calculate([true, false]).Relative);
        Assert.Null(QuizRelativeValues.Ratio(5, 0));
        Assert.Null(QuizRelativeValues.Ratio((TimeSpan?)null, TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public async Task ScoresOfOlderVersions_AreUpgradedWithSafeDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v120-{Guid.NewGuid():N}.db3");
        var id = Guid.NewGuid();
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.ExecuteAsync(
                "CREATE TABLE \"ScoreEntry\" (\"Id\" varchar(36) primary key not null, \"ScoreValue\" float, \"CognitiveDimension\" integer, " +
                "\"SourceType\" integer, \"QuizType\" integer, \"DifficultyLevel\" integer, \"RecordedAtUtc\" bigint, \"LocalHourOfDay\" integer, " +
                "\"Accuracy\" float, \"DurationSeconds\" float, \"Moves\" integer, \"IsCompleted\" integer, \"IsExcludedFromScoring\" integer)");
            await legacy.ExecuteAsync(
                "INSERT INTO ScoreEntry VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                id.ToString(), 30.0, (int)CognitiveDimension.SpatialOrientation, (int)ScoreSourceType.Quiz, (int)QuizType.ImagePuzzle, 8,
                NowUtc.AddMinutes(-5).Ticks, 15, 0.5, 60.0, 12, 1, 0);
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                var connection = await provider.GetConnectionAsync();
                Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM ScoreEntry WHERE IsManualLevel IS NULL"));

                var scores = new ScoreRepository(provider);
                var entry = Assert.Single(await scores.GetLatestScoresAsync(QuizType.ImagePuzzle, 5));
                Assert.Equal(id, entry.Id);
                Assert.Equal(8, entry.DifficultyLevel);
                Assert.False(entry.IsManualLevel);
                Assert.Null(entry.RecommendedLevel);
                Assert.Null(entry.RelativeMoves);
                Assert.Null(entry.RelativeTime);
                Assert.Null(entry.RelativeDeviation);

                var adaptive = new AdaptiveEngine(scores, new QuizControlRepository(provider), new FixedRandomProvider(0.5), _time);
                Assert.Equal(7, (await adaptive.RecommendAsync(QuizType.ImagePuzzle)).Level);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static ScoreEntry Manual(double score, int level, int recommended, bool isCompleted = true, int minutesAgo = 2)
    {
        var entry = Score(NowUtc.AddMinutes(-minutesAgo), score, level, isCompleted);
        entry.IsManualLevel = true;
        entry.RecommendedLevel = recommended;
        return entry;
    }

    private static QuizRoundResult Round(int level, double score) =>
        new(QuizType.ImagePuzzle, PlayerKind.MainUser, level, new QuizRoundScore(score, 1), TimeSpan.FromSeconds(60), 10, IsCompleted: true);

    private async Task AddAsync(params ScoreEntry[] entries)
    {
        foreach (var entry in entries)
        {
            await _db.Scores.AddScoreAsync(entry);
        }
    }

    private async Task<(int Level, QuizRecommendationReason Reason)> RecommendAsync()
    {
        var recommendation = await _adaptive.RecommendAsync(QuizType.ImagePuzzle);
        return (recommendation.Level, recommendation.Reason);
    }
}
