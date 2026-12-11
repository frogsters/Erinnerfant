using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

/// <summary>
/// Opens a database with the exact schema written by app version 1.2 (dumped from a device) and checks
/// that the current version upgrades it in place without losing data.
/// </summary>
public sealed class DatabaseUpgradeTests
{
    private static readonly string[] Version12Schema =
    [
        "CREATE TABLE \"Person\" (\"Id\" varchar(36) primary key not null, \"Name\" varchar, \"Relationship\" varchar, \"IsPrimaryUser\" integer)",
        "CREATE TABLE \"Event\" (\"Id\" varchar(36) primary key not null, \"Date\" bigint, \"Title\" varchar, \"Source\" integer, \"CreatedByPersonId\" varchar(36), \"HouseholdId\" varchar(36))",
        "CREATE INDEX \"Event_Date\" on \"Event\"(\"Date\")",
        "CREATE TABLE \"Appointment\" (\"Id\" varchar(36) primary key not null, \"DateTime\" bigint, \"Title\" varchar, \"Location\" varchar, \"IsConfirmed\" integer)",
        "CREATE TABLE \"RecallTask\" (\"Id\" varchar(36) primary key not null, \"EventId\" varchar(36), \"ScheduledFor\" bigint, \"Stage\" integer, \"Result\" integer, \"CompletedAt\" bigint)",
        "CREATE INDEX \"RecallTask_EventId\" on \"RecallTask\"(\"EventId\")",
        "CREATE INDEX \"RecallTask_ScheduledFor\" on \"RecallTask\"(\"ScheduledFor\")"
    ];

    [Fact]
    public async Task OpeningAVersion12Database_KeepsAllDataAndAddsTheNewTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v12-{Guid.NewGuid():N}.db3");
        var personId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var day = new DateTime(2026, 12, 1, 10, 0, 0);
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            foreach (var statement in Version12Schema)
            {
                await legacy.ExecuteAsync(statement);
            }

            await legacy.ExecuteAsync("INSERT INTO Person VALUES (?, ?, ?, ?)", personId.ToString(), "Maria", null, 1);
            await legacy.ExecuteAsync("INSERT INTO Event VALUES (?, ?, ?, ?, ?, ?)",
                eventId.ToString(), day.Ticks, "Arzttermin", (int)EventSource.Manual, personId.ToString(), null);
            await legacy.ExecuteAsync("INSERT INTO RecallTask VALUES (?, ?, ?, ?, ?, ?)",
                Guid.NewGuid().ToString(), eventId.ToString(), day.AddDays(1).Ticks, 0, null, null);
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                var person = await new PersonRepository(provider).GetPrimaryPersonAsync();
                Assert.Equal(personId, person?.Id);
                Assert.Equal(PersonRole.User, person?.Role);

                var database = new DatabaseService(provider);
                var evt = Assert.Single(await database.GetEventsForDateAsync(day));
                Assert.Equal("Arzttermin", evt.Title);
                Assert.Null(evt.SourceReferenceId);
                Assert.Null(evt.PersonId);
                Assert.Single(await database.GetDueRecallTasksAsync(day.AddDays(2)));

                var lists = new ListRepository(provider);
                await lists.SaveListAsync(new List { Id = Guid.NewGuid(), Title = "Einkauf", CreatedAt = day, CreatedByPersonId = personId });
                Assert.Single(await lists.GetListsAsync(isActive: true));

                Assert.Empty(await new FeatureFlagRepository(provider).GetPackagesAsync());

                var calls = new CallRecordRepository(provider);
                Assert.True(await calls.TryAddAsync(new CallRecord { Id = Guid.NewGuid(), ExternalCallId = "1", TimestampUtc = day }));
                Assert.NotNull(await calls.GetByExternalIdAsync("1"));
            }
        }
        finally
        {
            File.Delete(path);
        }
    }
}
