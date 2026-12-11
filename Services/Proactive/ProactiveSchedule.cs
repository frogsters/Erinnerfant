namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Pure timing rules of the periodic worker (issue #22): the quiet hours and the global budget per hour and per day.
/// </summary>
public static class ProactiveSchedule
{
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    /// <summary>
    /// Gets a value indicating whether <paramref name="localTime"/> lies in the quiet hours, e.g. from 21:00 to 08:00;
    /// the start is quiet, the end is not.
    /// </summary>
    public static bool IsQuietTime(TimeOnly localTime, ProactiveWorkerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.QuietHoursStart <= options.QuietHoursEnd
            ? localTime >= options.QuietHoursStart && localTime < options.QuietHoursEnd
            : localTime >= options.QuietHoursStart || localTime < options.QuietHoursEnd;
    }

    /// <summary>Gets how many more hints may be delivered now without exceeding the hourly and the daily budget.</summary>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <param name="localDayStartUtc">The start of the current local day in UTC.</param>
    /// <param name="deliveriesUtc">When earlier hints were delivered, in UTC; at least of the current day and hour.</param>
    /// <param name="options">The budget.</param>
    /// <returns>The remaining budget, never negative.</returns>
    public static int GetRemainingBudget(DateTime nowUtc, DateTime localDayStartUtc, IEnumerable<DateTime> deliveriesUtc, ProactiveWorkerOptions options)
    {
        ArgumentNullException.ThrowIfNull(deliveriesUtc);
        ArgumentNullException.ThrowIfNull(options);

        var deliveries = deliveriesUtc.Where(d => d <= nowUtc).ToList();
        var lastHour = deliveries.Count(d => d > nowUtc - Hour);
        var today = deliveries.Count(d => d >= localDayStartUtc);
        return Math.Max(0, Math.Min(options.MaxPerHour - lastHour, options.MaxPerDay - today));
    }
}
