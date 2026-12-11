using Erinnerfant.Models;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class DriveTripRecorderTests : IAsyncLifetime
{
    private const string Address = "00:11:22:33:44:55";

    private static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);

    private readonly TestDatabase _db = new();
    private readonly DriveTripRecorder _recorder;

    public DriveTripRecorderTests()
    {
        _recorder = new DriveTripRecorder(_db.History, _db.Places, new DrivingDetectionOptions(), NullLogger<DriveTripRecorder>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task BluetoothTrip_IsStoredAndCountsAsAVisitOfTheVehicle()
    {
        var vehicle = await AddVehicleAsync("00:11:22:33:44:55");

        Assert.Equal(TripAction.Start, await _recorder.UpdateAsync(MotionState.Stationary, Address, Now));
        var tripId = _recorder.CurrentTripId;
        Assert.NotNull(tripId);
        Assert.Equal(TripAction.End, await _recorder.UpdateAsync(MotionState.Stationary, null, Now.AddMinutes(25)));
        Assert.Null(_recorder.CurrentTripId);

        var trip = await _db.History.GetTripAsync(tripId.Value);
        Assert.Equal(DriveTripTrigger.Bluetooth, trip?.Trigger);
        Assert.Equal(vehicle.Id, trip?.VehiclePlaceId);
        Assert.Equal(Now.AddMinutes(25).Ticks, trip?.EndedAtUtc?.Ticks);

        var updated = await _db.Places.GetPlaceAsync(vehicle.Id);
        Assert.Equal(1, updated?.VisitCount);
        var visit = Assert.Single(await _db.Places.GetVisitsAsync(Now, Now.AddDays(1)));
        Assert.Equal(vehicle.Id, visit.PlaceId);
        Assert.Equal(tripId, visit.DriveTripId);
        Assert.Null(visit.ClusterId);
    }

    [Fact]
    public async Task EndedTrip_StoresTheDistanceAlongItsSamples()
    {
        await AddVehicleAsync(Address);
        await _recorder.UpdateAsync(MotionState.Stationary, Address, Now);
        var tripId = _recorder.CurrentTripId!.Value;
        for (var i = 0; i < 3; i++)
        {
            // About 1.11 km per 0.01 degrees of latitude.
            await _db.History.AddSampleAsync(new LocationSample { Id = Guid.NewGuid(), TripId = tripId, TimestampUtc = Now.AddMinutes(i), Latitude = 48.20 + (i * 0.01), Longitude = 16.37, AccuracyMeters = 10 });
        }

        await _recorder.UpdateAsync(MotionState.Stationary, null, Now.AddMinutes(10));

        var trip = await _db.History.GetTripAsync(tripId);
        Assert.InRange(trip!.DistanceMeters!.Value, 2200, 2250);
    }

    [Fact]
    public async Task MotionTrip_WithAVehicleWithoutBluetooth_IsAssignedToTheVehicle()
    {
        var vehicle = await AddVehicleAsync(bluetoothAddress: null);

        await _recorder.UpdateAsync(MotionState.Driving, null, Now);
        var trip = await _db.History.GetTripAsync(_recorder.CurrentTripId!.Value);

        Assert.Equal(DriveTripTrigger.Motion, trip?.Trigger);
        Assert.Equal(vehicle.Id, trip?.VehiclePlaceId);
    }

    [Fact]
    public async Task MotionTrip_WhileTheVehicleHasBluetooth_IsNotInTheVehicleUntilItConnects()
    {
        var vehicle = await AddVehicleAsync("AA:BB:CC:DD:EE:FF");

        await _recorder.UpdateAsync(MotionState.Driving, null, Now);
        var tripId = _recorder.CurrentTripId!.Value;
        Assert.Null((await _db.History.GetTripAsync(tripId))?.VehiclePlaceId);

        Assert.Equal(TripAction.ConfirmVehicle, await _recorder.UpdateAsync(MotionState.Driving, "AA:BB:CC:DD:EE:FF", Now.AddMinutes(1)));
        var confirmed = await _db.History.GetTripAsync(tripId);
        Assert.Equal(vehicle.Id, confirmed?.VehiclePlaceId);
        Assert.Equal(DriveTripTrigger.Bluetooth, confirmed?.Trigger);
    }

    [Fact]
    public async Task BluetoothTrips_AreAttributedToTheVehicleWhoseDeviceConnected()
    {
        var golf = await AddVehicleAsync(Address, "Golf");
        var polo = await AddVehicleAsync("AA:BB:CC:DD:EE:FF", "Auto von Anna");

        await _recorder.UpdateAsync(MotionState.Stationary, "aa:bb:cc:dd:ee:ff", Now);
        var first = _recorder.CurrentTripId!.Value;
        await _recorder.UpdateAsync(MotionState.Stationary, null, Now.AddMinutes(10));
        await _recorder.UpdateAsync(MotionState.Stationary, Address, Now.AddHours(1));
        var second = _recorder.CurrentTripId!.Value;
        await _recorder.UpdateAsync(MotionState.Stationary, null, Now.AddHours(1).AddMinutes(20));
        await _recorder.UpdateAsync(MotionState.Stationary, "AA:BB:CC:DD:EE:FF", Now.AddHours(2));
        await _recorder.UpdateAsync(MotionState.Stationary, null, Now.AddHours(2).AddMinutes(5));

        Assert.Equal(polo.Id, (await _db.History.GetTripAsync(first))?.VehiclePlaceId);
        Assert.Equal(golf.Id, (await _db.History.GetTripAsync(second))?.VehiclePlaceId);
        Assert.Equal(1, (await _db.Places.GetPlaceAsync(golf.Id))?.VisitCount);
        Assert.Equal(2, (await _db.Places.GetPlaceAsync(polo.Id))?.VisitCount);
        var visits = await _db.Places.GetVisitsAsync(Now, Now.AddDays(1));
        Assert.Equal([polo.Id, golf.Id, polo.Id], visits.Select(v => v.PlaceId));
    }

    [Fact]
    public async Task BluetoothTrip_OfAnUnknownDevice_IsStoredWithoutVehicle()
    {
        await AddVehicleAsync(Address, "Golf");

        await _recorder.UpdateAsync(MotionState.Stationary, "11:11:11:11:11:11", Now);
        await _recorder.UpdateAsync(MotionState.Stationary, null, Now.AddMinutes(5));

        Assert.Null(Assert.Single(await _db.History.GetTripsAsync()).VehiclePlaceId);
        Assert.Empty(await _db.Places.GetVisitsAsync(Now, Now.AddDays(1)));
    }

    [Fact]
    public async Task MotionTrip_WithSeveralBluetoothVehiclesAndOneWithout_IsAssignedToTheOneWithout()
    {
        await AddVehicleAsync(Address, "Golf");
        await AddVehicleAsync("AA:BB:CC:DD:EE:FF", "Auto von Anna");
        var moped = await AddVehicleAsync(bluetoothAddress: null, "Moped");

        await _recorder.UpdateAsync(MotionState.Driving, null, Now);

        Assert.Equal(moped.Id, (await _db.History.GetTripAsync(_recorder.CurrentTripId!.Value))?.VehiclePlaceId);
    }

    [Fact]
    public async Task MotionTrip_WithSeveralVehiclesWithoutBluetooth_StaysUnattributedUntilADeviceConnects()
    {
        await AddVehicleAsync(bluetoothAddress: null, "Moped");
        await AddVehicleAsync(bluetoothAddress: null, "Roller");
        var golf = await AddVehicleAsync(Address, "Golf");

        await _recorder.UpdateAsync(MotionState.Driving, null, Now);
        var tripId = _recorder.CurrentTripId!.Value;
        Assert.Null((await _db.History.GetTripAsync(tripId))?.VehiclePlaceId);

        await _recorder.UpdateAsync(MotionState.Driving, Address, Now.AddMinutes(1));
        Assert.Equal(golf.Id, (await _db.History.GetTripAsync(tripId))?.VehiclePlaceId);
    }

    [Fact]
    public async Task MotionTrip_WithoutVehicle_IsStoredWithoutPlaceAndCreatesNoVisit()
    {
        await _recorder.UpdateAsync(MotionState.Driving, null, Now);
        var tripId = _recorder.CurrentTripId!.Value;
        await _recorder.UpdateAsync(MotionState.Walking, null, Now.AddMinutes(5));

        var trip = await _db.History.GetTripAsync(tripId);
        Assert.Null(trip?.VehiclePlaceId);
        Assert.Equal(Now.Ticks, trip?.EndedAtUtc?.Ticks);
        Assert.Empty(await _db.Places.GetVisitsAsync(Now.AddDays(-1), Now.AddDays(1)));
    }

    [Fact]
    public async Task CloseOpenTrips_EndsTripsLeftOpenAtTheirLastPosition()
    {
        var stale = new DriveTrip { Id = Guid.NewGuid(), StartedAtUtc = Now.AddHours(-3) };
        await _db.History.SaveTripAsync(stale);
        await _db.History.AddSampleAsync(LocationHistoryRepositoryTests.Sample(Now.AddHours(-2), stale.Id));
        await _recorder.UpdateAsync(MotionState.Driving, null, Now);
        var running = _recorder.CurrentTripId!.Value;

        await _recorder.CloseOpenTripsAsync(Now.AddMinutes(10));

        Assert.Empty(await _db.History.GetOpenTripsAsync());
        Assert.Equal(Now.AddHours(-2).Ticks, (await _db.History.GetTripAsync(stale.Id))?.EndedAtUtc?.Ticks);
        Assert.Equal(Now.AddMinutes(10).Ticks, (await _db.History.GetTripAsync(running))?.EndedAtUtc?.Ticks);
        Assert.Null(_recorder.CurrentTripId);
    }

    private async Task<Place> AddVehicleAsync(string? bluetoothAddress, string name = "Auto")
    {
        var vehicle = new Place
        {
            Id = Guid.NewGuid(),
            Name = name,
            Source = PlaceSource.Vehicle,
            Icon = PlaceIcon.Car,
            BluetoothDeviceAddress = bluetoothAddress,
            CreatedAtUtc = Now
        };
        await _db.Places.SavePlaceAsync(vehicle);
        return vehicle;
    }
}
