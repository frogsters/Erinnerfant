namespace Erinnerfant.Services.Calls;

/// <summary>
/// <see cref="ICallMonitorScheduler"/> for platforms without call detection; schedules nothing.
/// </summary>
public sealed class UnsupportedCallMonitorScheduler : ICallMonitorScheduler
{
    /// <inheritdoc />
    public void Schedule()
    {
    }

    /// <inheritdoc />
    public void Cancel()
    {
    }
}
