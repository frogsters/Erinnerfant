using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the per-installation <see cref="PlaceTrackingSettings"/>.
/// </summary>
public interface IPlaceTrackingSettingsStore
{
    /// <summary>Gets the stored settings, or the defaults if none are stored yet.</summary>
    Task<PlaceTrackingSettings> GetAsync();

    /// <summary>
    /// Reads, changes and stores the settings in one transaction, so concurrent changes of different
    /// values (e.g. the admin's switch and the stay bookkeeping) never overwrite each other.
    /// </summary>
    /// <param name="update">Changes the settings in place.</param>
    /// <returns>The stored settings.</returns>
    Task<PlaceTrackingSettings> UpdateAsync(Action<PlaceTrackingSettings> update);
}
