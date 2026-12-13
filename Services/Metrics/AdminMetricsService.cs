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
    private readonly IProfileAnswerRepository _profileAnswers;
    private readonly IDiceQuizRoundRepository _diceRounds;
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
        IProfileAnswerRepository profileAnswers,
        IDiceQuizRoundRepository diceRounds,
        ISettingsService settings,
        TimeProvider timeProvider,
        TamagotchiOptions options,
        ILogger<AdminMetricsService> logger)
    {
        _dataPool = dataPool;
        _scores = scores;
        _profileAnswers = profileAnswers;
        _diceRounds = diceRounds;
        _settings = settings;
        _timeProvider = timeProvider;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AdminMetricsReport> GetReportAsync(MetricRange range, MetricWindow window = MetricWindow.Days30, CancellationToken cancellationToken = default)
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

        var cognitive = CognitiveMetricInputs.Empty;
        try
        {
            // The whole history: the personal best and the running score look back beyond the period.
            var rounds = await _scores.GetScoresAsync(DateTime.MinValue).ConfigureAwait(false);
            samples.AddRange(rounds
                .Where(r => r.SourceType != ScoreSourceType.DiaryInteraction && r.DurationSeconds > 0)
                .Select(r => new MetricSample(LocalDay(r.RecordedAtUtc, zone), MetricKind.GameMinutes, r.DurationSeconds / 60d))
                .Where(s => s.Day >= poolRange.From));
            cognitive = cognitive with
            {
                Scores = rounds.Where(r => r.SourceType == ScoreSourceType.Quiz).Select(r => (LocalDay(r.RecordedAtUtc, zone), r)).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the game history for the key figures failed; the play time is left out");
        }

        cognitive = await ReadDiceQuizAsync(cognitive, zone).ConfigureAwait(false);
        return MetricAggregator.Aggregate(range, today, samples, _options, cognitive, window);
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

    /// <inheritdoc />
    public async Task<AgeComparisonReport> GetAgeComparisonAsync(MetricRange range, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var start = MetricAggregator.CreateBuckets(range, today)[0].Start.ToDateTime(TimeOnly.MinValue);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(start, _timeProvider.LocalTimeZone);
        var scores = await _scores.GetScoresAsync(startUtc).ConfigureAwait(false);
        return AgeComparisonReport.Summarize(scores.Where(s => s.SourceType == ScoreSourceType.Quiz));
    }

    private static DateOnly LocalDay(DateTime utc, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));

    /// <summary>Adds the profile answers and rounds of the "Durchgerüttelt"; a failure leaves those curves as gaps.</summary>
    private async Task<CognitiveMetricInputs> ReadDiceQuizAsync(CognitiveMetricInputs inputs, TimeZoneInfo zone)
    {
        try
        {
            var answers = await _profileAnswers.GetAllAsync().ConfigureAwait(false);
            var rounds = await _diceRounds.GetSinceAsync(DateTime.MinValue).ConfigureAwait(false);
            return inputs with
            {
                ProfileAnswers = answers.Where(a => a.IsConsistent is not null).Select(a => (LocalDay(a.AnsweredAtUtc, zone), a.IsConsistent == true)).ToList(),
                DiceRounds = rounds.Select(r => (LocalDay(r.RecordedAtUtc, zone), r.DistractorCount, r.RecallAccuracy)).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the profile answers and rounds for the key figures failed; their curves stay empty");
            return inputs;
        }
    }
}
