using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Services.Metrics;

/// <summary>The local day of every record the cognitive figures read (issue #84).</summary>
/// <param name="Scores">Counted game scores of the main user with their local day, the whole history.</param>
/// <param name="ProfileAnswers">Profile answers compared with an earlier one, with their local day.</param>
/// <param name="DiceRounds">Rounds of the "Durchgerüttelt" with their local day.</param>
public sealed record CognitiveMetricInputs(
    IReadOnlyList<(DateOnly Day, ScoreEntry Score)> Scores,
    IReadOnlyList<(DateOnly Day, bool IsConsistent)> ProfileAnswers,
    IReadOnlyList<(DateOnly Day, int Distractors, double Accuracy)> DiceRounds)
{
    /// <summary>Gets inputs without any record.</summary>
    public static CognitiveMetricInputs Empty { get; } = new([], [], []);
}

/// <summary>
/// Pure rules of the four derived cognitive figures (issue #84). Every figure is a real derived value on the scale 0–100,
/// computed per curve point; a point without the data a figure needs is a gap, never 0.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="MetricKind.CognitiveScore"/>: per dimension the running score of the adaptive engine
/// (<see cref="AdaptiveEngine.RunningScore"/>) over the 30 days ending with the point; a point counts only if the
/// dimension was played in it. The overall curve is the mean of the dimensions played in the point.</item>
/// <item><see cref="MetricKind.ProfileStability"/>: share of repeated profile answers given in the point that agree with
/// the earlier answer.</item>
/// <item><see cref="MetricKind.DistractionResistance"/>: <see cref="DiceQuizInsights.CalculateDistractionResistance"/> over the
/// rounds of the point; it needs a round with few and one with many intermediate questions.</item>
/// <item><see cref="MetricKind.PersonalBest"/>: per game played in the point its best finished round divided by the personal
/// best reached up to the end of the point (the running best), averaged over the games; 100 means a new or equalled best.</item>
/// </list>
/// </remarks>
public static class CognitiveMetricCalculator
{
    /// <summary>The kinds this calculator derives.</summary>
    public static readonly IReadOnlyList<MetricKind> Kinds =
        [MetricKind.CognitiveScore, MetricKind.ProfileStability, MetricKind.DistractionResistance, MetricKind.PersonalBest];

    /// <summary>Gets the running score of one dimension, or of all dimensions with <paramref name="dimension"/> <c>null</c>.</summary>
    public static MetricSeries CognitiveScore(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs, CognitiveDimension? dimension = null)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var dimensions = dimension is { } only ? [only] : inputs.Scores.Select(s => s.Score.CognitiveDimension).Distinct().ToList();
        var points = buckets.Select(bucket =>
        {
            var values = dimensions
                .Where(d => inputs.Scores.Any(s => s.Score.CognitiveDimension == d && In(bucket, s.Day)))
                .Select(d => AdaptiveEngine.RunningScore(inputs.Scores
                    .Where(s => s.Score.CognitiveDimension == d && s.Day <= bucket.End && s.Day > bucket.End.AddDays(-(int)AdaptiveEngine.RunningScoreWindow.TotalDays))
                    .OrderBy(s => s.Score.RecordedAtUtc)
                    .Select(s => s.Score.ScoreValue)))
                .ToList();
            return Point(bucket, values.Count == 0 ? null : Math.Round(values.Average(), 1));
        }).ToList();
        return Series(MetricKind.CognitiveScore, points);
    }

    /// <summary>Gets the share of repeated profile answers agreeing with the earlier one, in percent.</summary>
    public static MetricSeries ProfileStability(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var points = buckets.Select(bucket =>
        {
            var compared = inputs.ProfileAnswers.Where(a => In(bucket, a.Day)).ToList();
            return Point(bucket, compared.Count == 0 ? null : Math.Round(100d * compared.Count(a => a.IsConsistent) / compared.Count, 1));
        }).ToList();
        return Series(MetricKind.ProfileStability, points);
    }

    /// <summary>Gets the distraction resistance of the rounds of each point, in percent.</summary>
    public static MetricSeries DistractionResistance(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var points = buckets.Select(bucket =>
        {
            var resistance = DiceQuizInsights.CalculateDistractionResistance(inputs.DiceRounds
                .Where(r => In(bucket, r.Day))
                .Select(r => (r.Distractors, r.Accuracy)));
            return Point(bucket, resistance is { } value ? Math.Round(value * 100, 1) : null);
        }).ToList();
        return Series(MetricKind.DistractionResistance, points);
    }

    /// <summary>Gets how close the best round of each game in a point came to the running personal best, in percent.</summary>
    public static MetricSeries PersonalBest(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var finished = inputs.Scores.Where(s => s.Score.IsCompleted && s.Score.QuizType != QuizType.None).ToList();
        var points = buckets.Select(bucket =>
        {
            var ratios = finished
                .Where(s => In(bucket, s.Day))
                .GroupBy(s => s.Score.QuizType)
                .Select(game =>
                {
                    var best = game.Max(s => s.Score.ScoreValue);
                    var runningBest = finished.Where(s => s.Score.QuizType == game.Key && s.Day <= bucket.End).Max(s => s.Score.ScoreValue);
                    return runningBest > 0 ? 100 * best / runningBest : (double?)null;
                })
                .OfType<double>()
                .ToList();
            return Point(bucket, ratios.Count == 0 ? null : Math.Round(ratios.Average(), 1));
        }).ToList();
        return Series(MetricKind.PersonalBest, points);
    }

    /// <summary>Gets the four derived curves and the running score curve of every dimension played.</summary>
    public static (IReadOnlyList<MetricSeries> Series, IReadOnlyDictionary<CognitiveDimension, MetricSeries> Dimensions) Build(
        IReadOnlyList<MetricBucket> buckets,
        CognitiveMetricInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var dimensions = inputs.Scores
            .Select(s => s.Score.CognitiveDimension)
            .Distinct()
            .Order()
            .ToDictionary(d => d, d => CognitiveScore(buckets, inputs, d));
        return ([CognitiveScore(buckets, inputs), ProfileStability(buckets, inputs), DistractionResistance(buckets, inputs), PersonalBest(buckets, inputs)], dimensions);
    }

    /// <summary>Creates a curve whose sum and average are the mean of its points with data.</summary>
    public static MetricSeries Series(MetricKind kind, IReadOnlyList<MetricBucket> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        var values = points.Where(p => p.HasValue).Select(p => p.Value).ToList();
        var average = values.Count == 0 ? 0 : Math.Round(values.Average(), 1);
        return new MetricSeries(kind, points, average, average);
    }

    private static MetricBucket Point(MetricBucket bucket, double? value) =>
        bucket with { Value = value ?? 0, HasValue = value is not null };

    private static bool In(MetricBucket bucket, DateOnly day) => day >= bucket.Start && day <= bucket.End;
}
