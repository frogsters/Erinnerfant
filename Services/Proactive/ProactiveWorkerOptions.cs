namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Rules of the periodic worker for proactive hints (issue #22): how often it runs, and the global budget; the quiet hours are a setting (issue #37).
/// </summary>
public sealed record ProactiveWorkerOptions
{
    /// <summary>Gets how often the worker runs in the background; within the 30 to 60 minutes of the concept.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(45);

    /// <summary>Gets the most hints delivered within any 60 minutes.</summary>
    public int MaxPerHour { get; init; } = 1;

    /// <summary>
    /// Gets the most hints delivered per local day: up to five check-ins (issue #53) plus the reminders, the morning
    /// invitation and the other hints.
    /// </summary>
    public int MaxPerDay { get; init; } = 8;

    /// <summary>Gets how far back the rotation looks at earlier suggestions.</summary>
    public TimeSpan RotationWindow { get; init; } = TimeSpan.FromDays(7);

    /// <summary>Gets how long deliveries are kept in the ledger.</summary>
    public TimeSpan DeliveryRetention { get; init; } = TimeSpan.FromDays(30);
}
