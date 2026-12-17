namespace Erinnerfant.Services.Clock;

/// <summary>
/// <see cref="ISystemClockMonitor"/> for platforms without system clock broadcasts; the minute timer of each view keeps
/// the clock current on its own.
/// </summary>
public sealed class UnsupportedSystemClockMonitor : ISystemClockMonitor
{
    /// <inheritdoc />
    public event EventHandler? TimeChanged
    {
        add { }
        remove { }
    }
}
