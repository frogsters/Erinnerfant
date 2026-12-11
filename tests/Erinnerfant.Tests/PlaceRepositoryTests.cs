using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class PlaceRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime Day = new(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task SaveAndGet_RoundTripsAllFields()
    {
        var place = new Place
        {
            Id = Guid.NewGuid(),
            Name = "Zuhause",
            Address = "Hauptstraße 1, 1010 Wien",
            Latitude = 48.2082,
            Longitude = 16.3738,
            RadiusMeters = 150,
            Icon = PlaceIcon.Home,
            Source = PlaceSource.Manual,
            Status = PlaceStatus.Active,
            VisitCount = 4,
            LastVisitUtc = Day,
            CreatedAtUtc = Day
        };

        await _db.Places.SavePlaceAsync(place);
        var loaded = await _db.Places.GetPlaceAsync(place.Id);

        Assert.NotNull(loaded);
        Assert.Equal("Zuhause", loaded.Name);
        Assert.Equal("Hauptstraße 1, 1010 Wien", loaded.Address);
        Assert.Equal(48.2082, loaded.Latitude);
        Assert.Equal(16.3738, loaded.Longitude);
        Assert.Equal(150, loaded.RadiusMeters);
        Assert.Equal(PlaceIcon.Home, loaded.Icon);
        Assert.Equal(PlaceSource.Manual, loaded.Source);
        Assert.Equal(PlaceStatus.Active, loaded.Status);
        Assert.Equal(4, loaded.VisitCount);
        Assert.Equal(Day.Ticks, loaded.LastVisitUtc?.Ticks);
        Assert.True(loaded.HasCoordinates);
    }

    [Fact]
    public async Task GetPlaces_HidesDismissedPlacesUnlessAskedAndSortsByName()
    {
        await _db.Places.SavePlaceAsync(NewPlace("Markt", PlaceSource.Manual, PlaceStatus.Active));
        await _db.Places.SavePlaceAsync(NewPlace("billa", PlaceSource.AutoDetected, PlaceStatus.Suggested));
        await _db.Places.SavePlaceAsync(NewPlace("Stadtmitte", PlaceSource.AutoDetected, PlaceStatus.Dismissed));

        var visible = await _db.Places.GetPlacesAsync();
        var all = await _db.Places.GetPlacesAsync(includeDismissed: true);

        Assert.Equal(new[] { "billa", "Markt" }, visible.Select(p => p.Name));
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task GetVehicles_ReturnsTheVehiclePlace()
    {
        Assert.Empty(await _db.Places.GetVehiclesAsync());
        var vehicle = NewPlace("Auto", PlaceSource.Vehicle, PlaceStatus.Active);
        vehicle.Latitude = null;
        vehicle.Longitude = null;
        vehicle.BluetoothDeviceAddress = "00:11:22:33:44:55";
        await _db.Places.SavePlaceAsync(vehicle);

        var loaded = Assert.Single(await _db.Places.GetVehiclesAsync());

        Assert.Equal(vehicle.Id, loaded.Id);
        Assert.False(loaded.HasCoordinates);
        Assert.Equal("00:11:22:33:44:55", loaded.BluetoothDeviceAddress);
    }

    [Fact]
    public async Task GetVehicles_ReturnsAllVehiclesOrderedByNameWithoutOtherPlaces()
    {
        await _db.Places.SavePlaceAsync(NewPlace("Zuhause", PlaceSource.Manual, PlaceStatus.Active));
        await _db.Places.SavePlaceAsync(NewPlace("Golf", PlaceSource.Vehicle, PlaceStatus.Active));
        await _db.Places.SavePlaceAsync(NewPlace("auto von Anna", PlaceSource.Vehicle, PlaceStatus.Active));
        await _db.Places.SavePlaceAsync(NewPlace("Alter Polo", PlaceSource.Vehicle, PlaceStatus.Dismissed));

        var vehicles = await _db.Places.GetVehiclesAsync();

        Assert.Equal(["auto von Anna", "Golf"], vehicles.Select(v => v.Name));
    }

    [Fact]
    public async Task Delete_OfOneVehicle_UnlinksItsTripsAndKeepsTheOtherVehicle()
    {
        var golf = NewPlace("Golf", PlaceSource.Vehicle, PlaceStatus.Active);
        var polo = NewPlace("Polo", PlaceSource.Vehicle, PlaceStatus.Active);
        await _db.Places.SavePlaceAsync(golf);
        await _db.Places.SavePlaceAsync(polo);
        var golfTrip = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Day, VehiclePlaceId = golf.Id };
        var poloTrip = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Day, VehiclePlaceId = polo.Id };
        await _db.History.SaveTripAsync(golfTrip);
        await _db.History.SaveTripAsync(poloTrip);

        await _db.Places.DeletePlaceAsync(golf.Id);

        Assert.Equal(polo.Id, Assert.Single(await _db.Places.GetVehiclesAsync()).Id);
        Assert.Null((await _db.History.GetTripAsync(golfTrip.Id))?.VehiclePlaceId);
        Assert.Equal(polo.Id, (await _db.History.GetTripAsync(poloTrip.Id))?.VehiclePlaceId);
    }

    [Fact]
    public async Task Delete_RemovesThePlaceButKeepsAndUnlinksClustersVisitsAndTrips()
    {
        var place = NewPlace("Arzt", PlaceSource.Manual, PlaceStatus.Active);
        var cluster = new LocationCluster { Id = Guid.NewGuid(), PlaceId = place.Id, VisitCount = 3, FirstVisitUtc = Day, LastVisitUtc = Day };
        var visit = new PlaceVisit { Id = Guid.NewGuid(), ClusterId = cluster.Id, PlaceId = place.Id, ArrivedAtUtc = Day, DepartedAtUtc = Day.AddMinutes(20) };
        var trip = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Day, VehiclePlaceId = place.Id };
        await _db.Places.SaveVisitAsync(visit, cluster, place);
        await _db.History.SaveTripAsync(trip);

        await _db.Places.DeletePlaceAsync(place.Id);

        Assert.Null(await _db.Places.GetPlaceAsync(place.Id));
        var keptCluster = Assert.Single(await _db.Places.GetClustersAsync());
        Assert.Null(keptCluster.PlaceId);
        Assert.Equal(3, keptCluster.VisitCount);
        var keptVisit = Assert.Single(await _db.Places.GetVisitsAsync(Day, Day.AddDays(1)));
        Assert.Null(keptVisit.PlaceId);
        Assert.Equal(cluster.Id, keptVisit.ClusterId);
        Assert.Null((await _db.History.GetTripAsync(trip.Id))?.VehiclePlaceId);
    }

    [Fact]
    public async Task SaveVisit_StoresVisitClusterAndPlaceTogether()
    {
        var place = NewPlace("Kirche", PlaceSource.AutoDetected, PlaceStatus.Suggested);
        var cluster = new LocationCluster { Id = Guid.NewGuid(), Latitude = 48.1, Longitude = 16.2, VisitCount = 3, PlaceId = place.Id, FirstVisitUtc = Day, LastVisitUtc = Day };
        var visit = new PlaceVisit { Id = Guid.NewGuid(), ClusterId = cluster.Id, PlaceId = place.Id, ArrivedAtUtc = Day, DepartedAtUtc = Day.AddHours(1) };

        await _db.Places.SaveVisitAsync(visit, cluster, place);

        Assert.Equal(cluster.Id, (await _db.Places.GetClusterOfPlaceAsync(place.Id))?.Id);
        Assert.NotNull(await _db.Places.GetPlaceAsync(place.Id));
        Assert.Empty(await _db.Places.GetVisitsAsync(Day.AddHours(1), Day.AddDays(1)));
        Assert.Single(await _db.Places.GetVisitsAsync(Day, Day.AddHours(1)));
    }

    [Fact]
    public async Task SaveVisit_WithoutClusterOrPlace_StoresOnlyTheVisit()
    {
        var visit = new PlaceVisit { Id = Guid.NewGuid(), ArrivedAtUtc = Day, DepartedAtUtc = Day.AddMinutes(30) };

        await _db.Places.SaveVisitAsync(visit, cluster: null, place: null);

        Assert.Single(await _db.Places.GetVisitsAsync(Day, Day.AddDays(1)));
        Assert.Empty(await _db.Places.GetClustersAsync());
    }

    [Fact]
    public async Task TrackingSettings_DefaultToOffWithTwoYearRetention_AndRoundTrip()
    {
        var defaults = await _db.TrackingSettings.GetAsync();
        Assert.False(defaults.IsTrackingEnabled);
        Assert.Equal(RawDataRetention.TwentyFourMonths, defaults.Retention);
        Assert.Null(defaults.LastPurgeUtc);

        await _db.TrackingSettings.UpdateAsync(s =>
        {
            s.IsTrackingEnabled = true;
            s.Retention = RawDataRetention.ThirtySixMonths;
        });
        var updated = await _db.TrackingSettings.UpdateAsync(s => s.StaysProcessedUntilUtc = Day);
        Assert.True(updated.IsTrackingEnabled);

        var loaded = await _db.TrackingSettings.GetAsync();
        Assert.True(loaded.IsTrackingEnabled);
        Assert.Equal(RawDataRetention.ThirtySixMonths, loaded.Retention);
        Assert.Equal(Day.Ticks, loaded.StaysProcessedUntilUtc?.Ticks);
    }

    internal static Place NewPlace(string name, PlaceSource source, PlaceStatus status, double latitude = 48.2, double longitude = 16.37) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Latitude = latitude,
        Longitude = longitude,
        Source = source,
        Status = status,
        CreatedAtUtc = Day
    };
}
