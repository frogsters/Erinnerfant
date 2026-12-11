namespace Erinnerfant.Services.Proactive;

/// <summary>
/// <see cref="IProactiveWorkerScheduler"/> of platforms without background scheduling yet; the worker then only runs while
/// the app is open.
/// </summary>
public sealed class UnsupportedProactiveWorkerScheduler : IProactiveWorkerScheduler
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public void Schedule()
    {
    }

    /// <inheritdoc />
    public void Cancel()
    {
    }
}
