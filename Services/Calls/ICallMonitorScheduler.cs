namespace Erinnerfant.Services.Calls;

/// <summary>
/// Schedules the platform's background check that calls <see cref="ICallLogService.CheckForNewCallAsync"/>
/// every few minutes, also while the app is closed.
/// </summary>
public interface ICallMonitorScheduler
{
    /// <summary>Schedules the background check; idempotent.</summary>
    void Schedule();

    /// <summary>Cancels the background check; idempotent.</summary>
    void Cancel();
}
