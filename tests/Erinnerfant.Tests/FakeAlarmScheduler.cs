using Erinnerfant.Services.Clock;

namespace Erinnerfant.Tests;

/// <summary>Records the ring scheduled by the alarm service.</summary>
internal sealed class FakeAlarmScheduler : IAlarmScheduler
{
    public DateTimeOffset? ScheduledAt { get; private set; }

    public void Schedule(DateTimeOffset triggerAt) => ScheduledAt = triggerAt.ToUniversalTime();

    public void Cancel() => ScheduledAt = null;
}
