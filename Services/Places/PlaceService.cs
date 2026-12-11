using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places;

/// <summary>Default <see cref="IPlaceService"/>.</summary>
public sealed class PlaceService : IPlaceService
{
    private readonly IPlaceRepository _places;
    private readonly IPlaceTrackingService _tracking;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PlaceService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceService"/> class.
    /// </summary>
    public PlaceService(IPlaceRepository places, IPlaceTrackingService tracking, TimeProvider timeProvider, ILogger<PlaceService> logger)
    {
        _places = places;
        _tracking = tracking;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Place>> GetPlacesAsync() =>
        (await _places.GetPlacesAsync())
            .Where(p => p.Status == PlaceStatus.Active && p.Source != PlaceSource.Vehicle)
            .ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<Place>> GetSuggestionsAsync() =>
        (await _places.GetPlacesAsync())
            .Where(p => p.Status == PlaceStatus.Suggested)
            .OrderByDescending(p => p.VisitCount)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <inheritdoc />
    public Task<Place?> GetPlaceAsync(Guid id) => _places.GetPlaceAsync(id);

    /// <inheritdoc />
    public Task<IReadOnlyList<Place>> GetVehiclesAsync() => _places.GetVehiclesAsync();

    /// <inheritdoc />
    public async Task<Place> SaveManualPlaceAsync(ManualPlaceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var name = RequireName(input.Name);
        if (!input.Coordinate.IsValid)
        {
            throw new ArgumentException("The position is invalid.", nameof(input));
        }

        if (!PlaceRadius.IsValid(input.RadiusMeters))
        {
            throw new ArgumentException($"The radius must lie between {PlaceRadius.MinimumMeters} and {PlaceRadius.MaximumMeters} m.", nameof(input));
        }

        Place place;
        if (input.Id is { } id)
        {
            place = await RequirePlaceAsync(id);
            if (place.Source != PlaceSource.Manual)
            {
                throw new InvalidOperationException("Only manual places can be edited in full.");
            }
        }
        else
        {
            place = new Place
            {
                Id = Guid.NewGuid(),
                Source = PlaceSource.Manual,
                Status = PlaceStatus.Active,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            };
        }

        place.Name = name;
        place.Address = string.IsNullOrWhiteSpace(input.Address) ? null : input.Address.Trim();
        place.Latitude = input.Coordinate.Latitude;
        place.Longitude = input.Coordinate.Longitude;
        place.RadiusMeters = input.RadiusMeters;
        place.Icon = input.Icon;
        await _places.SavePlaceAsync(place);
        _logger.LogInformation("Manual place {PlaceId} saved", place.Id);
        return place;
    }

    /// <inheritdoc />
    public async Task<Place> RenamePlaceAsync(Guid id, string name)
    {
        var trimmed = RequireName(name);
        var place = await RequirePlaceAsync(id);
        place.Name = trimmed;
        await _places.SavePlaceAsync(place);
        return place;
    }

    /// <inheritdoc />
    public async Task<Place> KeepSuggestionAsync(Guid id, string? newName = null)
    {
        var place = await RequirePlaceAsync(id);
        if (place.Status != PlaceStatus.Suggested)
        {
            throw new InvalidOperationException("The place is not a suggestion.");
        }

        if (!string.IsNullOrWhiteSpace(newName))
        {
            place.Name = newName.Trim();
        }

        place.Status = PlaceStatus.Active;
        await _places.SavePlaceAsync(place);
        _logger.LogInformation("Suggested place {PlaceId} kept", id);
        return place;
    }

    /// <inheritdoc />
    public async Task DeletePlaceAsync(Guid id)
    {
        var place = await _places.GetPlaceAsync(id);
        if (place is null)
        {
            return;
        }

        if (place.Source == PlaceSource.AutoDetected)
        {
            await DismissAsync(place);
            return;
        }

        await _places.DeletePlaceAsync(id);
        _logger.LogInformation("Place {PlaceId} deleted", id);
        if (place.Source == PlaceSource.Vehicle)
        {
            await _tracking.SyncTrackingAsync();
        }
    }

    /// <inheritdoc />
    public async Task<Place> SaveVehicleAsync(Guid? id, string name, BluetoothDeviceInfo? device)
    {
        var trimmed = RequireName(name);
        var vehicles = await _places.GetVehiclesAsync();
        if (device is not null && vehicles.Any(v => v.Id != id && VehicleMatcher.IsSameDevice(v.BluetoothDeviceAddress, device.Address)))
        {
            throw new InvalidOperationException("Another vehicle already uses this Bluetooth device.");
        }

        Place vehicle;
        if (id is { } vehicleId)
        {
            vehicle = await RequirePlaceAsync(vehicleId);
            if (vehicle.Source != PlaceSource.Vehicle)
            {
                throw new InvalidOperationException("The place is not a vehicle.");
            }
        }
        else
        {
            vehicle = new Place
            {
                Id = Guid.NewGuid(),
                Source = PlaceSource.Vehicle,
                Status = PlaceStatus.Active,
                Icon = PlaceIcon.Car,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            };
        }

        vehicle.Name = trimmed;
        vehicle.BluetoothDeviceAddress = device?.Address;
        vehicle.BluetoothDeviceName = device?.Name;
        await _places.SavePlaceAsync(vehicle);
        _logger.LogInformation("Vehicle {PlaceId} saved, Bluetooth trigger {HasDevice}", vehicle.Id, device is not null);
        await _tracking.SyncTrackingAsync();
        return vehicle;
    }

    private async Task DismissAsync(Place place)
    {
        // The dismissed place keeps its cluster link; both block the area from being suggested again.
        place.Status = PlaceStatus.Dismissed;
        await _places.SavePlaceAsync(place);
        if (await _places.GetClusterOfPlaceAsync(place.Id) is { } cluster)
        {
            cluster.IsSuppressed = true;
            await _places.SaveClusterAsync(cluster);
        }

        _logger.LogInformation("Detected place {PlaceId} dismissed", place.Id);
    }

    private async Task<Place> RequirePlaceAsync(Guid id) =>
        await _places.GetPlaceAsync(id) ?? throw new KeyNotFoundException($"Place {id} does not exist.");

    private static string RequireName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name.Trim();
    }
}
