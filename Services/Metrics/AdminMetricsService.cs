using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Metrics;

/// <summary>
/// Collects the key figures from the data pool and the game history (issue #32), with the same rules as the elephant:
/// excluded records never count and of the games only the time played counts.
/// </summary>
public sealed class AdminMetricsService : IAdminMetricsService
{
    private static readonly DataPoolSourceKind[] PoolSources = [DataPoolSourceKind.Call, DataPoolSourceKind.Place, DataPoolSourceKind.Event];

    private readonly IDataPoolService _dataPool;
    private readonly IScoreRepository _scores;
    private readonly ISettingsService _settings;
    private readonly TimeProvider _timeProvider;
    private readonly TamagotchiOptions _options;
    private readonly ILogger<AdminMetricsService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminMetricsService"/> class.
    /// </summary>
    public AdminMetricsService(
        IDataPoolService dataPool,
        IScoreRepository scores,
        ISettingsService settings,
        TimeProvider timeProvider,
        TamagotchiOptions options,
        ILogger<AdminMetricsService> logger)
    {
        _dataPool = dataPool;
        _scores = scores;
        _settings = settings;
        _timeProvider = timeProvider;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AdminMetricsReport> GetReportAsync(MetricRange range, CancellationToken cancellationToken = default)
    {
        var zone = _timeProvider.LocalTimeZone;
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var buckets = MetricAggregator.CreateBuckets(range, today);
        var poolRange = new DataPoolRange(buckets[0].Start, today);
        var minimumCallSeconds = _settings.Current.MinimumCallSeconds;

        var samples = new List<MetricSample>();
        var pool = await _dataPool.GetEntriesAsync(poolRange, PoolSources, cancellationToken).ConfigureAwait(false);
        foreach (var failed in pool.FailedSources)
        {
            _logger.LogWarning("The data pool source {Source} could not be read for the key figures", failed);
        }

        foreach (var entry in pool.Entries)
        {
            var kind = ContactReminderCardProducer.CountsAsContacted(entry, minimumCallSeconds) ? MetricKind.Calls
                : TamagotchiService.IsRecognizedPlace(entry) ? MetricKind.Places
                : TamagotchiService.IsDocumentedDiaryEntry(entry) ? MetricKind.Diary
                : (MetricKind?)null;
            if (kind is { } counted)
            {
                samples.Add(new MetricSample(entry.Day, counted, 1));
            }
        }

        try
        {
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(poolRange.StartLocal, zone);
            var rounds = await _scores.GetScoresAsync(startUtc).ConfigureAwait(false);
            samples.AddRange(rounds
                .Where(r => r.SourceType != ScoreSourceType.DiaryInteraction && r.DurationSeconds > 0)
                .Select(r => new MetricSample(
                    DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(r.RecordedAtUtc, DateTimeKind.Utc), zone)),
                    MetricKind.GameMinutes,
                    r.DurationSeconds / 60d)));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the game history for the key figures failed; the play time is left out");
        }

        return MetricAggregator.Aggregate(range, today, samples, _options);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GameRelativePerformance>> GetRelativePerformanceAsync(MetricRange range, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var start = MetricAggregator.CreateBuckets(range, today)[0].Start.ToDateTime(TimeOnly.MinValue);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(start, _timeProvider.LocalTimeZone);
        var scores = await _scores.GetScoresAsync(startUtc).ConfigureAwait(false);
        return GameRelativePerformance.Summarize(scores);
    }
}
