using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using static Erinnerfant.Tests.QuizTestData;

namespace Erinnerfant.Tests;

public sealed class AdaptiveEngineTests : IAsyncDisposable
{
    private static readonly DateTime NowUtc = new(2026, 12, 11, 14, 0, 0, DateTimeKind.Utc);
    private readonly TestDatabase _db = new();
    private readonly FixedRandomProvider _random = new(0.5);
    private readonly AdaptiveEngine _engine;

    public AdaptiveEngineTests()
    {
        _engine = new AdaptiveEngine(_db.Scores, _db.QuizControls, _random, new FixedTimeProvider(new DateTimeOffset(NowUtc), Vienna));
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task FirstRound_StartsAtLevel1()
    {
        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(1, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.FirstRound, recommendation.Reason);
        Assert.Equal(10, recommendation.MaxSelectableLevel);
        Assert.False(recommendation.IsExtensionUnlocked);
    }

    [Fact]
    public async Task TwoStrongRoundsAtTheCurrentLevel_RaiseIt()
    {
        await AddScoresAsync((90, 3), (85, 3));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(4, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.Raised, recommendation.Reason);
    }

    [Fact]
    public async Task OneStrongRoundAfterARaise_KeepsTheLevel()
    {
        await AddScoresAsync((90, 3), (85, 3), (95, 4));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(4, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.Kept, recommendation.Reason);
    }

    [Fact]
    public async Task AWeakRound_EasesTheLevel()
    {
        await AddScoresAsync((90, 5), (30, 5));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(4, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.Eased, recommendation.Reason);
    }

    [Fact]
    public async Task ATimedOutRound_EasesTheLevel()
    {
        await _db.Scores.AddScoreAsync(Score(NowUtc.AddMinutes(-5), 70, 8, isCompleted: false));

        Assert.Equal(7, (await _engine.RecommendAsync(QuizType.ImagePuzzle)).Level);
    }

    [Fact]
    public async Task Level1_NeverDropsBelow1()
    {
        await AddScoresAsync((10, 1));

        Assert.Equal(1, (await _engine.RecommendAsync(QuizType.ImagePuzzle)).Level);
    }

    [Fact]
    public async Task AbortsSinceTheLatestRound_AreASoftWarningThatEasesTheLevel()
    {
        await AddScoresAsync((90, 6), (90, 6));
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddMinutes(-3), 7));
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddMinutes(-2), 7));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(5, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.EasedAfterAborts, recommendation.Reason);
    }

    [Fact]
    public async Task AbortsBeforeTheLatestRoundOrExcludedOnes_DoNotCount()
    {
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddHours(-3), 3));
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddHours(-3), 3));
        await AddScoresAsync((70, 3));
        var excluded = Abort(NowUtc.AddMinutes(-1), 3);
        excluded.IsExcludedFromScoring = true;
        await _db.Scores.AddAbortAsync(excluded);
        await _db.Scores.AddAbortAsync(Abort(NowUtc.AddMinutes(-1), 3));

        Assert.Equal(QuizRecommendationReason.Kept, (await _engine.RecommendAsync(QuizType.ImagePuzzle)).Reason);
    }

    [Fact]
    public async Task ExcludedScores_AreIgnored()
    {
        await AddScoresAsync((90, 2), (90, 2));
        var excluded = Score(NowUtc.AddMinutes(-1), 5, 2);
        excluded.IsExcludedFromScoring = true;
        await _db.Scores.AddScoreAsync(excluded);

        Assert.Equal(3, (await _engine.RecommendAsync(QuizType.ImagePuzzle)).Level);
    }

    [Fact]
    public async Task PausedAdaptation_KeepsTheLastLevel()
    {
        await AddScoresAsync((90, 4), (90, 4));
        await _db.QuizControls.SaveAsync(new QuizControl { QuizType = QuizType.ImagePuzzle, IsAdaptationPaused = true });

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(4, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.Paused, recommendation.Reason);
    }

    [Fact]
    public async Task ManualLevel_OverridesTheEngineWithinAllLevels()
    {
        await AddScoresAsync((20, 4));
        await _db.QuizControls.SaveAsync(new QuizControl { QuizType = QuizType.ImagePuzzle, ManualLevel = 99 });

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(ImagePuzzleLevelCatalog.MaxLevel, recommendation.Level);
        Assert.Equal(QuizRecommendationReason.ManualOverride, recommendation.Reason);
    }

    [Fact]
    public async Task StandardLevels_AreTheLimitWithoutStablyHighScores()
    {
        await AddScoresAsync((70, 10), (95, 10), (95, 10));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.Equal(10, recommendation.Level);
        Assert.False(recommendation.IsExtensionUnlocked);
        Assert.Equal(QuizRecommendationReason.Kept, recommendation.Reason);
    }

    [Fact]
    public async Task StablyHighScores_UnlockTheExtension()
    {
        await AddScoresAsync((90, 8), (92, 9), (95, 9), (90, 10), (96, 10));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.True(recommendation.IsExtensionUnlocked);
        Assert.Equal(ImagePuzzleLevelCatalog.MaxLevel, recommendation.MaxSelectableLevel);
        Assert.Equal(11, recommendation.Level);
    }

    [Fact]
    public async Task OneWeakerRound_LocksTheExtensionAgain()
    {
        await AddScoresAsync((90, 9), (92, 9), (95, 10), (80, 10), (96, 10));

        var recommendation = await _engine.RecommendAsync(QuizType.ImagePuzzle);

        Assert.False(recommendation.IsExtensionUnlocked);
        Assert.Equal(10, recommendation.Level);
    }

    [Fact]
    public void IsStablyHigh_NeedsFiveFinishedHighRoundsFromLevel8()
    {
        var high = Enumerable.Range(0, 5).Select(i => Score(NowUtc.AddMinutes(-i), 90, 8)).ToList();

        Assert.True(AdaptiveEngine.IsStablyHigh(high));
        Assert.False(AdaptiveEngine.IsStablyHigh(high.Take(4).ToList()));
        Assert.False(AdaptiveEngine.IsStablyHigh(high.Select((s, i) => i == 2 ? Score(s.RecordedAtUtc, 90, 7) : s).ToList()));
        Assert.False(AdaptiveEngine.IsStablyHigh(high.Select((s, i) => i == 0 ? Score(s.RecordedAtUtc, 90, 9, isCompleted: false) : s).ToList()));
    }

    [Fact]
    public async Task DimensionScores_AreARunningAverageOfRecentValidScores()
    {
        await _db.Scores.AddScoreAsync(Score(NowUtc.AddDays(-40), 0, 1));
        await AddScoresAsync((50, 1), (100, 1));

        var scores = await _engine.GetDimensionScoresAsync();

        Assert.Equal(65, scores[CognitiveDimension.SpatialOrientation]);
        Assert.False(scores.ContainsKey(CognitiveDimension.Reaction));
    }

    [Fact]
    public void RunningScore_WeighsRecentScoresMore()
    {
        Assert.Equal(AdaptiveEngine.NeutralScore, AdaptiveEngine.RunningScore([]));
        Assert.Equal(80, AdaptiveEngine.RunningScore([80]));
        Assert.Equal(53.6, AdaptiveEngine.RunningScore([80, 40, 20]));
    }

    [Fact]
    public async Task ChooseQuizType_PicksTheOnlyGameOrRejectsNone()
    {
        Assert.Equal(QuizType.ImagePuzzle, await _engine.ChooseQuizTypeAsync([QuizType.ImagePuzzle]));
        await Assert.ThrowsAsync<ArgumentException>(() => _engine.ChooseQuizTypeAsync([]));
    }

    /// <summary>Adds scores oldest first, one minute apart, the last one a minute ago.</summary>
    private async Task AddScoresAsync(params (double Score, int Level)[] scores)
    {
        for (var i = 0; i < scores.Length; i++)
        {
            await _db.Scores.AddScoreAsync(Score(NowUtc.AddMinutes(-scores.Length + i - 10), scores[i].Score, scores[i].Level));
        }
    }
}
