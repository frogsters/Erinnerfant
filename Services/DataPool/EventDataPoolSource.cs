using Erinnerfant.Data;
using Erinnerfant.Models;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Data pool source of the logged <see cref="Event"/>s: typed or spoken entries, checked list entries and
/// call notes. Always read, since events are the core of the diary.
/// </summary>
public sealed class EventDataPoolSource : IDataPoolSource
{
    private readonly IDatabaseService _database;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventDataPoolSource"/> class.
    /// </summary>
    public EventDataPoolSource(IDatabaseService database, TimeProvider timeProvider)
    {
        _database = database;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public DataPoolSourceKind Kind => DataPoolSourceKind.Event;

    /// <inheritdoc />
    public string? RequiredFeature => null;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DataPoolEntry>> GetEntriesAsync(DataPoolRange range, CancellationToken cancellationToken = default)
    {
        var zone = _timeProvider.LocalTimeZone;
        var events = await _database.GetEventsAsync(range.StartLocal, range.EndLocal);
        return events.Select(evt => ToEntry(evt, zone)).ToList();
    }

    private static DataPoolEntry ToEntry(Event evt, TimeZoneInfo zone)
    {
        var day = evt.Date.Date;
        var hasTime = evt.LoggedAtUtc is not null;
        var local = evt.LoggedAtUtc is { } loggedAtUtc ? DataPoolTime.ToLocal(loggedAtUtc, zone) : day;

        return new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Event,
            SourceEntityId = evt.Id,
            TimestampUtc = evt.LoggedAtUtc is { } utc ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : DataPoolTime.ToUtc(day, zone),

            // The stored day wins, so an event never moves to another day of the diary.
            LocalTime = local.Date == day ? local : day,
            HasTimeOfDay = hasTime && local.Date == day,
            Title = evt.Title,
            EventSource = evt.Source,
            IsExcludedFromScoring = evt.IsExcludedFromScoring,
            RelatedCallId = evt.Source == Models.EventSource.CallLog ? evt.SourceReferenceId : null
        };
    }
}
