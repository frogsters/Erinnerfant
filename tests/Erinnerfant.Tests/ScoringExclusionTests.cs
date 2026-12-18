using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

/// <summary>The soft-exclude flag of stored records (issues #22 and #26): set, cleared, migrated and visible in the pool.</summary>
public sealed class ScoringExclusionTests : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2026, 12, 11);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero));

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public void NewRecords_CountForScoringByDefault()
    {
        Assert.False(new Event().IsExcludedFromScoring);
        Assert.False(new CallRecord().IsExcludedFromScoring);
        Assert.False(new PlaceVisit().IsExcludedFromScoring);
        Assert.False(new DriveTrip().IsExcludedFromScoring);
    }

    [Fact]
    public async Task ExcludingACall_KeepsTheRawRecordAndCanBeUndone()
    {
        var call = new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "0664 1234567", DurationSeconds = 95, TimestampUtc = _time.Now.UtcDateTime };
        await _db.Calls.SaveAsync(call);

        Assert.True(await _db.ScoringExclusions.SetExcludedAsync(ScoredRecordKind.Call, call.Id, isExcluded: true));
        var excluded = await _db.Calls.GetAsync(call.Id);
        Assert.NotNull(excluded);
        Assert.True(excluded.IsExcludedFromScoring);
        Assert.Equal(95, excluded.DurationSeconds);

        Assert.True(await _db.ScoringExclusions.SetExcludedAsync(ScoredRecordKind.Call, call.Id, isExcluded: false));
        Assert.False((await _db.Calls.GetAsync(call.Id))!.IsExcludedFromScoring);
    }

    [Fact]
    public async Task ExcludingAnEvent_IsStored()
    {
        var evt = new Event { Id = Guid.NewGuid(), Date = Day.ToDateTime(TimeOnly.MinValue), Title = "Kuchen gebacken" };
        await _db.Database.SaveEventAsync(evt);

        Assert.True(await _db.ScoringExclusions.SetExcludedAsync(ScoredRecordKind.Event, evt.Id, isExcluded: true));

        Assert.True((await _db.Database.GetEventAsync(evt.Id))!.IsExcludedFromScoring);
    }

    [Fact]
    public async Task ExcludingTheVisitOfATrip_AlsoExcludesTheTrip()
    {
        var trip = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = _time.Now.UtcDateTime.AddHours(-1), EndedAtUtc = _time.Now.UtcDateTime };
        await _db.History.SaveTripAsync(trip);
        var visit = new PlaceVisit { Id = Guid.NewGuid(), DriveTripId = trip.Id, ArrivedAtUtc = trip.StartedAtUtc, DepartedAtUtc = trip.EndedAtUtc.Value };
        await _db.Places.SaveVisitAsync(visit, cluster: null, place: null);

        Assert.True(await _db.ScoringExclusions.SetExcludedAsync(ScoredRecordKind.PlaceVisit, visit.Id, isExcluded: true));

        Assert.True((await _db.History.GetTripAsync(trip.Id))!.IsExcludedFromScoring);
    }

    [Fact]
    public async Task UnknownRecords_AreReportedAsMissing()
    {
        Assert.False(await _db.ScoringExclusions.SetExcludedAsync(ScoredRecordKind.DriveTrip, Guid.NewGuid(), isExcluded: true));
    }

    [Fact]
    public async Task ExcludedRecords_StayInTheDataPoolButAreFlagged()
    {
        var kept = new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "1", DurationSeconds = 70, Direction = CallDirection.Outgoing, TimestampUtc = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc) };
        var excluded = new CallRecord { Id = Guid.NewGuid(), PhoneNumber = "2", DurationSeconds = 70, Direction = CallDirection.Outgoing, TimestampUtc = new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc) };
        await _db.Calls.SaveAsync(kept);
        await _db.Calls.SaveAsync(excluded);
        var features = new FakeFeatureFlagService();
        var service = new ScoringExclusionService(_db.ScoringExclusions, NullLogger<ScoringExclusionService>.Instance);
        var source = new CallDataPoolSource(_db.Calls, _db.People, _db.Contacts, features, _time, new FakeSettingsService(), NullLogger<CallDataPoolSource>.Instance);
        var entry = (await source.GetEntriesAsync(DataPoolRange.ForDay(Day))).Single(e => e.SourceEntityId == excluded.Id);

        Assert.True(service.CanExclude(entry));
        Assert.True(await service.SetExcludedAsync(entry, isExcluded: true));

        var entries = await source.GetEntriesAsync(DataPoolRange.ForDay(Day));
        Assert.Equal(2, entries.Count);
        Assert.True(entries.Single(e => e.SourceEntityId == excluded.Id).IsExcludedFromScoring);
        Assert.False(entries.Single(e => e.SourceEntityId == kept.Id).IsExcludedFromScoring);
    }

    [Fact]
    public async Task Appointments_CannotBeExcluded()
    {
        var service = new ScoringExclusionService(_db.ScoringExclusions, NullLogger<ScoringExclusionService>.Instance);
        var appointment = new DataPoolEntry
        {
            Kind = DataPoolSourceKind.Appointment,
            SourceEntityId = Guid.NewGuid(),
            TimestampUtc = _time.Now.UtcDateTime,
            LocalTime = _time.Now.DateTime,
            Title = "Arzt"
        };

        Assert.False(service.CanExclude(appointment));
        Assert.False(await service.SetExcludedAsync(appointment, isExcluded: true));
    }

    [Fact]
    public async Task OpeningADatabaseWithoutTheFlag_KeepsAllRecordsAndIncludesThem()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-v17-scoring-{Guid.NewGuid():N}.db3");
        var callId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.ExecuteAsync(
                "CREATE TABLE \"CallRecord\" (\"Id\" varchar(36) PRIMARY KEY NOT NULL, \"ExternalCallId\" varchar, \"PhoneNumber\" varchar, " +
                "\"ContactName\" varchar, \"DurationSeconds\" integer, \"Direction\" integer, \"TimestampUtc\" bigint, \"PersonId\" varchar(36), \"NotifiedAtUtc\" bigint)");
            await legacy.ExecuteAsync(
                "INSERT INTO \"CallRecord\" (Id, PhoneNumber, DurationSeconds, Direction, TimestampUtc) VALUES (?, ?, ?, ?, ?)",
                callId.ToString(), "0664 1234567", 120, (int)CallDirection.Outgoing, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc).Ticks);
            await legacy.ExecuteAsync(
                "CREATE TABLE \"DriveTrip\" (\"Id\" varchar(36) PRIMARY KEY NOT NULL, \"StartedAtUtc\" bigint, \"EndedAtUtc\" bigint, \"Trigger\" integer, \"VehiclePlaceId\" varchar(36))");
            await legacy.ExecuteAsync(
                "INSERT INTO \"DriveTrip\" (Id, StartedAtUtc, Trigger) VALUES (?, ?, ?)",
                tripId.ToString(), new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc).Ticks, 0);
            await legacy.CloseAsync();

            var provider = new SqliteConnectionProvider(new DatabaseOptions(path), NullLogger<SqliteConnectionProvider>.Instance);
            await using (provider)
            {
                var call = await new CallRecordRepository(provider).GetAsync(callId);
                Assert.NotNull(call);
                Assert.Equal(120, call.DurationSeconds);
                Assert.False(call.IsExcludedFromScoring);
                Assert.NotNull(await new LocationHistoryRepository(provider).GetTripAsync(tripId));

                var db = await provider.GetConnectionAsync();
                foreach (var table in new[] { "CallRecord", "DriveTrip", "Event", "PlaceVisit" })
                {
                    Assert.Equal(0, await db.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table} WHERE IsExcludedFromScoring IS NULL"));
                }
            }
        }
        finally
        {
            File.Delete(path);
        }
    }
}
