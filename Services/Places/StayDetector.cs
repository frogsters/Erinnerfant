using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Finds stays in raw positions: consecutive positions within <see cref="PlaceDetectionOptions.StayRadiusMeters"/>
/// of their running center that span at least <see cref="PlaceDetectionOptions.MinimumStay"/>.
/// </summary>
/// <remarks>
/// A stay is only complete once a position outside of it shows that the senior left. The positions of the
/// last, still open group are reported as pending, so they are checked again together with later positions.
/// Long gaps between positions do not end a stay: while standing still the platform delivers few positions.
/// </remarks>
public static class StayDetector
{
    /// <summary>Detects the completed stays in <paramref name="samples"/>.</summary>
    public static StayDetectionResult Detect(IEnumerable<LocationSample> samples, PlaceDetectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(options);

        var stays = new List<DetectedStay>();
        var group = new List<GeoCoordinate>();
        DateTime groupStart = default, groupEnd = default;

        foreach (var sample in samples.OrderBy(s => s.TimestampUtc))
        {
            if (sample.AccuracyMeters > options.MaxAccuracyMeters)
            {
                continue;
            }

            var position = new GeoCoordinate(sample.Latitude, sample.Longitude);
            if (group.Count > 0 && GeoMath.DistanceMeters(GeoMath.Center(group), position) <= options.StayRadiusMeters)
            {
                group.Add(position);
                groupEnd = sample.TimestampUtc;
                continue;
            }

            if (group.Count > 0 && groupEnd - groupStart >= options.MinimumStay)
            {
                stays.Add(new DetectedStay(GeoMath.Center(group), groupStart, groupEnd));
            }

            group.Clear();
            group.Add(position);
            groupStart = groupEnd = sample.TimestampUtc;
        }

        return new StayDetectionResult(stays, group.Count > 0 ? groupStart : null);
    }
}
