using Erinnerfant.Data;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Default <see cref="IDataPoolService"/>: reads all enabled <see cref="IDataPoolSource"/>s concurrently,
/// isolates failing ones, merges call notes into their calls and orders the entries chronologically.
/// </summary>
public sealed class DataPoolService : IDataPoolService
{
    private readonly IReadOnlyList<IDataPoolSource> _sources;
    private readonly IContactRepository _contacts;
    private readonly IFeatureFlagService _features;
    private readonly ILogger<DataPoolService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataPoolService"/> class.
    /// </summary>
    public DataPoolService(
        IEnumerable<IDataPoolSource> sources,
        IContactRepository contacts,
        IFeatureFlagService features,
        ILogger<DataPoolService> logger)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sources = sources.ToList();
        _contacts = contacts;
        _features = features;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<DataPoolResult> GetDayAsync(DateOnly day, CancellationToken cancellationToken = default) =>
        GetEntriesAsync(DataPoolRange.ForDay(day), sources: null, cancellationToken);

    /// <inheritdoc />
    public async Task<DataPoolResult> GetEntriesAsync(
        DataPoolRange range,
        IReadOnlyCollection<DataPoolSourceKind>? sources = null,
        CancellationToken cancellationToken = default)
    {
        var active = _sources
            .Where(s => sources is null || sources.Contains(s.Kind))
            .Where(s => s.RequiredFeature is null || _features.IsEnabled(s.RequiredFeature))
            .ToList();
        if (active.Count == 0)
        {
            return DataPoolResult.Empty;
        }

        var results = await Task.WhenAll(active.Select(s => ReadSafeAsync(s, range, cancellationToken)));

        var entries = results
            .Where(r => r.Entries is not null)
            .SelectMany(r => r.Entries!)
            .Where(e => range.Contains(e.Day));
        var failed = results.Where(r => r.Entries is null).Select(r => r.Kind).Distinct().ToList();

        return new DataPoolResult(Order(MergeCallNotes(entries.ToList())), failed);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DataPoolContact>> GetContactsAsync(CancellationToken cancellationToken = default)
    {
        if (!_features.IsEnabled(FeatureNames.Contacts))
        {
            return [];
        }

        try
        {
            var contacts = await _contacts.GetContactsAsync();
            return contacts.Select(DataPoolContact.FromContact).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the contacts for the data pool failed");
            return [];
        }
    }

    /// <summary>
    /// A note on a call is shown on the call itself: the call entry takes the note as its detail and the
    /// separate note event is dropped. Notes whose call is not in the pool stay events.
    /// </summary>
    private static IEnumerable<DataPoolEntry> MergeCallNotes(IReadOnlyList<DataPoolEntry> entries)
    {
        var notesByCall = entries
            .Where(e => e.Kind == DataPoolSourceKind.Event && e.RelatedCallId is not null)
            .GroupBy(e => e.RelatedCallId!.Value)
            .ToDictionary(g => g.Key, g => g.First());
        var callIds = entries
            .Where(e => e.Kind == DataPoolSourceKind.Call)
            .Select(e => e.SourceEntityId)
            .ToHashSet();

        foreach (var entry in entries)
        {
            if (entry.Kind == DataPoolSourceKind.Event && entry.RelatedCallId is { } callId && callIds.Contains(callId))
            {
                continue;
            }

            if (entry.Kind == DataPoolSourceKind.Call && notesByCall.TryGetValue(entry.SourceEntityId, out var note))
            {
                yield return entry with { Detail = note.Title };
                continue;
            }

            yield return entry;
        }
    }

    private static IReadOnlyList<DataPoolEntry> Order(IEnumerable<DataPoolEntry> entries) =>
        entries
            .OrderBy(e => e.LocalTime)
            .ThenBy(e => e.HasTimeOfDay)
            .ThenBy(e => e.Kind)
            .ThenBy(e => e.Title, StringComparer.CurrentCulture)
            .ToList();

    private async Task<(DataPoolSourceKind Kind, IReadOnlyList<DataPoolEntry>? Entries)> ReadSafeAsync(
        IDataPoolSource source,
        DataPoolRange range,
        CancellationToken cancellationToken)
    {
        try
        {
            return (source.Kind, await source.GetEntriesAsync(range, cancellationToken));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // One unavailable source must never take the whole diary down.
            _logger.LogError(ex, "Reading the {Source} entries from {From} to {To} failed", source.Kind, range.From, range.To);
            return (source.Kind, null);
        }
    }
}
