namespace Erinnerfant.Services.Clock;

/// <summary>
/// Tells views that show the wall clock when it may have moved on without them: at every full minute, after the system
/// time, date or time zone changed and when the app returns to the foreground after the device slept.
/// </summary>
/// <remarks>
/// The event may be raised on any thread. Platforms only watch the system while someone is subscribed, so subscribers
/// unsubscribe as soon as they no longer show the time.
/// </remarks>
public interface ISystemClockMonitor
{
    /// <summary>Raised when a shown time may be stale.</summary>
    event EventHandler? TimeChanged;
}
