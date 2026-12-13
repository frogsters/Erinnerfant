using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Services.Metrics;

/// <summary>
/// Pure rules of the admin dashboard (issue #32): splits a period into days, weeks or months and sums the counted
/// activity per point. The overall activity uses the targets of the elephant (issue #31), scaled to the length of each
/// point, so a full point means the elephant would have been well fed all the time.
/// </summary>
public static class MetricAggregator
{
    /// <summary>Gets the size of one point of <paramref name="range"/>.</summary>
    public static MetricBucketSize GetBucketSize(MetricRange range) => range switch
    {
        MetricRange.SevenDays or MetricRange.OneMonth => MetricBucketSize.Day,
        MetricRange.ThreeMonths => MetricBucketSize.Week,
        _ => MetricBucketSize.Month
    };

    /// <summary>Gets the empty points of <paramref name="range"/> ending with <paramref name="today"/>, oldest first.</summary>
    public static IReadOnlyList<MetricBucket> CreateBuckets(MetricRange range, DateOnly today)
    {
        switch (range)
        {
            case MetricRange.SevenDays:
            case MetricRange.OneMonth:
                var days = range == MetricRange.SevenDays ? 7 : 30;
                return Enumerable.Range(0, days).Select(i => today.AddDays(i - days + 1)).Select(d => new MetricBucket(d, d, 0)).ToList();
            case MetricRange.ThreeMonths:
                var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
                return Enumerable.Range(0, 13)
                    .Select(i => monday.AddDays(7 * (i - 12)))
                    .Select(start => new MetricBucket(start, Min(start.AddDays(6), today), 0))
                    .ToList();
            default:
                var months = range == MetricRange.OneYear ? 12 : 36;
                var first = new DateOnly(today.Year, today.Month, 1);
                return Enumerable.Range(0, months)
                    .Select(i => first.AddMonths(i - months + 1))
                    .Select(start => new MetricBucket(start, Min(start.AddMonths(1).AddDays(-1), today), 0))
                    .ToList();
        }
    }

    /// <summary>Builds the report of <paramref name="range"/> from the counted samples.</summary>
    /// <param name="range">The period.</param>
    /// <param name="today">The last day.</param>
    /// <param name="samples">The counted samples.</param>
    /// <param name="options">The targets of the elephant.</param>
    /// <param name="cognitive">The records of the derived cognitive figures (issue #84), or <c>null</c> for none.</param>
    /// <param name="window">The window of the score per dimension and the profile stability (issue #94).</param>
    public static AdminMetricsReport Aggregate(
        MetricRange range,
        DateOnly today,
        IEnumerable<MetricSample> samples,
        TamagotchiOptions options,
        CognitiveMetricInputs? cognitive = null,
        MetricWindow window = MetricWindow.Days30)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(options);

        var buckets = CreateBuckets(range, today);
        var sums = buckets.Select(_ => new double[4]).ToArray();
        foreach (var sample in samples)
        {
            if (sample.Kind is not (MetricKind.Calls or MetricKind.Places or MetricKind.Diary or MetricKind.GameMinutes))
            {
                continue;
            }

            var index = IndexOf(buckets, sample.Day);
            if (index >= 0)
            {
                sums[index][(int)sample.Kind] += sample.Amount;
            }
        }

        var series = new List<MetricSeries>();
        foreach (var kind in new[] { MetricKind.Calls, MetricKind.Places, MetricKind.Diary, MetricKind.GameMinutes })
        {
            var points = buckets.Select((b, i) => b with { Value = sums[i][(int)kind] }).ToList();
            var total = points.Sum(p => p.Value);
            series.Add(new MetricSeries(kind, points, total, points.Count == 0 ? 0 : total / points.Count));
        }

        var activity = buckets.Select((b, i) => b with { Value = Math.Round(GetActivityPercent(sums[i], b.Days, options), 1) }).ToList();
        var activityAverage = activity.Count == 0 ? 0 : activity.Average(p => p.Value);
        series.Add(new MetricSeries(MetricKind.Activity, activity, activityAverage, activityAverage));
        var (derived, dimensions) = CognitiveMetricCalculator.Build(buckets, cognitive ?? CognitiveMetricInputs.Empty, window);
        series.AddRange(derived);
        return new AdminMetricsReport(range, GetBucketSize(range), series) { Dimensions = dimensions };
    }

    /// <summary>Gets the fulfillment of one point in percent, with the elephant's targets scaled to its days.</summary>
    private static double GetActivityPercent(double[] sums, int days, TamagotchiOptions options)
    {
        var factor = days / options.Window.TotalDays;
        var scaled = options with
        {
            CallsTarget = (int)Math.Max(1, Math.Round(options.CallsTarget * factor)),
            PlacesTarget = (int)Math.Max(1, Math.Round(options.PlacesTarget * factor)),
            DiaryTarget = (int)Math.Max(1, Math.Round(options.DiaryTarget * factor)),
            GameMinutesTarget = options.GameMinutesTarget * factor
        };
        var activity = new TamagotchiActivity((int)sums[0], (int)sums[1], (int)sums[2], sums[3]);
        HashSet<TamagotchiCategory> all = [.. Enum.GetValues<TamagotchiCategory>()];
        return TamagotchiMoodCalculator.Calculate(activity, all, scaled, allowGrumpyMood: true).FulfillmentRatio * 100;
    }

    private static int IndexOf(IReadOnlyList<MetricBucket> buckets, DateOnly day)
    {
        for (var i = 0; i < buckets.Count; i++)
        {
            if (day >= buckets[i].Start && day <= buckets[i].End)
            {
                return i;
            }
        }

        return -1;
    }

    private static DateOnly Min(DateOnly first, DateOnly second) => first < second ? first : second;
}
