namespace Erinnerfant.Services.Places;

/// <summary>
/// Adapts the location requests to the motion: frequent while moving or driving, minimal while standing still.
/// </summary>
public static class AdaptiveTrackingPolicy
{
    /// <summary>Requests while driving: every 15 seconds, precise.</summary>
    public static readonly TrackingInterval Driving = new(TimeSpan.FromSeconds(15), 25, TrackingAccuracy.High);

    /// <summary>Requests while moving: every 30 seconds, precise enough to tell stays apart.</summary>
    public static readonly TrackingInterval Moving = new(TimeSpan.FromSeconds(30), 15, TrackingAccuracy.Balanced);

    /// <summary>Requests while standing still: every 5 minutes at most and only after 50 m, network only.</summary>
    public static readonly TrackingInterval Standby = new(TimeSpan.FromMinutes(5), 50, TrackingAccuracy.LowPower);

    /// <summary>Gets the requests for <paramref name="mode"/>, or <c>null</c> for <see cref="TrackingMode.Off"/>.</summary>
    public static TrackingInterval? GetInterval(TrackingMode mode) => mode switch
    {
        TrackingMode.Driving => Driving,
        TrackingMode.Moving => Moving,
        TrackingMode.Standby => Standby,
        _ => null
    };

    /// <summary>
    /// Gets the mode for the latest motion: a running trip means driving, standing still means standby;
    /// an unknown motion keeps the current mode (moving after a start).
    /// </summary>
    public static TrackingMode ResolveMode(MotionState motion, bool isInTrip, TrackingMode current)
    {
        if (isInTrip)
        {
            return TrackingMode.Driving;
        }

        return motion switch
        {
            MotionState.Stationary => TrackingMode.Standby,
            MotionState.Walking or MotionState.Driving => TrackingMode.Moving,
            _ => current is TrackingMode.Off or TrackingMode.Driving ? TrackingMode.Moving : current
        };
    }
}
