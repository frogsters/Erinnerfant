namespace Erinnerfant.Services.Places;

/// <summary>
/// Thresholds of the motion heuristic that tells driving from walking and of the trip detection.
/// </summary>
public sealed record DrivingDetectionOptions
{
    /// <summary>Gets the time span of recent positions the motion is judged on.</summary>
    public TimeSpan Window { get; init; } = TimeSpan.FromMinutes(3);

    /// <summary>Gets the median speed in m/s from which a straight route counts as driving (about 22 km/h).</summary>
    public double DrivingSpeedMetersPerSecond { get; init; } = 6.0;

    /// <summary>
    /// Gets the minimum ratio of straight-line distance to travelled distance for driving; GPS jitter and
    /// strolling zig-zag and stay below it.
    /// </summary>
    public double MinimumStraightness { get; init; } = 0.7;

    /// <summary>Gets the minimum number of positions for driving.</summary>
    public int MinimumDrivingSamples { get; init; } = 3;

    /// <summary>Gets the minimum time span of the positions for driving, so a single fast fix is no trip.</summary>
    public TimeSpan MinimumDrivingSpan { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Gets the median speed in m/s from which the senior counts as moving.</summary>
    public double WalkingSpeedMetersPerSecond { get; init; } = 0.6;

    /// <summary>Gets the distance in meters within which the senior counts as standing still.</summary>
    public double StationaryRadiusMeters { get; init; } = 50;

    /// <summary>Gets the minimum time span of the positions for standing still.</summary>
    public TimeSpan MinimumStationarySpan { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>Gets how long a trip detected by motion continues without driving, e.g. at traffic lights.</summary>
    public TimeSpan TripEndDelay { get; init; } = TimeSpan.FromMinutes(3);
}
