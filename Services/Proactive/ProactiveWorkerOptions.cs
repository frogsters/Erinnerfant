namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Rules of the periodic worker for proactive hints (issue #22): how often it runs, the global budget and the quiet hours.
/// </summary>
public sealed record ProactiveWorkerOptions
{
    /// <summary>Gets how often the worker runs in the background; within the 30 to 60 minutes of the concept.</summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromMinutes(45);

    /// <summary>Gets the local time from which no hints are delivered.</summary>
    public TimeOnly QuietHoursStart { get; init; } = new(21, 0);

    /// <summary>Gets the local time until which no hints are delivered.</summary>
    public TimeOnly QuietHoursEnd { get; init; } = new(8, 0);

    /// <summary>Gets the most hints delivered within any 60 minutes.</summary>
    public int MaxPerHour { get; init; } = 1;

    /// <summary>Gets the most hints delivered per local day; the concept allows three to four.</summary>
    public int MaxPerDay { get; init; } = 4;

    /// <summary>Gets how far back the rotation looks at earlier suggestions.</summary>
    public TimeSpan RotationWindow { get; init; } = TimeSpan.FromDays(7);

    /// <summary>Gets how long deliveries are kept in the ledger.</summary>
    public TimeSpan DeliveryRetention { get; init; } = TimeSpan.FromDays(30);
}
