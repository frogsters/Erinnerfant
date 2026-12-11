using Erinnerfant.Models;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class RawDataRetentionTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(Now));
    private readonly RawDataRetentionService _service;

    public RawDataRetentionTests()
    {
        _service = new RawDataRetentionService(_db.History, _db.TrackingSettings, _time, NullLogger<RawDataRetentionService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public void Default_IsTwentyFourMonths_AndTheChoicesAre12_24_36()
    {
        Assert.Equal(RawDataRetention.TwentyFourMonths, RawDataRetentionPolicy.Default);
        Assert.Equal(new[] { 12, 24, 36 }, RawDataRetentionPolicy.Choices.Select(c => (int)c));
        Assert.Equal(RawDataRetention.TwentyFourMonths, new PlaceTrackingSettings().Retention);
    }

    [Theory]
    [InlineData(RawDataRetention.TwelveMonths, 2025, 12, 11)]
    [InlineData(RawDataRetention.TwentyFourMonths, 2024, 12, 11)]
    [InlineData(RawDataRetention.ThirtySixMonths, 2023, 12, 11)]
    [InlineData((RawDataRetention)7, 2024, 12, 11)]
    public void Cutoff_LiesTheRetentionInMonthsBack(RawDataRetention retention, int year, int month, int day) =>
        Assert.Equal(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc), RawDataRetentionPolicy.GetCutoffUtc(Now, retention));

    [Fact]
    public void PurgeIsDue_OnceADay()
    {
        Assert.True(RawDataRetentionPolicy.IsPurgeDue(null, Now));
        Assert.False(RawDataRetentionPolicy.IsPurgeDue(Now.AddHours(-23), Now));
        Assert.True(RawDataRetentionPolicy.IsPurgeDue(Now.AddDays(-1), Now));
        Assert.True(RawDataRetentionPolicy.IsPurgeDue(Now.AddDays(2), Now));
    }

    [Theory]
    [InlineData(RawDataRetention.TwelveMonths, 1)]
    [InlineData(RawDataRetention.TwentyFourMonths, 2)]
    [InlineData(RawDataRetention.ThirtySixMonths, 3)]
    public async Task Purge_DeletesTripsOlderThanTheRetention(RawDataRetention retention, int keptTrips)
    {
        await _db.TrackingSettings.UpdateAsync(s => s.Retention = retention);
        foreach (var monthsAgo in new[] { 6, 18, 30, 42 })
        {
            await AddTripAsync(Now.AddMonths(-monthsAgo));
        }

        var purged = await _service.PurgeAsync();

        Assert.Equal(4 - keptTrips, purged);
        Assert.Equal(keptTrips, (await _db.History.GetTripsAsync()).Count);
    }

    [Fact]
    public async Task Purge_KeepsPlacesClustersVisitsAndVisitCounts()
    {
        var old = Now.AddMonths(-30);
        var vehicle = new Place { Id = Guid.NewGuid(), Name = "Auto", Source = PlaceSource.Vehicle, VisitCount = 1, LastVisitUtc = old, CreatedAtUtc = old };
        var billa = PlaceRepositoryTests.NewPlace("Billa", PlaceSource.AutoDetected, PlaceStatus.Active);
        billa.VisitCount = 3;
        var cluster = new LocationCluster { Id = Guid.NewGuid(), PlaceId = billa.Id, VisitCount = 3, FirstVisitUtc = old, LastVisitUtc = old };
        var trip = await AddTripAsync(old, vehicle.Id);
        await _db.Places.SaveVisitAsync(new PlaceVisit { Id = Guid.NewGuid(), ClusterId = cluster.Id, PlaceId = billa.Id, ArrivedAtUtc = old, DepartedAtUtc = old.AddMinutes(20) }, cluster, billa);
        await _db.Places.SaveVisitAsync(new PlaceVisit { Id = Guid.NewGuid(), PlaceId = vehicle.Id, DriveTripId = trip.Id, ArrivedAtUtc = old, DepartedAtUtc = old.AddMinutes(30) }, null, vehicle);

        Assert.Equal(1, await _service.PurgeAsync());

        Assert.Empty(await _db.History.GetTripsAsync());
        Assert.Empty(await _db.History.GetTripSamplesAsync(trip.Id));
        Assert.Equal(3, (await _db.Places.GetPlaceAsync(billa.Id))?.VisitCount);
        Assert.Equal(1, (await _db.Places.GetPlaceAsync(vehicle.Id))?.VisitCount);
        Assert.Equal(3, Assert.Single(await _db.Places.GetClustersAsync()).VisitCount);
        var visits = await _db.Places.GetVisitsAsync(DateTime.MinValue, DateTime.MaxValue);
        Assert.Equal(2, visits.Count);
        Assert.All(visits, v => Assert.Null(v.DriveTripId));
    }

    [Fact]
    public async Task PurgeIfDue_RunsAtMostOnceADayAndRemembersTheTime()
    {
        await AddTripAsync(Now.AddMonths(-30));

        Assert.Equal(1, await _service.PurgeIfDueAsync());
        Assert.Equal(Now.Ticks, (await _db.TrackingSettings.GetAsync()).LastPurgeUtc?.Ticks);

        await AddTripAsync(Now.AddMonths(-30));
        _time.Now = _time.Now.AddHours(5);
        Assert.Equal(0, await _service.PurgeIfDueAsync());

        _time.Now = _time.Now.AddDays(1);
        Assert.Equal(1, await _service.PurgeIfDueAsync());
    }

    private async Task<DriveTrip> AddTripAsync(DateTime startedAtUtc, Guid? vehicleId = null)
    {
        var trip = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = startedAtUtc, EndedAtUtc = startedAtUtc.AddMinutes(30), VehiclePlaceId = vehicleId };
        await _db.History.SaveTripAsync(trip);
        await _db.History.AddSampleAsync(LocationHistoryRepositoryTests.Sample(startedAtUtc.AddMinutes(1), trip.Id));
        return trip;
    }
}
