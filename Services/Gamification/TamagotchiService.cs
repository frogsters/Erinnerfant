using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Gamification;

/// <summary>
/// Counts the everyday activity of the rolling window from the data pool and the game history (issue #31). Entries the
/// admin excluded from scoring never count; of the games only the time played counts, never the score or accuracy.
/// </summary>
public sealed class TamagotchiService : ITamagotchiService
{
    private static readonly DataPoolSourceKind[] PoolSources = [DataPoolSourceKind.Call, DataPoolSourceKind.Place, DataPoolSourceKind.Event];

    private readonly IDataPoolService _dataPool;
    private readonly IScoreRepository _scores;
    private readonly IFeatureFlagService _features;
    private readonly ISettingsService _settings;
    private readonly TimeProvider _timeProvider;
    private readonly TamagotchiOptions _options;
    private readonly ILogger<TamagotchiService> _logger;
    private readonly IDemoModeService? _demo;
    private readonly ICardService? _cards;

    /// <summary>
    /// Initializes a new instance of the <see cref="TamagotchiService"/> class.
    /// </summary>
    /// <param name="dataPool">The everyday activity.</param>
    /// <param name="scores">The game history.</param>
    /// <param name="features">The enabled features.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="options">The real window and targets.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="demo">The demo mode, which switches to <see cref="TamagotchiOptions.DemoMode"/> (issue #33).</param>
    /// <param name="cards">The task cards, whose old open ones cap the mood (issue #111); without them no task caps it.</param>
    public TamagotchiService(
        IDataPoolService dataPool,
        IScoreRepository scores,
        IFeatureFlagService features,
        ISettingsService settings,
        TimeProvider timeProvider,
        TamagotchiOptions options,
        ILogger<TamagotchiService> logger,
        IDemoModeService? demo = null,
        ICardService? cards = null)
    {
        _cards = cards;
        _demo = demo;
        _dataPool = dataPool;
        _scores = scores;
        _features = features;
        _settings = settings;
        _timeProvider = timeProvider;
        _options = options;
        _logger = logger;
    }

    /// <summary>Gets a value indicating whether a diary entry was documented by the senior, not imported from the calendar.</summary>
    public static bool IsDocumentedDiaryEntry(DataPoolEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind == DataPoolSourceKind.Event && entry.IsScorable && entry.EventSource != EventSource.Calendar;
    }

    /// <summary>Gets a value indicating whether a place entry is a recognized visit or a plausible trip that counts.</summary>
    public static bool IsRecognizedPlace(DataPoolEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind == DataPoolSourceKind.Place && entry.IsScorable;
    }

    /// <inheritdoc />
    public async Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var settings = _settings.Current;
        var options = _demo?.IsEnabled == true ? TamagotchiOptions.DemoMode : _options;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var windowStartUtc = nowUtc - options.Window;
        var available = GetEnabledCategories();

        var zone = _timeProvider.LocalTimeZone;
        var range = new DataPoolRange(
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(windowStartUtc, zone)),
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, zone)));
        var pool = await _dataPool.GetEntriesAsync(range, PoolSources, cancellationToken).ConfigureAwait(false);
        foreach (var failed in pool.FailedSources)
        {
            _logger.LogWarning("The data pool source {Source} could not be read; it does not count for the elephant", failed);
            available.Remove(failed switch
            {
                DataPoolSourceKind.Call => TamagotchiCategory.Calls,
                DataPoolSourceKind.Place => TamagotchiCategory.Places,
                _ => TamagotchiCategory.Diary
            });
        }

        var entries = pool.Entries.Where(e => e.TimestampUtc >= windowStartUtc && e.TimestampUtc <= nowUtc).ToList();
        var activity = new TamagotchiActivity(
            CallsCount: entries.Count(e => ContactReminderCardProducer.CountsAsContacted(e, settings.MinimumCallSeconds)),
            PlacesCount: entries.Count(IsRecognizedPlace),
            DiaryCount: entries.Count(IsDocumentedDiaryEntry),
            GameMinutes: await GetGameMinutesAsync(windowStartUtc, nowUtc, available).ConfigureAwait(false));

        var oldOpenTasks = await CountOldOpenTasksAsync(windowStartUtc, nowUtc).ConfigureAwait(false);
        return TamagotchiMoodCalculator.Calculate(activity, available, options, settings.TamagotchiAllowGrumpyMood, oldOpenTasks);
    }

    /// <summary>
    /// Counts the tasks that are still open on the tasks page and were first published before the window (issue #111).
    /// Completed, dismissed and still parked tasks are not visible and do not count; a parked task that returned counts.
    /// </summary>
    private async Task<int> CountOldOpenTasksAsync(DateTime windowStartUtc, DateTime nowUtc)
    {
        if (_cards is null)
        {
            return 0;
        }

        try
        {
            var visible = await _cards.GetVisibleCardsAsync().ConfigureAwait(false);
            return visible.Count(c => c.CreatedAtUtc < windowStartUtc && c.IsVisibleAt(nowUtc));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the open tasks failed; old tasks do not cap the elephant's mood");
            return 0;
        }
    }

    private HashSet<TamagotchiCategory> GetEnabledCategories()
    {
        var categories = new HashSet<TamagotchiCategory>();
        if (_features.IsEnabled(FeatureNames.CallLog) && _features.IsEnabled(FeatureNames.Contacts))
        {
            categories.Add(TamagotchiCategory.Calls);
        }

        if (_features.IsEnabled(FeatureNames.Places))
        {
            categories.Add(TamagotchiCategory.Places);
        }

        if (_features.IsEnabled(FeatureNames.DailyLog))
        {
            categories.Add(TamagotchiCategory.Diary);
        }

        if (_features.IsEnabled(FeatureNames.Games))
        {
            categories.Add(TamagotchiCategory.Games);
        }

        return categories;
    }

    /// <summary>Sums the time of the game rounds in the window; their scores are deliberately never read.</summary>
    private async Task<double> GetGameMinutesAsync(DateTime windowStartUtc, DateTime nowUtc, HashSet<TamagotchiCategory> available)
    {
        if (!available.Contains(TamagotchiCategory.Games))
        {
            return 0;
        }

        try
        {
            var rounds = await _scores.GetScoresAsync(windowStartUtc).ConfigureAwait(false);
            return rounds
                .Where(r => r.SourceType != ScoreSourceType.DiaryInteraction && r.RecordedAtUtc <= nowUtc && r.DurationSeconds > 0)
                .Sum(r => r.DurationSeconds) / 60d;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the game history failed; the play time does not count for the elephant");
            available.Remove(TamagotchiCategory.Games);
            return 0;
        }
    }
}
