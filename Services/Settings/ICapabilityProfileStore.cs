using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Persists the caregiver's <see cref="CapabilityProfile"/> assessment so it can be revisited and adjusted later (issue #129).
/// </summary>
public interface ICapabilityProfileStore
{
    /// <summary>Gets the stored capability profile, or defaults when no assessment has been saved yet.</summary>
    CapabilityProfile Current { get; }

    /// <summary>Gets a value indicating whether an assessment has previously been saved.</summary>
    bool HasSavedProfile { get; }

    /// <summary>Saves <paramref name="profile"/>.</summary>
    void Save(CapabilityProfile profile);
}
