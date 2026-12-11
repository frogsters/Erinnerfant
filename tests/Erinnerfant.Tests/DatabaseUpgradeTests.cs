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
                Assert.Null(evt.LoggedAtUtc);

                // The spaced recall is gone (#19), but its table and rows stay untouched.
                var connection = await provider.GetConnectionAsync();
                Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM RecallTask"));
                await database.DeleteEventAsync(evt.Id);
                Assert.Empty(await database.GetEventsForDateAsync(day));

                var lists = new ListRepository(provider);
                await lists.SaveListAsync(new List { Id = Guid.NewGuid(), Title = "Einkauf", CreatedAt = day, CreatedByPersonId = personId });
                Assert.Single(await lists.GetListsAsync(isActive: true));

                Assert.Empty(await new FeatureFlagRepository(provider).GetPackagesAsync());

                var calls = new CallRecordRepository(provider);
                Assert.True(await calls.TryAddAsync(new CallRecord { Id = Guid.NewGuid(), ExternalCallId = "1", TimestampUtc = day }));
                Assert.NotNull(await calls.GetByExternalIdAsync("1"));

                await AssertPlaceTablesWorkAsync(provider, day);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpeningAVersion14Database_KeepsCallsAndListsAndAddsThePlaceTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v14-{Guid.NewGuid():N}.db3");
        var day = new DateTime(2026, 12, 10, 18, 0, 0);
        var callId = Guid.NewGuid();
        try
        {
            // The 1.4 schema: every table of the current models except the ones added for places (#14).
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.CreateTablesAsync(CreateFlags.None, typeof(Person), typeof(Event), typeof(Appointment), typeof(List));
            await legacy.CreateTablesAsync(CreateFlags.None, typeof(ListItem), typeof(FeaturePackage), typeof(FeatureFlag), typeof(CallRecord));
            await CreateRecallTaskTableAsync(legacy);
            await legacy.InsertAsync(new CallRecord { Id = callId, ExternalCallId = "42", ContactName = "Anna", TimestampUtc = day });
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                Assert.Equal(callId, (await new CallRecordRepository(provider).GetByExternalIdAsync("42"))?.Id);
                await AssertPlaceTablesWorkAsync(provider, day);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task OpeningADatabaseWithPlaces_KeepsPlacesAndCallsAndAddsTheContactTables()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v15-{Guid.NewGuid():N}.db3");
        var day = new DateTime(2026, 12, 11, 12, 0, 0);
        var placeId = Guid.NewGuid();
        try
        {
            // The schema after the places (#14): every table of the current models except the contact tables (#18).
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.CreateTablesAsync(CreateFlags.None, typeof(Person), typeof(Event), typeof(Appointment), typeof(List));
            await legacy.CreateTablesAsync(CreateFlags.None, typeof(ListItem), typeof(FeaturePackage), typeof(FeatureFlag), typeof(CallRecord), typeof(Place));
            await CreateRecallTaskTableAsync(legacy);
            await legacy.InsertAsync(new CallRecord { Id = Guid.NewGuid(), ExternalCallId = "7", PhoneNumber = "+43 664 1234567", TimestampUtc = day });
            await legacy.InsertAsync(new Place { Id = placeId, Name = "Zuhause", CreatedAtUtc = day });
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                Assert.NotNull(await new CallRecordRepository(provider).GetByExternalIdAsync("7"));
                Assert.Equal("Zuhause", (await new PlaceRepository(provider).GetPlaceAsync(placeId))?.Name);

                var contacts = new ContactRepository(provider);
                Assert.Empty(await contacts.GetContactsAsync());
                var contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = "lookup-1", DisplayName = "Mama", CreatedAtUtc = day, UpdatedAtUtc = day };
                await contacts.ApplySyncAsync(
                    [new SocialContactDetails(contact, [new ContactPhoneNumber { Id = Guid.NewGuid(), ContactId = contact.Id, Number = "0664 1234567", MatchKey = "1234567" }])],
                    []);
                var loaded = Assert.Single(await contacts.GetContactsAsync());
                Assert.True(loaded.IsActive);
                Assert.Null(loaded.Group);
                Assert.Equal(ContactImportance.Unmarked, loaded.Importance);
                Assert.Single(await contacts.FindPhoneNumbersAsync(["1234567"]));
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async Task AssertPlaceTablesWorkAsync(ISqliteConnectionProvider provider, DateTime day)
    {
        var settings = await new PlaceTrackingSettingsStore(provider).GetAsync();
        Assert.False(settings.IsTrackingEnabled);
        Assert.Equal(RawDataRetention.TwentyFourMonths, settings.Retention);

        var places = new PlaceRepository(provider);
        Assert.Empty(await places.GetPlacesAsync(includeDismissed: true));
        await places.SavePlaceAsync(new Place { Id = Guid.NewGuid(), Name = "Zuhause", Latitude = 48.2, Longitude = 16.4, CreatedAtUtc = day });
        Assert.Single(await places.GetPlacesAsync());

        var history = new LocationHistoryRepository(provider);
        await history.AddSampleAsync(new LocationSample { Id = Guid.NewGuid(), TimestampUtc = day, Latitude = 48.2, Longitude = 16.4 });
        Assert.Single(await history.GetSamplesAsync(day, 10));
        Assert.Empty(await history.GetOpenTripsAsync());
    }

    /// <summary>Creates the table of the spaced recall removed in issue #19, as written by versions up to 1.4.</summary>
    private static async Task CreateRecallTaskTableAsync(SQLiteAsyncConnection connection)
    {
        foreach (var statement in Version12Schema.Where(s => s.Contains("RecallTask", StringComparison.Ordinal)))
        {
            await connection.ExecuteAsync(statement);
        }
    }
}
