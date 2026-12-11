using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Sums up the distance of a trip from its location samples for the plausibility filter (issues #22, #26).
/// </summary>
public static class TripDistance
{
    /// <summary>Samples less accurate than this are skipped, so GPS jumps do not inflate the distance.</summary>
    public const double MaxAccuracyMeters = 100;

    /// <summary>
    /// Gets the distance along consecutive samples in meters; inaccurate or invalid samples are skipped.
    /// </summary>
    /// <param name="samples">The samples of one trip in chronological order.</param>
    /// <returns>The distance, <c>0</c> for fewer than two usable samples.</returns>
    public static double Calculate(IEnumerable<LocationSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var distance = 0d;
        GeoCoordinate? previous = null;
        foreach (var sample in samples)
        {
            var position = new GeoCoordinate(sample.Latitude, sample.Longitude);
            if (!position.IsValid || sample.AccuracyMeters > MaxAccuracyMeters)
            {
                continue;
            }

            if (previous is { } from)
            {
                distance += GeoMath.DistanceMeters(from, position);
            }

            previous = position;
        }

        return distance;
    }
}
