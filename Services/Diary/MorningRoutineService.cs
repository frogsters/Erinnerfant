using System.Globalization;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Diary;

/// <summary>Default <see cref="IMorningRoutineService"/> on the data pool and the diary summary.</summary>
public sealed class MorningRoutineService : IMorningRoutineService
{
    /// <summary>The highlights shown per period.</summary>
    public const int HighlightsPerPeriod = 3;

    /// <summary>The days of the review, yesterday included.</summary>
    public const int LookBackDays = 7;

    private readonly IDataPoolService _pool;
    private readonly IDiarySummaryBuilder _summaries;
    private readonly IMorningRoutineStateStore _state;
    private readonly ICardService _cards;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MorningRoutineService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MorningRoutineService"/> class.
    /// </summary>
    public MorningRoutineService(
        IDataPoolService pool,
        IDiarySummaryBuilder summaries,
        IMorningRoutineStateStore state,
        ICardService cards,
        TimeProvider timeProvider,
        ILogger<MorningRoutineService> logger)
    {
        _pool = pool;
        _summaries = summaries;
        _state = state;
        _cards = cards;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Gets the source key of the morning card of a local day.</summary>
    public static string CreateSourceKey(DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"morning-routine:{day:yyyy-MM-dd}");

    /// <inheritdoc />
    public async Task<MorningRoutineReview> GetReviewAsync(CancellationToken cancellationToken = default)
    {
        var today = Today;
        var yesterday = today.AddDays(-1);
        IReadOnlyList<DataPoolEntry> entries = [];
        var isIncomplete = false;
        try
        {
            var result = await _pool.GetEntriesAsync(new DataPoolRange(today.AddDays(-LookBackDays), yesterday), cancellationToken: cancellationToken).ConfigureAwait(false);
            entries = result.Entries;
            isIncomplete = !result.IsComplete;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The review stays calm: an unreadable diary shows like an empty one with a hint.
            _logger.LogError(ex, "Reading the diary for the morning review failed");
            isIncomplete = true;
        }

        var yesterdayEntries = entries.Where(e => e.Day == yesterday).ToList();
        return new MorningRoutineReview(
            today,
            _summaries.Build(yesterday, today, yesterdayEntries),
            _summaries.SelectHighlights(yesterdayEntries, HighlightsPerPeriod),
            _summaries.SelectHighlights(entries.Where(e => e.Day < yesterday).ToList(), HighlightsPerPeriod),
            IsCompleted(today),
            isIncomplete);
    }

    /// <inheritdoc />
    public bool IsCompleted(DateOnly day) => _state.LastCompletedDay == day;

    /// <inheritdoc />
    public async Task MarkCompletedAsync(DateOnly day, CancellationToken cancellationToken = default)
    {
        _state.LastCompletedDay = day;
        var card = await _cards.FindBySourceKeyAsync(CreateSourceKey(day)).ConfigureAwait(false);
        if (card is { Status: not Models.ProactiveCardStatus.Completed })
        {
            await _cards.CompleteAsync(card.Id).ConfigureAwait(false);
        }
    }
}
