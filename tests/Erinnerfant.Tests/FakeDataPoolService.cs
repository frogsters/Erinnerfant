using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Tests;

/// <summary>An in-memory data pool returning the added entries of the requested days in chronological order.</summary>
internal sealed class FakeDataPoolService : IDataPoolService
{
    private readonly List<DataPoolEntry> _entries = new();

    public List<DataPoolRange> Ranges { get; } = new();

    public IReadOnlyList<DataPoolSourceKind> FailedSources { get; set; } = [];

    public Exception? Failure { get; set; }

    public Task? Gate { get; set; }

    public void Add(DateOnly day, string title, int hour) =>
        Add(new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Event,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = day.ToDateTime(new TimeOnly(hour, 0)),
            LocalTime = day.ToDateTime(new TimeOnly(hour, 0)),
            Title = title
        });

    public void Add(DataPoolEntry entry) => _entries.Add(entry);

    public Task<DataPoolResult> GetDayAsync(DateOnly day, CancellationToken cancellationToken = default) =>
        GetEntriesAsync(DataPoolRange.ForDay(day), null, cancellationToken);

    public async Task<DataPoolResult> GetEntriesAsync(
        DataPoolRange range,
        IReadOnlyCollection<DataPoolSourceKind>? sources = null,
        CancellationToken cancellationToken = default)
    {
        Ranges.Add(range);
        if (Gate is { } gate)
        {
            await gate;
        }

        if (Failure is not null)
        {
            throw Failure;
        }

        var entries = _entries.Where(e => range.Contains(e.Day)).OrderBy(e => e.LocalTime).ToList();
        return new DataPoolResult(entries, FailedSources);
    }

    public List<DataPoolContact> Contacts { get; } = new();

    public Task<IReadOnlyList<DataPoolContact>> GetContactsAsync(CancellationToken cancellationToken = default) =>
        Failure is not null ? Task.FromException<IReadOnlyList<DataPoolContact>>(Failure) : Task.FromResult<IReadOnlyList<DataPoolContact>>(Contacts.ToList());
}

/// <summary>Builds data pool entries of every kind for the diary tests.</summary>
internal static class DiaryEntries
{
    public static DataPoolEntry Create(
        DataPoolSourceKind kind,
        DateOnly day,
        string title,
        int hour,
        int minute = 0,
        CallDirection? direction = null,
        bool isVehicleTrip = false,
        bool hasTimeOfDay = true)
    {
        var local = day.ToDateTime(hasTimeOfDay ? new TimeOnly(hour, minute) : TimeOnly.MinValue);
        return new DataPoolEntry
        {
            Kind = kind,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = local,
            LocalTime = local,
            HasTimeOfDay = hasTimeOfDay,
            Title = title,
            CallDirection = kind == DataPoolSourceKind.Call ? direction ?? CallDirection.Incoming : null,
            IsVehicleTrip = isVehicleTrip
        };
    }
}
