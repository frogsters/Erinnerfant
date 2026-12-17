namespace Erinnerfant.Services.Security;

/// <summary>
/// Default <see cref="IUserActivityMonitor"/> that keeps the last interaction as a lock-free timestamp.
/// </summary>
public sealed class UserActivityMonitor : IUserActivityMonitor
{
    private readonly TimeProvider _timeProvider;
    private long _lastActivityTicks;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserActivityMonitor"/> class.
    /// </summary>
    public UserActivityMonitor(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _lastActivityTicks = timeProvider.GetUtcNow().UtcTicks;
    }

    /// <inheritdoc />
    public DateTimeOffset LastActivity => new(Interlocked.Read(ref _lastActivityTicks), TimeSpan.Zero);

    /// <inheritdoc />
    public void ReportActivity() => Interlocked.Exchange(ref _lastActivityTicks, _timeProvider.GetUtcNow().UtcTicks);
}
