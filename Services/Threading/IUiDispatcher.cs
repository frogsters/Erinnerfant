namespace Erinnerfant.Services.Threading;

/// <summary>
/// Runs work on the UI thread, e.g. when a service raises an event from a background thread.
/// </summary>
public interface IUiDispatcher
{
    /// <summary>Queues <paramref name="action"/> on the UI thread, or runs it right away when already there.</summary>
    void Post(Action action);
}
