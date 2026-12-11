using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class LocationHistoryRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task GetSamples_ReturnsSamplesFromTheGivenTimeInOrderUpToTheLimit()
    {
        for (var minute = 4; minute >= 0; minute--)
        {
            await _db.History.AddSampleAsync(Sample(Start.AddMinutes(minute)));
        }

        var samples = await _db.History.GetSamplesAsync(Start.AddMinutes(1), maxCount: 3);

        Assert.Equal(new[] { 1, 2, 3 }, samples.Select(s => (int)(s.TimestampUtc - Start).TotalMinutes));
    }

    [Fact]
    public async Task Sample_RoundTripsAllFields()
    {
        var tripId = Guid.NewGuid();
        var sample = Sample(Start, tripId);
        sample.AccuracyMeters = 12.5;
        sample.SpeedMetersPerSecond = 13.9;

        await _db.History.AddSampleAsync(sample);
        var loaded = Assert.Single(await _db.History.GetTripSamplesAsync(tripId));

        Assert.Equal(sample.Latitude, loaded.Latitude);
        Assert.Equal(sample.Longitude, loaded.Longitude);
        Assert.Equal(12.5, loaded.AccuracyMeters);
        Assert.Equal(13.9, loaded.SpeedMetersPerSecond);
    }

    [Fact]
    public async Task Trips_SaveUpdateAndListOpenTrips()
    {
        var open = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Start, Trigger = DriveTripTrigger.Bluetooth };
        var ended = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Start.AddHours(-2), EndedAtUtc = Start.AddHours(-1), Trigger = DriveTripTrigger.Motion };
        await _db.History.SaveTripAsync(open);
        await _db.History.SaveTripAsync(ended);

        Assert.Equal(open.Id, Assert.Single(await _db.History.GetOpenTripsAsync()).Id);
        Assert.Equal(new[] { ended.Id, open.Id }, (await _db.History.GetTripsAsync()).Select(t => t.Id));

        open.EndedAtUtc = Start.AddMinutes(25);
        await _db.History.SaveTripAsync(open);

        Assert.Empty(await _db.History.GetOpenTripsAsync());
        Assert.Equal(DriveTripTrigger.Bluetooth, (await _db.History.GetTripAsync(open.Id))?.Trigger);
    }

    [Fact]
    public async Task Purge_DeletesOnlyExpiredTripsWithTheirSamplesAndKeepsVisits()
    {
        var cutoff = Start;
        var expired = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = cutoff.AddDays(-2), EndedAtUtc = cutoff.AddDays(-1) };
        var recent = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = cutoff.AddDays(1), EndedAtUtc = cutoff.AddDays(1).AddHours(1) };
        var running = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = cutoff.AddDays(-3) };
        foreach (var trip in new[] { expired, recent, running })
        {
            await _db.History.SaveTripAsync(trip);
            await _db.History.AddSampleAsync(Sample(trip.StartedAtUtc, trip.Id));
        }

        var stationary = Sample(cutoff.AddDays(-5));
        await _db.History.AddSampleAsync(stationary);
        var visit = new PlaceVisit { Id = Guid.NewGuid(), DriveTripId = expired.Id, ArrivedAtUtc = expired.StartedAtUtc, DepartedAtUtc = expired.EndedAtUtc!.Value };
        await _db.Places.SaveVisitAsync(visit, cluster: null, place: null);

        var purged = await _db.History.PurgeTripsEndedBeforeAsync(cutoff);

        Assert.Equal(1, purged);
        Assert.Null(await _db.History.GetTripAsync(expired.Id));
        Assert.Empty(await _db.History.GetTripSamplesAsync(expired.Id));
        Assert.Single(await _db.History.GetTripSamplesAsync(recent.Id));
        Assert.Single(await _db.History.GetTripSamplesAsync(running.Id));
        Assert.Contains(await _db.History.GetSamplesAsync(DateTime.MinValue, 100), s => s.Id == stationary.Id);
        var keptVisit = Assert.Single(await _db.Places.GetVisitsAsync(DateTime.MinValue, DateTime.MaxValue));
        Assert.Null(keptVisit.DriveTripId);
    }

    internal static LocationSample Sample(DateTime timestampUtc, Guid? tripId = null, double latitude = 48.2, double longitude = 16.37) => new()
    {
        Id = Guid.NewGuid(),
        TimestampUtc = timestampUtc,
        Latitude = latitude,
        Longitude = longitude,
        TripId = tripId
    };
}
