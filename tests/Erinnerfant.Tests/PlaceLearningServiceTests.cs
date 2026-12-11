using Erinnerfant.Models;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class PlaceLearningServiceTests : IAsyncLifetime
{
    private static readonly DateTime Monday = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly GeoCoordinate Billa = GeoTestData.At(1_200, 300);

    private readonly TestDatabase _db = new();
    private readonly FakePlaceGeocoder _geocoder = new();
    private readonly PlaceLearningService _service;

    public PlaceLearningServiceTests()
    {
        _service = new PlaceLearningService(
            _db.History, _db.Places, _db.TrackingSettings, _geocoder, new PlaceDetectionOptions(),
            new FixedTimeProvider(new DateTimeOffset(Monday.AddDays(10))), NullLogger<PlaceLearningService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task ThirdVisit_CreatesASuggestedPlaceWithTheGeocodedLabel()
    {
        _geocoder.Address = new GeocodedAddress("Billa", "Hauptstraße", "12", "Innere Stadt", "Wien", "1010");

        await VisitAsync(Billa, day: 0);
        await VisitAsync(Billa, day: 1);
        Assert.Empty(await _db.Places.GetPlacesAsync());
        Assert.Equal(0, _geocoder.ReverseCalls);

        await VisitAsync(GeoTestData.Offset(Billa, 25, -10), day: 2);

        var place = Assert.Single(await _db.Places.GetPlacesAsync());
        Assert.Equal("Billa", place.Name);
        Assert.Equal("Hauptstraße 12, 1010 Wien", place.Address);
        Assert.Equal(PlaceSource.AutoDetected, place.Source);
        Assert.Equal(PlaceStatus.Suggested, place.Status);
        Assert.Equal(3, place.VisitCount);
        Assert.True(GeoMath.DistanceMeters(Billa, new GeoCoordinate(place.Latitude!.Value, place.Longitude!.Value)) < 30);

        var cluster = Assert.Single(await _db.Places.GetClustersAsync());
        Assert.Equal(3, cluster.VisitCount);
        Assert.Equal(place.Id, cluster.PlaceId);
        var visits = await _db.Places.GetVisitsAsync(Monday, Monday.AddDays(7));
        Assert.Equal(3, visits.Count);
        Assert.Equal(place.Id, visits[^1].PlaceId);
    }

    [Fact]
    public async Task FurtherVisits_CountForTheSuggestedPlaceWithoutANewSuggestion()
    {
        for (var day = 0; day < 5; day++)
        {
            await VisitAsync(Billa, day);
        }

        var place = Assert.Single(await _db.Places.GetPlacesAsync());
        Assert.Equal(5, place.VisitCount);
        Assert.Equal(1, _geocoder.ReverseCalls);
    }

    [Fact]
    public async Task GeocoderUnavailable_FallsBackToAGenericNumberedName()
    {
        _geocoder.Throws = true;
        for (var day = 0; day < 3; day++)
        {
            await VisitAsync(Billa, day);
        }

        _geocoder.Throws = false;
        _geocoder.Address = null;
        var church = GeoTestData.At(-3_000);
        for (var day = 3; day < 6; day++)
        {
            await VisitAsync(church, day);
        }

        var names = (await _db.Places.GetPlacesAsync()).Select(p => p.Name).Order().ToArray();
        Assert.Equal(new[] { "Häufiger Ort 1", "Häufiger Ort 2" }, names);
    }

    [Fact]
    public async Task DismissedPlace_IsNeverSuggestedAgain()
    {
        for (var day = 0; day < 3; day++)
        {
            await VisitAsync(Billa, day);
        }

        var place = Assert.Single(await _db.Places.GetPlacesAsync());
        place.Status = PlaceStatus.Dismissed;
        await _db.Places.SavePlaceAsync(place);

        for (var day = 3; day < 8; day++)
        {
            await VisitAsync(Billa, day);
        }

        Assert.Empty(await _db.Places.GetPlacesAsync());
        var cluster = Assert.Single(await _db.Places.GetClustersAsync());
        Assert.True(cluster.IsSuppressed);
        Assert.Equal(8, cluster.VisitCount);
        Assert.Equal(1, _geocoder.ReverseCalls);
    }

    [Fact]
    public async Task NewClusterInsideADismissedPlace_IsSuppressedToo()
    {
        var dismissed = PlaceRepositoryTests.NewPlace("Stadtmitte", PlaceSource.AutoDetected, PlaceStatus.Dismissed, Billa.Latitude, Billa.Longitude);
        dismissed.RadiusMeters = 300;
        await _db.Places.SavePlaceAsync(dismissed);

        for (var day = 0; day < 4; day++)
        {
            await VisitAsync(GeoTestData.Offset(Billa, 150), day);
        }

        Assert.Empty(await _db.Places.GetPlacesAsync());
        Assert.True(Assert.Single(await _db.Places.GetClustersAsync()).IsSuppressed);
    }

    [Fact]
    public async Task StayAtAManualPlace_CountsForItAndCreatesNoSuggestion()
    {
        var home = PlaceRepositoryTests.NewPlace("Zuhause", PlaceSource.Manual, PlaceStatus.Active, Billa.Latitude, Billa.Longitude);
        await _db.Places.SavePlaceAsync(home);

        for (var day = 0; day < 4; day++)
        {
            await VisitAsync(Billa, day);
        }

        var place = Assert.Single(await _db.Places.GetPlacesAsync());
        Assert.Equal(home.Id, place.Id);
        Assert.Equal(4, place.VisitCount);
        Assert.NotNull(place.LastVisitUtc);
        Assert.Equal(0, _geocoder.ReverseCalls);
    }

    [Fact]
    public async Task OngoingStay_IsRecordedOnlyOnceAfterLeaving()
    {
        foreach (var sample in GeoTestData.Stay(Monday, TimeSpan.FromMinutes(30), Billa))
        {
            await _db.History.AddSampleAsync(sample);
        }

        Assert.Equal(0, await _service.ProcessPendingStaysAsync());
        Assert.Equal(Monday, (await _db.TrackingSettings.GetAsync()).StaysProcessedUntilUtc);

        await _db.History.AddSampleAsync(GeoTestData.Sample(Monday.AddMinutes(32), GeoTestData.At(0)));
        Assert.Equal(1, await _service.ProcessPendingStaysAsync());
        Assert.Equal(0, await _service.ProcessPendingStaysAsync());

        Assert.Single(await _db.Places.GetVisitsAsync(Monday, Monday.AddDays(1)));
    }

    [Fact]
    public async Task NoSamples_DoesNothing() => Assert.Equal(0, await _service.ProcessPendingStaysAsync());

    /// <summary>Stores a stay of 15 minutes followed by a position far away and runs the stay check.</summary>
    private async Task VisitAsync(GeoCoordinate position, int day)
    {
        var start = Monday.AddDays(day);
        foreach (var sample in GeoTestData.Stay(start, TimeSpan.FromMinutes(15), position))
        {
            await _db.History.AddSampleAsync(sample);
        }

        await _db.History.AddSampleAsync(GeoTestData.Sample(start.AddMinutes(20), GeoTestData.At(-10_000)));
        await _service.ProcessPendingStaysAsync();
    }
}
