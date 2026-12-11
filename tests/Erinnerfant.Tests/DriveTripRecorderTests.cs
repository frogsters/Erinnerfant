using Erinnerfant.Models;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class DriveTripRecorderTests : IAsyncLifetime
{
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

        Assert.Equal(TripAction.Start, await _recorder.UpdateAsync(MotionState.Stationary, vehicleConnected: true, Now));
        var tripId = _recorder.CurrentTripId;
        Assert.NotNull(tripId);
        Assert.Equal(TripAction.End, await _recorder.UpdateAsync(MotionState.Stationary, vehicleConnected: false, Now.AddMinutes(25)));
        Assert.Null(_recorder.CurrentTripId);

        var trip = await _db.History.GetTripAsync(tripId.Value);
        Assert.Equal(DriveTripTrigger.Bluetooth, trip?.Trigger);
        Assert.Equal(vehicle.Id, trip?.VehiclePlaceId);
        Assert.Equal(Now.AddMinutes(25).Ticks, trip?.EndedAtUtc?.Ticks);

        var updated = await _db.Places.GetVehicleAsync();
        Assert.Equal(1, updated?.VisitCount);
        var visit = Assert.Single(await _db.Places.GetVisitsAsync(Now, Now.AddDays(1)));
        Assert.Equal(vehicle.Id, visit.PlaceId);
        Assert.Equal(tripId, visit.DriveTripId);
        Assert.Null(visit.ClusterId);
    }

    [Fact]
    public async Task MotionTrip_WithAVehicleWithoutBluetooth_IsAssignedToTheVehicle()
    {
        var vehicle = await AddVehicleAsync(bluetoothAddress: null);

        await _recorder.UpdateAsync(MotionState.Driving, false, Now);
        var trip = await _db.History.GetTripAsync(_recorder.CurrentTripId!.Value);

        Assert.Equal(DriveTripTrigger.Motion, trip?.Trigger);
        Assert.Equal(vehicle.Id, trip?.VehiclePlaceId);
    }

    [Fact]
    public async Task MotionTrip_WhileTheVehicleHasBluetooth_IsNotInTheVehicleUntilItConnects()
    {
        var vehicle = await AddVehicleAsync("AA:BB:CC:DD:EE:FF");

        await _recorder.UpdateAsync(MotionState.Driving, false, Now);
        var tripId = _recorder.CurrentTripId!.Value;
        Assert.Null((await _db.History.GetTripAsync(tripId))?.VehiclePlaceId);

        Assert.Equal(TripAction.ConfirmVehicle, await _recorder.UpdateAsync(MotionState.Driving, true, Now.AddMinutes(1)));
        var confirmed = await _db.History.GetTripAsync(tripId);
        Assert.Equal(vehicle.Id, confirmed?.VehiclePlaceId);
        Assert.Equal(DriveTripTrigger.Bluetooth, confirmed?.Trigger);
    }

    [Fact]
    public async Task MotionTrip_WithoutVehicle_IsStoredWithoutPlaceAndCreatesNoVisit()
    {
        await _recorder.UpdateAsync(MotionState.Driving, false, Now);
        var tripId = _recorder.CurrentTripId!.Value;
        await _recorder.UpdateAsync(MotionState.Walking, false, Now.AddMinutes(5));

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
        await _recorder.UpdateAsync(MotionState.Driving, false, Now);
        var running = _recorder.CurrentTripId!.Value;

        await _recorder.CloseOpenTripsAsync(Now.AddMinutes(10));

        Assert.Empty(await _db.History.GetOpenTripsAsync());
        Assert.Equal(Now.AddHours(-2).Ticks, (await _db.History.GetTripAsync(stale.Id))?.EndedAtUtc?.Ticks);
        Assert.Equal(Now.AddMinutes(10).Ticks, (await _db.History.GetTripAsync(running))?.EndedAtUtc?.Ticks);
        Assert.Null(_recorder.CurrentTripId);
    }

    private async Task<Place> AddVehicleAsync(string? bluetoothAddress)
    {
        var vehicle = new Place
        {
            Id = Guid.NewGuid(),
            Name = "Auto",
            Source = PlaceSource.Vehicle,
            Icon = PlaceIcon.Car,
            BluetoothDeviceAddress = bluetoothAddress,
            CreatedAtUtc = Now
        };
        await _db.Places.SavePlaceAsync(vehicle);
        return vehicle;
    }
}
