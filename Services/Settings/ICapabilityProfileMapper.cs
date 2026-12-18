using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Purely maps a caregiver's <see cref="CapabilityProfile"/> assessment onto existing <see cref="AppSettings"/>
/// and a suggested <see cref="HomeScreenMode"/> (issue #129).
/// </summary>
public interface ICapabilityProfileMapper
{
    /// <summary>Applies <paramref name="profile"/> onto <paramref name="current"/> without losing unrelated settings.</summary>
    AppSettings Apply(AppSettings current, CapabilityProfile profile);

    /// <summary>
    /// Estimates the capability profile that best matches the current <paramref name="settings"/>, used to prefill the
    /// one-time re-run of setup for installations that never saved an assessment (issue #129).
    /// </summary>
    CapabilityProfile DeriveFrom(AppSettings settings);

    /// <summary>Suggests a fitting <see cref="HomeScreenMode"/> based on <paramref name="profile"/>.</summary>
    HomeScreenMode SuggestHomeScreenMode(CapabilityProfile profile);
}
