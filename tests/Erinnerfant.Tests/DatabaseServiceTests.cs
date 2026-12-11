using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

public sealed class DatabaseServiceTests : IAsyncLifetime
{
    private static readonly DateTime Day = new(2026, 12, 11);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task GetEventBySourceReferenceAsync_MatchesSourceAndReference()
    {
        var referenceId = Guid.NewGuid();
        var listEvent = NewEvent(EventSource.List, referenceId);
        await _db.Database.SaveEventAsync(listEvent);
        await _db.Database.SaveEventAsync(NewEvent(EventSource.Manual, referenceId: null));

        var found = await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, referenceId);

        Assert.Equal(listEvent.Id, found?.Id);
        Assert.Null(await _db.Database.GetEventBySourceReferenceAsync(EventSource.Calendar, referenceId));
        Assert.Null(await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateEventAsync_ChangesTitleAndPersonAndKeepsRecallTasks()
    {
        var evt = NewEvent(EventSource.CallLog, Guid.NewGuid());
        await _db.Database.SaveEventAsync(evt);
        await _db.Database.SaveRecallTaskAsync(NewTask(evt.Id));
        var personId = Guid.NewGuid();

        evt.Title = "Telefonat mit Anna: Geburtstag";
        evt.PersonId = personId;
        await _db.Database.UpdateEventAsync(evt);

        var stored = await _db.Database.GetEventAsync(evt.Id);
        Assert.Equal("Telefonat mit Anna: Geburtstag", stored?.Title);
        Assert.Equal(personId, stored?.PersonId);
        Assert.Single(await _db.Database.GetDueRecallTasksAsync(Day.AddYears(1)));
    }

    [Fact]
    public async Task UpdateEventAsync_UnknownEvent_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _db.Database.UpdateEventAsync(NewEvent(EventSource.Manual, referenceId: null)));
    }

    [Fact]
    public async Task DeleteEventAsync_RemovesEventAndOnlyItsRecallTasks()
    {
        var removed = NewEvent(EventSource.List, Guid.NewGuid());
        var kept = NewEvent(EventSource.Manual, referenceId: null);
        await _db.Database.SaveEventAsync(removed);
        await _db.Database.SaveEventAsync(kept);
        await _db.Database.SaveRecallTaskAsync(NewTask(removed.Id));
        await _db.Database.SaveRecallTaskAsync(NewTask(kept.Id));

        await _db.Database.DeleteEventAsync(removed.Id);

        Assert.Null(await _db.Database.GetEventAsync(removed.Id));
        Assert.NotNull(await _db.Database.GetEventAsync(kept.Id));
        var tasks = await _db.Database.GetDueRecallTasksAsync(Day.AddDays(1));
        Assert.Equal(kept.Id, Assert.Single(tasks).EventId);
    }

    [Fact]
    public async Task OpeningADatabaseOfVersion12_KeepsEventsAndAddsNewColumnsAndTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v12-{Guid.NewGuid():N}.db3");
        var eventId = Guid.NewGuid();
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.ExecuteAsync(
                "CREATE TABLE \"Event\" (\"Id\" varchar(36) PRIMARY KEY NOT NULL, \"Date\" bigint, \"Title\" varchar, " +
                "\"Source\" integer, \"CreatedByPersonId\" varchar(36), \"HouseholdId\" varchar(36))");
            await legacy.ExecuteAsync(
                "INSERT INTO \"Event\" (Id, Date, Title, Source, CreatedByPersonId) VALUES (?, ?, ?, ?, ?)",
                eventId.ToString(), Day.Ticks, "Arzttermin", (int)EventSource.Manual, Guid.Empty.ToString());
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                var database = new DatabaseService(provider);
                var evt = await database.GetEventAsync(eventId);
                Assert.Equal("Arzttermin", evt?.Title);
                Assert.Null(evt!.SourceReferenceId);

                var lists = new ListRepository(provider);
                Assert.Empty(await lists.GetListsAsync(isActive: true));
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static Event NewEvent(EventSource source, Guid? referenceId) => new()
    {
        Id = Guid.NewGuid(),
        Date = Day,
        Title = "Ereignis",
        Source = source,
        SourceReferenceId = referenceId
    };

    private static RecallTask NewTask(Guid eventId) => new()
    {
        Id = Guid.NewGuid(),
        EventId = eventId,
        ScheduledFor = Day.AddDays(1)
    };
}
