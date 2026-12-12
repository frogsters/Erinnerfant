namespace Erinnerfant.Services.Proactive;

/// <summary>Timing rules of the gentle impulses (issue #37): the check-in windows and the cooldowns against fatigue.</summary>
public sealed record ProactiveEngagementOptions
{
    /// <summary>Gets the daily check-in windows: late morning, afternoon and early evening.</summary>
    public IReadOnlyList<CheckInWindow> Windows { get; init; } =
    [
        new(CheckInSlot.Morning, new TimeOnly(9, 0), new TimeOnly(11, 0)),
        new(CheckInSlot.Afternoon, new TimeOnly(14, 30), new TimeOnly(16, 30)),
        new(CheckInSlot.EarlyEvening, new TimeOnly(17, 30), new TimeOnly(19, 30))
    ];

    /// <summary>Gets the most check-ins per local day.</summary>
    public int MaxCheckInsPerDay { get; init; } = 3;

    /// <summary>Gets the shortest time between two check-ins.</summary>
    public TimeSpan MinimumCheckInGap { get; init; } = TimeSpan.FromHours(3);

    /// <summary>Gets how long the start page must have been unused before it greets again.</summary>
    public TimeSpan AppOpenPause { get; init; } = TimeSpan.FromMinutes(45);

    /// <summary>Gets the shortest time between two greetings, however often the app is opened.</summary>
    public TimeSpan AppOpenCooldown { get; init; } = TimeSpan.FromHours(2);
}
