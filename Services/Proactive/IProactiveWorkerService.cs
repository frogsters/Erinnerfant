namespace Erinnerfant.Services.Proactive;

/// <summary>
/// The periodic worker for proactive hints (issue #22): wakes up every 30 to 60 minutes and on app start, asks its
/// producers in priority order and delivers due cards through the card system (#24) within the global budget, outside
/// the quiet hours and not in a category the user dismissed today.
/// </summary>
public interface IProactiveWorkerService
{
    /// <summary>Runs the worker once; concurrent calls return <see cref="ProactiveRunResult.AlreadyRunning"/>. Never throws.</summary>
    /// <param name="cancellationToken">Cancels the run, e.g. when the system stops the background job.</param>
    Task<ProactiveRunResult> RunAsync(CancellationToken cancellationToken = default);
}
