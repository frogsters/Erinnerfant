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
/// (<see cref="AdaptiveEngine.RunningScore"/>) over the <see cref="MetricWindow"/> (30, 90 or 365 days) ending with the
/// point; a point counts only if the dimension was played in it. The overall curve is the mean of the dimensions played in
/// the point.</item>
/// <item><see cref="MetricKind.ProfileStability"/>: share of repeated profile answers that agree with the earlier answer, in a
/// sliding window of the same length ending with the point.</item>
/// <item><see cref="MetricKind.DistractionResistance"/>: <see cref="DiceQuizInsights.CalculateDistractionResistance"/> over the
/// rounds of a sliding window of <see cref="DistractionWindowDays"/> days ending with the point (a longer point uses its own
/// days), so even the 7-day view has values; it needs a round with few and one with many intermediate questions.</item>
/// <item><see cref="MetricKind.PersonalBest"/>: per game played in the point its best finished round divided by the personal
/// best reached up to the end of the point (the running best), averaged over the games; 100 means a new or equalled best.</item>
/// <item><see cref="MetricKind.PersonalBestAverage"/>: the same, but with the average finished round of the game in the point
/// instead of its best, so it never exceeds the curve of the best rounds.</item>
/// </list>
/// </remarks>
public static class CognitiveMetricCalculator
{
    /// <summary>The kinds this calculator derives.</summary>
    public static readonly IReadOnlyList<MetricKind> Kinds =
        [MetricKind.CognitiveScore, MetricKind.ProfileStability, MetricKind.DistractionResistance, MetricKind.PersonalBest, MetricKind.PersonalBestAverage];

    /// <summary>The length in days of the sliding window of the distraction resistance.</summary>
    public const int DistractionWindowDays = 14;

    /// <summary>Gets the running score of one dimension, or of all dimensions with <paramref name="dimension"/> <c>null</c>.</summary>
    public static MetricSeries CognitiveScore(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs, MetricWindow window = MetricWindow.Days30, CognitiveDimension? dimension = null)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var dimensions = dimension is { } only ? [only] : inputs.Scores.Select(s => s.Score.CognitiveDimension).Distinct().ToList();
        var points = buckets.Select(bucket =>
        {
            var values = dimensions
                .Where(d => inputs.Scores.Any(s => s.Score.CognitiveDimension == d && In(bucket, s.Day)))
                .Select(d => AdaptiveEngine.RunningScore(inputs.Scores
                    .Where(s => s.Score.CognitiveDimension == d && InWindow(bucket, (int)window, s.Day))
                    .OrderBy(s => s.Score.RecordedAtUtc)
                    .Select(s => s.Score.ScoreValue)))
                .ToList();
            return Point(bucket, values.Count == 0 ? null : Math.Round(values.Average(), 1));
        }).ToList();
        return Series(MetricKind.CognitiveScore, points);
    }

    /// <summary>Gets the share of repeated profile answers agreeing with the earlier one in a sliding window, in percent.</summary>
    public static MetricSeries ProfileStability(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs, MetricWindow window = MetricWindow.Days30)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var points = buckets.Select(bucket =>
        {
            var compared = inputs.ProfileAnswers.Where(a => InWindow(bucket, (int)window, a.Day)).ToList();
            return Point(bucket, compared.Count == 0 ? null : Math.Round(100d * compared.Count(a => a.IsConsistent) / compared.Count, 1));
        }).ToList();
        return Series(MetricKind.ProfileStability, points);
    }

    /// <summary>Gets the distraction resistance of the rounds of the sliding 14-day window of each point, in percent.</summary>
    public static MetricSeries DistractionResistance(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(buckets);
        ArgumentNullException.ThrowIfNull(inputs);
        var points = buckets.Select(bucket =>
        {
            var resistance = DiceQuizInsights.CalculateDistractionResistance(inputs.DiceRounds
                .Where(r => InWindow(bucket, DistractionWindowDays, r.Day))
                .Select(r => (r.Distractors, r.Accuracy)));
            return Point(bucket, resistance is { } value ? Math.Round(value * 100, 1) : null);
        }).ToList();
        return Series(MetricKind.DistractionResistance, points);
    }

    /// <summary>Gets how close the best round of each game in a point came to the running personal best, in percent.</summary>
    public static MetricSeries PersonalBest(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs) =>
        CloseToPersonalBest(MetricKind.PersonalBest, buckets, inputs, rounds => rounds.Max());

    /// <summary>Gets how close the average finished round of each game in a point came to the running personal best, in percent.</summary>
    public static MetricSeries PersonalBestAverage(IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs) =>
        CloseToPersonalBest(MetricKind.PersonalBestAverage, buckets, inputs, rounds => rounds.Average());

    /// <summary>Gets the derived curves and the running score curve of every dimension played.</summary>
    /// <param name="buckets">The points.</param>
    /// <param name="inputs">The records the curves read.</param>
    /// <param name="window">The window of the score and of the profile stability.</param>
    public static (IReadOnlyList<MetricSeries> Series, IReadOnlyDictionary<CognitiveDimension, MetricSeries> Dimensions) Build(
        IReadOnlyList<MetricBucket> buckets,
        CognitiveMetricInputs inputs,
        MetricWindow window = MetricWindow.Days30)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var dimensions = inputs.Scores
            .Select(s => s.Score.CognitiveDimension)
            .Distinct()
            .Order()
            .ToDictionary(d => d, d => CognitiveScore(buckets, inputs, window, d));
        return (
            [
                CognitiveScore(buckets, inputs, window),
                ProfileStability(buckets, inputs, window),
                DistractionResistance(buckets, inputs),
                PersonalBest(buckets, inputs),
                PersonalBestAverage(buckets, inputs)
            ],
            dimensions);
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

    /// <summary>
    /// Gets a value indicating whether a day lies in the sliding window of <paramref name="days"/> days ending with the point;
    /// a point longer than the window uses its own days.
    /// </summary>
    private static bool InWindow(MetricBucket bucket, int days, DateOnly day)
    {
        var windowStart = bucket.End.AddDays(1 - days);
        return day <= bucket.End && day >= (windowStart < bucket.Start ? windowStart : bucket.Start);
    }

    /// <summary>Per game played in a point: the aggregated round score divided by the best reached up to the end of the point.</summary>
    private static MetricSeries CloseToPersonalBest(MetricKind kind, IReadOnlyList<MetricBucket> buckets, CognitiveMetricInputs inputs, Func<IEnumerable<double>, double> aggregate)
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
                    var value = aggregate(game.Select(s => s.Score.ScoreValue));
                    var runningBest = finished.Where(s => s.Score.QuizType == game.Key && s.Day <= bucket.End).Max(s => s.Score.ScoreValue);
                    return runningBest > 0 ? 100 * value / runningBest : (double?)null;
                })
                .OfType<double>()
                .ToList();
            return Point(bucket, ratios.Count == 0 ? null : Math.Round(ratios.Average(), 1));
        }).ToList();
        return Series(kind, points);
    }
}
