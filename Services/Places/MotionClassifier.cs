using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Heuristic telling driving from walking and standing still: driving needs a sustained median speed
/// above <see cref="DrivingDetectionOptions.DrivingSpeedMetersPerSecond"/> on a straight route
/// (<see cref="DrivingDetectionOptions.MinimumStraightness"/>), which filters out GPS jumps.
/// </summary>
public static class MotionClassifier
{
    /// <summary>Classifies the motion in the recent positions.</summary>
    /// <param name="samples">Recent positions; only those within <see cref="DrivingDetectionOptions.Window"/> of the latest are used, but at least the last two.</param>
    /// <param name="options">Thresholds.</param>
    public static MotionState Classify(IEnumerable<LocationSample> samples, DrivingDetectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(options);

        var window = SelectWindow(samples.OrderBy(s => s.TimestampUtc).ToList(), options.Window);
        if (window.Count < 2)
        {
            return MotionState.Unknown;
        }

        var speeds = new List<double>(window.Count - 1);
        var pathLength = 0d;
        for (var i = 1; i < window.Count; i++)
        {
            var distance = GeoMath.DistanceMeters(Position(window[i - 1]), Position(window[i]));
            var seconds = (window[i].TimestampUtc - window[i - 1].TimestampUtc).TotalSeconds;
            pathLength += distance;
            speeds.Add(window[i].SpeedMetersPerSecond ?? (seconds > 0 ? distance / seconds : 0));
        }

        var span = window[^1].TimestampUtc - window[0].TimestampUtc;
        var displacement = GeoMath.DistanceMeters(Position(window[0]), Position(window[^1]));
        var straightness = pathLength > 0 ? displacement / pathLength : 0;
        var medianSpeed = Median(speeds);

        if (medianSpeed >= options.DrivingSpeedMetersPerSecond
            && window.Count >= options.MinimumDrivingSamples
            && span >= options.MinimumDrivingSpan
            && straightness >= options.MinimumStraightness)
        {
            return MotionState.Driving;
        }

        if (medianSpeed >= options.WalkingSpeedMetersPerSecond || displacement > options.StationaryRadiusMeters)
        {
            return MotionState.Walking;
        }

        return span >= options.MinimumStationarySpan ? MotionState.Stationary : MotionState.Unknown;
    }

    private static List<LocationSample> SelectWindow(List<LocationSample> ordered, TimeSpan window)
    {
        if (ordered.Count <= 2)
        {
            return ordered;
        }

        var from = ordered[^1].TimestampUtc - window;
        var start = Math.Min(ordered.FindIndex(s => s.TimestampUtc >= from), ordered.Count - 2);
        return ordered.GetRange(start, ordered.Count - start);
    }

    private static double Median(List<double> values)
    {
        values.Sort();
        var middle = values.Count / 2;
        return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
    }

    private static GeoCoordinate Position(LocationSample sample) => new(sample.Latitude, sample.Longitude);
}
