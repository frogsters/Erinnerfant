namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Platform scheduling of the periodic worker, e.g. the Android JobScheduler; keeps the worker logic platform-free.
/// </summary>
public interface IProactiveWorkerScheduler
{
    /// <summary>Gets a value indicating whether the platform runs the worker in the background.</summary>
    bool IsSupported { get; }

    /// <summary>Schedules the periodic background run if it is not scheduled yet. Never throws.</summary>
    void Schedule();

    /// <summary>Cancels the periodic background run. Never throws.</summary>
    void Cancel();
}
