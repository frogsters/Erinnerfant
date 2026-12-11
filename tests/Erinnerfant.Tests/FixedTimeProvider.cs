namespace Erinnerfant.Tests;

/// <summary>
/// A <see cref="TimeProvider"/> returning a settable instant in a fixed time zone.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly TimeZoneInfo _zone;

    public FixedTimeProvider(DateTimeOffset now, TimeZoneInfo? zone = null)
    {
        Now = now;
        _zone = zone ?? TimeZoneInfo.Utc;
    }

    public DateTimeOffset Now { get; set; }

    public override TimeZoneInfo LocalTimeZone => _zone;

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
}
