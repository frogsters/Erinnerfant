using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Clock;

/// <summary>
/// <see cref="IAlarmScheduler"/> for platforms without alarm support: alarms are kept but never ring.
/// </summary>
public sealed class UnsupportedAlarmScheduler : IAlarmScheduler
{
    private readonly ILogger<UnsupportedAlarmScheduler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnsupportedAlarmScheduler"/> class.
    /// </summary>
    public UnsupportedAlarmScheduler(ILogger<UnsupportedAlarmScheduler> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public void Schedule(DateTimeOffset triggerAt) => _logger.LogDebug("Alarms are not supported on this platform");

    /// <inheritdoc />
    public void Cancel()
    {
    }
}
