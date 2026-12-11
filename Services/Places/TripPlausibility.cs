using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Plausibility filter of vehicle trips (issues #22, #26): a trip only counts in scoring and proactive evaluation if it
/// lasts at least <see cref="AppSettings.MinimumTripMinutes"/> and covers at least <see cref="AppSettings.MinimumTripMeters"/>.
/// Shorter trips stay logged as raw data.
/// </summary>
public static class TripPlausibility
{
    /// <summary>Gets a value indicating whether a trip passes the thresholds of <paramref name="settings"/>.</summary>
    /// <param name="duration">How long the trip took.</param>
    /// <param name="distanceMeters">The distance driven, or <c>null</c> if unknown; an unknown distance never passes.</param>
    /// <param name="settings">The settings with the thresholds.</param>
    public static bool IsPlausible(TimeSpan duration, double? distanceMeters, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return duration >= TimeSpan.FromMinutes(settings.MinimumTripMinutes)
            && distanceMeters is { } meters
            && meters >= settings.MinimumTripMeters;
    }
}
