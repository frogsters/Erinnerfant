namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Tasks of today for the task bar of the start page (issue #71): the open hint cards and the ones completed since the
/// start of the local day.
/// </summary>
/// <param name="Open">Cards still waiting to be done.</param>
/// <param name="Done">Cards completed today.</param>
public sealed record DashboardTaskProgress(int Open, int Done)
{
    /// <summary>Gets all tasks of today, open and done.</summary>
    public int Total => Open + Done;

    /// <summary>Gets the share of done tasks from 0 to 1; 0 while there is no task at all.</summary>
    public double Fraction => Total == 0 ? 0 : (double)Done / Total;

    /// <summary>Creates the progress, treating negative counts as none.</summary>
    public static DashboardTaskProgress Create(int open, int done) => new(Math.Max(0, open), Math.Max(0, done));

    /// <summary>Gets the start of the local day of <paramref name="now"/> in UTC, the lower bound of today's done tasks.</summary>
    public static DateTime StartOfLocalDayUtc(DateTimeOffset now) =>
        new DateTimeOffset(now.Date, now.Offset).UtcDateTime;
}
