namespace Erinnerfant.Tests;

/// <summary>
/// A <see cref="TimeProvider"/> returning a settable instant in a settable time zone.
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    public FixedTimeProvider(DateTimeOffset now, TimeZoneInfo? zone = null)
    {
        Now = now;
        Zone = zone ?? TimeZoneInfo.Utc;
    }

    public DateTimeOffset Now { get; set; }

    public TimeZoneInfo Zone { get; set; }

    public override TimeZoneInfo LocalTimeZone => Zone;

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
}
