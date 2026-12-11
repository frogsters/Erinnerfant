using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the per-installation <see cref="EmergencySettings"/>.
/// </summary>
public interface IEmergencySettingsStore
{
    /// <summary>Gets the stored settings, or the defaults if none are stored yet.</summary>
    Task<EmergencySettings> GetAsync();

    /// <summary>Stores the settings, replacing the previous ones.</summary>
    Task SaveAsync(EmergencySettings settings);
}
