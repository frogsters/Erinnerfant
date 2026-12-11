using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Admin use cases of places: manual places, reviewing suggestions and the vehicle.
/// </summary>
public interface IPlaceService
{
    /// <summary>Gets the active places without the vehicle (manual and kept suggestions), ordered by name.</summary>
    Task<IReadOnlyList<Place>> GetPlacesAsync();

    /// <summary>Gets the automatically detected places waiting for a decision, most visited first.</summary>
    Task<IReadOnlyList<Place>> GetSuggestionsAsync();

    /// <summary>Gets a place by id, or <c>null</c> if it does not exist.</summary>
    Task<Place?> GetPlaceAsync(Guid id);

    /// <summary>Gets the vehicle, or <c>null</c> if none is configured.</summary>
    Task<Place?> GetVehicleAsync();

    /// <summary>Creates or updates a manual place.</summary>
    /// <exception cref="ArgumentException">The name is empty, the position invalid or the radius out of range.</exception>
    /// <exception cref="KeyNotFoundException">The place to update does not exist.</exception>
    /// <exception cref="InvalidOperationException">The place to update is not a manual place.</exception>
    Task<Place> SaveManualPlaceAsync(ManualPlaceInput input);

    /// <summary>Renames a place; a suggestion stays a suggestion.</summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    /// <exception cref="KeyNotFoundException">The place does not exist.</exception>
    Task<Place> RenamePlaceAsync(Guid id, string name);

    /// <summary>Keeps a suggested place as an active place, optionally under a new name.</summary>
    /// <exception cref="KeyNotFoundException">The place does not exist.</exception>
    /// <exception cref="InvalidOperationException">The place is not a suggestion.</exception>
    Task<Place> KeepSuggestionAsync(Guid id, string? newName = null);

    /// <summary>
    /// Deletes a place. An automatically detected place is only marked as dismissed and its area is never
    /// suggested again; manual places and the vehicle are removed, their visits are kept.
    /// </summary>
    Task DeletePlaceAsync(Guid id);

    /// <summary>Creates or updates the vehicle and applies its Bluetooth device to the tracking.</summary>
    /// <param name="name">Display name; surrounding whitespace is removed.</param>
    /// <param name="device">The paired device that starts a trip, or <c>null</c> to detect trips by motion.</param>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or whitespace.</exception>
    Task<Place> SaveVehicleAsync(string name, BluetoothDeviceInfo? device);
}
