using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>The four derived cognitive figures as curves with gaps instead of zeros (issue #84).</summary>
public sealed class Issue84CognitiveMetricTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static IReadOnlyList<MetricBucket> Week => MetricAggregator.CreateBuckets(MetricRange.SevenDays, Today);

    private static (DateOnly, ScoreEntry) Score(int daysAgo, double value, CognitiveDimension dimension = CognitiveDimension.ShortTermMemory, QuizType game = QuizType.ImagePuzzle, int minute = 0) =>
        (Today.AddDays(-daysAgo), new ScoreEntry
        {
            Id = Guid.NewGuid(),
            ScoreValue = value,
            CognitiveDimension = dimension,
            QuizType = game,
            IsCompleted = true,
            SourceType = ScoreSourceType.Quiz,
            RecordedAtUtc = Today.AddDays(-daysAgo).ToDateTime(new TimeOnly(10, minute))
        });

    [Fact]
    public void CognitiveScore_IsTheRunningScoreOfTheLast30DaysAndAGapWithoutPlay()
    {
        var inputs = new CognitiveMetricInputs([Score(20, 40), Score(1, 80), Score(0, 60)], [], []);

        var series = CognitiveMetricCalculator.CognitiveScore(Week, inputs);

        Assert.All(series.Points.Take(5), p => Assert.False(p.HasValue));
        Assert.Equal(AdaptiveEngine.RunningScore([40, 80]), series.Points[5].Value);
        Assert.Equal(AdaptiveEngine.RunningScore([40, 80, 60]), series.Points[6].Value);
        Assert.Equal(Math.Round((series.Points[5].Value + series.Points[6].Value) / 2, 1), series.Average);
    }

    [Fact]
    public void CognitiveScore_OfAllDimensionsIsTheMeanOfTheDimensionsPlayedInThePoint()
    {
        var inputs = new CognitiveMetricInputs([Score(0, 80), Score(0, 40, CognitiveDimension.Reaction, QuizType.ReactionTest)], [], []);

        var (series, dimensions) = CognitiveMetricCalculator.Build(Week, inputs);

        Assert.Equal(60, series.Single(s => s.Kind == MetricKind.CognitiveScore).Points[^1].Value);
        Assert.Equal([CognitiveDimension.Reaction, CognitiveDimension.ShortTermMemory], dimensions.Keys.Order());
        Assert.Equal(40, dimensions[CognitiveDimension.Reaction].Points[^1].Value);
    }

    [Fact]
    public void ProfileStability_IsTheShareOfAgreeingRepeatedAnswersInTheWindowOfThePoint()
    {
        var inputs = new CognitiveMetricInputs([], [(Today, true), (Today, true), (Today, false), (Today.AddDays(-2), false)], []);

        var series = CognitiveMetricCalculator.ProfileStability(Week, inputs);

        Assert.Equal(50, series.Points[^1].Value);
        Assert.Equal(0, series.Points[^3].Value);
        Assert.Equal(0, series.Points[^2].Value);
        Assert.False(series.Points[0].HasValue);
    }

    [Fact]
    public void DistractionResistance_NeedsRoundsWithFewAndManyQuestionsInThePoint()
    {
        var inputs = new CognitiveMetricInputs([], [], [(Today, 2, 1.0), (Today, 8, 0.6), (Today.AddDays(-1), 8, 0.5)]);

        var series = CognitiveMetricCalculator.DistractionResistance(Week, inputs);

        Assert.Equal(55, series.Points[^1].Value);
        Assert.False(series.Points[^2].HasValue);
    }

    [Fact]
    public void PersonalBest_ComparesEachGamesBestRoundWithItsRunningBest()
    {
        var inputs = new CognitiveMetricInputs(
            [Score(10, 80), Score(2, 60), Score(1, 90), Score(0, 45, game: QuizType.ImagePuzzle), Score(0, 50, CognitiveDimension.Reaction, QuizType.ReactionTest)],
            [],
            []);

        var series = CognitiveMetricCalculator.PersonalBest(Week, inputs);

        Assert.Equal(75, series.Points[^3].Value);
        Assert.Equal(100, series.Points[^2].Value);
        Assert.Equal(75, series.Points[^1].Value);
        Assert.False(series.Points[0].HasValue);
    }

    [Fact]
    public void Report_HoldsEveryKindAndTheDerivedOnesAreGapsWithoutRecords()
    {
        var report = MetricAggregator.Aggregate(MetricRange.OneMonth, Today, [], new TamagotchiOptions());

        Assert.Equal(Enum.GetValues<MetricKind>(), report.Series.Select(s => s.Kind));
        Assert.All(CognitiveMetricCalculator.Kinds, kind => Assert.All(report.For(kind).Points, p => Assert.False(p.HasValue)));
        Assert.False(report.HasData);
    }
}
