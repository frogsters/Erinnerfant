using Erinnerfant.Models;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class PlaceServiceTests : IAsyncLifetime
{
    private static readonly DateTime Monday = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();
    private readonly FakePlaceTrackingService _tracking = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(Monday.AddDays(10)));
    private readonly PlaceService _service;

    public PlaceServiceTests()
    {
        _service = new PlaceService(_db.Places, _tracking, _time, NullLogger<PlaceService>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task SaveManualPlace_CreatesAnActiveManualPlace()
    {
        var place = await _service.SaveManualPlaceAsync(Input(name: "  Zuhause ", address: "  "));

        var stored = await _db.Places.GetPlaceAsync(place.Id);
        Assert.NotNull(stored);
        Assert.Equal("Zuhause", stored.Name);
        Assert.Null(stored.Address);
        Assert.Equal(PlaceSource.Manual, stored.Source);
        Assert.Equal(PlaceStatus.Active, stored.Status);
        Assert.Equal(PlaceIcon.Home, stored.Icon);
        Assert.Equal(200, stored.RadiusMeters);
        Assert.Equal(GeoTestData.Origin.Latitude, stored.Latitude);
        Assert.Equal(_time.Now.UtcDateTime, stored.CreatedAtUtc);
    }

    [Fact]
    public async Task SaveManualPlace_UpdatesAnExistingManualPlace()
    {
        var place = await _service.SaveManualPlaceAsync(Input());

        await _service.SaveManualPlaceAsync(Input(id: place.Id, name: "Tochter Anna", address: "Ringstraße 1"));

        var stored = Assert.Single(await _service.GetPlacesAsync());
        Assert.Equal("Tochter Anna", stored.Name);
        Assert.Equal("Ringstraße 1", stored.Address);
    }

    [Fact]
    public async Task SaveManualPlace_RejectsInvalidInput()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.SaveManualPlaceAsync(Input(name: " ")));
        await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveManualPlaceAsync(Input(coordinate: new GeoCoordinate(91, 0))));
        await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveManualPlaceAsync(Input(radius: 10)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SaveManualPlaceAsync(Input(id: Guid.NewGuid())));
        Assert.Empty(await _db.Places.GetPlacesAsync());
    }

    [Fact]
    public async Task SaveManualPlace_DoesNotTurnADetectedPlaceIntoAManualOne()
    {
        var detected = await AddSuggestionAsync("Häufiger Ort 1");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SaveManualPlaceAsync(Input(id: detected.Id)));
    }

    [Fact]
    public async Task Lists_SeparatePlacesSuggestionsAndTheVehicle()
    {
        await _service.SaveManualPlaceAsync(Input(name: "Zuhause"));
        var few = await AddSuggestionAsync("Kirche", visits: 3);
        var many = await AddSuggestionAsync("Billa", visits: 7);
        var dismissed = await AddSuggestionAsync("Parkplatz");
        await _service.DeletePlaceAsync(dismissed.Id);
        await _service.SaveVehicleAsync("Auto", null);

        Assert.Equal(["Zuhause"], (await _service.GetPlacesAsync()).Select(p => p.Name));
        Assert.Equal([many.Id, few.Id], (await _service.GetSuggestionsAsync()).Select(p => p.Id));
        Assert.Equal("Auto", (await _service.GetVehicleAsync())?.Name);
    }

    [Fact]
    public async Task KeepSuggestion_ActivatesItUnderTheNewName()
    {
        var suggestion = await AddSuggestionAsync("Häufiger Ort 1");

        await _service.KeepSuggestionAsync(suggestion.Id, " Friseur ");

        var kept = Assert.Single(await _service.GetPlacesAsync());
        Assert.Equal("Friseur", kept.Name);
        Assert.Equal(PlaceSource.AutoDetected, kept.Source);
        Assert.Empty(await _service.GetSuggestionsAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.KeepSuggestionAsync(suggestion.Id));
    }

    [Fact]
    public async Task KeepSuggestion_WithoutNewName_KeepsTheLabel()
    {
        var suggestion = await AddSuggestionAsync("Billa");

        var kept = await _service.KeepSuggestionAsync(suggestion.Id);

        Assert.Equal("Billa", kept.Name);
        Assert.Equal(PlaceStatus.Active, kept.Status);
    }

    [Fact]
    public async Task RenamePlace_ChangesOnlyTheName()
    {
        var suggestion = await AddSuggestionAsync("Häufiger Ort 1");

        await _service.RenamePlaceAsync(suggestion.Id, "Arzt");

        var renamed = Assert.Single(await _service.GetSuggestionsAsync());
        Assert.Equal("Arzt", renamed.Name);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => _service.RenamePlaceAsync(suggestion.Id, ""));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.RenamePlaceAsync(Guid.NewGuid(), "x"));
    }

    [Fact]
    public async Task DeletingADetectedPlace_IsNeverSuggestedAgain()
    {
        var learning = new PlaceLearningService(
            _db.History, _db.Places, _db.TrackingSettings, new FakePlaceGeocoder(), new PlaceDetectionOptions(), _time,
            NullLogger<PlaceLearningService>.Instance);
        var position = GeoTestData.At(800, 200);
        for (var day = 0; day < 3; day++)
        {
            await VisitAsync(learning, position, day);
        }

        var suggestion = Assert.Single(await _service.GetSuggestionsAsync());

        await _service.DeletePlaceAsync(suggestion.Id);
        for (var day = 3; day < 6; day++)
        {
            await VisitAsync(learning, GeoTestData.Offset(position, 20, 10), day);
        }

        Assert.Empty(await _service.GetSuggestionsAsync());
        Assert.Empty(await _service.GetPlacesAsync());
        var dismissed = Assert.Single(await _db.Places.GetPlacesAsync(includeDismissed: true));
        Assert.Equal(PlaceStatus.Dismissed, dismissed.Status);
        Assert.True(Assert.Single(await _db.Places.GetClustersAsync()).IsSuppressed);
    }

    [Fact]
    public async Task DeletingAManualPlace_RemovesIt()
    {
        var place = await _service.SaveManualPlaceAsync(Input());

        await _service.DeletePlaceAsync(place.Id);
        await _service.DeletePlaceAsync(place.Id);

        Assert.Empty(await _db.Places.GetPlacesAsync(includeDismissed: true));
        Assert.Equal(0, _tracking.SyncCount);
    }

    [Fact]
    public async Task SaveVehicle_CreatesThenUpdatesTheSingleVehicleAndResyncsTracking()
    {
        var created = await _service.SaveVehicleAsync(" Auto ", new BluetoothDeviceInfo("VW Radio", "00:11:22:33:44:55"));
        var updated = await _service.SaveVehicleAsync("Golf", null);

        Assert.Equal(created.Id, updated.Id);
        var vehicle = await _service.GetVehicleAsync();
        Assert.NotNull(vehicle);
        Assert.Equal("Golf", vehicle.Name);
        Assert.Equal(PlaceIcon.Car, vehicle.Icon);
        Assert.Null(vehicle.BluetoothDeviceAddress);
        Assert.Null(vehicle.BluetoothDeviceName);
        Assert.False(vehicle.HasCoordinates);
        Assert.Equal(2, _tracking.SyncCount);
    }

    [Fact]
    public async Task SaveVehicle_StoresTheBluetoothDevice()
    {
        await _service.SaveVehicleAsync("Auto", new BluetoothDeviceInfo("VW Radio", "00:11:22:33:44:55"));

        var vehicle = await _service.GetVehicleAsync();
        Assert.Equal("00:11:22:33:44:55", vehicle?.BluetoothDeviceAddress);
        Assert.Equal("VW Radio", vehicle?.BluetoothDeviceName);
    }

    [Fact]
    public async Task DeletingTheVehicle_StopsItsBluetoothTriggerThroughASync()
    {
        var vehicle = await _service.SaveVehicleAsync("Auto", new BluetoothDeviceInfo("VW Radio", "00:11:22:33:44:55"));

        await _service.DeletePlaceAsync(vehicle.Id);

        Assert.Null(await _service.GetVehicleAsync());
        Assert.Equal(2, _tracking.SyncCount);
    }

    private static ManualPlaceInput Input(
        Guid? id = null,
        string name = "Zuhause",
        string? address = null,
        GeoCoordinate? coordinate = null,
        double radius = 200) =>
        new(id, name, address, coordinate ?? GeoTestData.Origin, radius, PlaceIcon.Home);

    private async Task<Place> AddSuggestionAsync(string name, int visits = 3)
    {
        var place = new Place
        {
            Id = Guid.NewGuid(),
            Name = name,
            Latitude = GeoTestData.Origin.Latitude,
            Longitude = GeoTestData.Origin.Longitude,
            Source = PlaceSource.AutoDetected,
            Status = PlaceStatus.Suggested,
            VisitCount = visits,
            CreatedAtUtc = Monday
        };
        await _db.Places.SavePlaceAsync(place);
        return place;
    }

    private async Task VisitAsync(PlaceLearningService learning, GeoCoordinate position, int day)
    {
        var start = Monday.AddDays(day);
        foreach (var sample in GeoTestData.Stay(start, TimeSpan.FromMinutes(15), position))
        {
            await _db.History.AddSampleAsync(sample);
        }

        await _db.History.AddSampleAsync(GeoTestData.Sample(start.AddMinutes(20), GeoTestData.At(-10_000)));
        await learning.ProcessPendingStaysAsync();
    }
}
