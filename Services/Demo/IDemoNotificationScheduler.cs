namespace Erinnerfant.Services.Demo;

/// <summary>
/// Platform side of the delayed demo notifications (issue #73): wakes the app after the delay even when the screen was
/// locked meanwhile, then shows the notification through <see cref="IDemoNotificationService.ShowAsync"/>.
/// </summary>
public interface IDemoNotificationScheduler
{
    /// <summary>Schedules a demo notification of <paramref name="kind"/>, replacing a pending one of the same kind.</summary>
    /// <param name="kind">The kind of notification.</param>
    /// <param name="delay">The time until the notification; at least one second.</param>
    void Schedule(DemoNotificationKind kind, TimeSpan delay);
}
