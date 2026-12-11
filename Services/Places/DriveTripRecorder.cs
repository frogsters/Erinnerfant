using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Default <see cref="IDriveTripRecorder"/>. A trip is assigned to the vehicle place if its Bluetooth
/// device connected, or, while no device is configured, if it was detected by motion.
/// </summary>
/// <remarks>Not thread-safe; <see cref="PlaceTrackingService"/> serializes all calls.</remarks>
public sealed class DriveTripRecorder : IDriveTripRecorder
{
    private readonly ILocationHistoryRepository _history;
    private readonly IPlaceRepository _places;
    private readonly DrivingDetectionOptions _options;
    private readonly ILogger<DriveTripRecorder> _logger;
    private TripState _state = TripState.Idle;
    private DriveTrip? _trip;

    /// <summary>
    /// Initializes a new instance of the <see cref="DriveTripRecorder"/> class.
    /// </summary>
    public DriveTripRecorder(
        ILocationHistoryRepository history,
        IPlaceRepository places,
        DrivingDetectionOptions options,
        ILogger<DriveTripRecorder> logger)
    {
        _history = history;
        _places = places;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public Guid? CurrentTripId => _trip?.Id;

    /// <inheritdoc />
    public async Task<TripAction> UpdateAsync(MotionState motion, bool vehicleConnected, DateTime nowUtc)
    {
        var transition = TripDetector.Evaluate(_state, motion, vehicleConnected, nowUtc, _options);
        _state = transition.State;
        switch (transition.Action)
        {
            case TripAction.Start:
                await StartAsync(_state.ActiveTrigger!.Value, transition.AtUtc);
                break;
            case TripAction.ConfirmVehicle when _trip is not null:
                _trip.Trigger = DriveTripTrigger.Bluetooth;
                _trip.VehiclePlaceId = (await _places.GetVehicleAsync())?.Id;
                await _history.SaveTripAsync(_trip);
                break;
            case TripAction.End when _trip is not null:
                await EndAsync(_trip, transition.AtUtc);
                _trip = null;
                break;
        }

        return transition.Action;
    }

    /// <inheritdoc />
    public async Task CloseOpenTripsAsync(DateTime nowUtc)
    {
        foreach (var trip in await _history.GetOpenTripsAsync())
        {
            var endedAt = trip.Id == _trip?.Id
                ? nowUtc
                : (await _history.GetTripSamplesAsync(trip.Id)).LastOrDefault()?.TimestampUtc ?? trip.StartedAtUtc;
            await EndAsync(trip, endedAt);
        }

        _trip = null;
        _state = TripState.Idle;
    }

    private async Task StartAsync(DriveTripTrigger trigger, DateTime startedAtUtc)
    {
        var vehicle = await _places.GetVehicleAsync();
        var inVehicle = trigger == DriveTripTrigger.Bluetooth || string.IsNullOrEmpty(vehicle?.BluetoothDeviceAddress);
        _trip = new DriveTrip
        {
            Id = Guid.NewGuid(),
            StartedAtUtc = startedAtUtc,
            Trigger = trigger,
            VehiclePlaceId = inVehicle ? vehicle?.Id : null
        };
        await _history.SaveTripAsync(_trip);
        _logger.LogInformation("Trip {TripId} started ({Trigger})", _trip.Id, trigger);
    }

    private async Task EndAsync(DriveTrip trip, DateTime endedAtUtc)
    {
        trip.EndedAtUtc = endedAtUtc < trip.StartedAtUtc ? trip.StartedAtUtc : endedAtUtc;
        await _history.SaveTripAsync(trip);
        _logger.LogInformation("Trip {TripId} ended", trip.Id);

        if (trip.VehiclePlaceId is not { } vehicleId || await _places.GetPlaceAsync(vehicleId) is not { } vehicle)
        {
            return;
        }

        vehicle.VisitCount++;
        vehicle.LastVisitUtc = trip.EndedAtUtc;
        var visit = new PlaceVisit
        {
            Id = Guid.NewGuid(),
            PlaceId = vehicle.Id,
            DriveTripId = trip.Id,
            ArrivedAtUtc = trip.StartedAtUtc,
            DepartedAtUtc = trip.EndedAtUtc.Value
        };
        await _places.SaveVisitAsync(visit, cluster: null, vehicle);
    }
}
