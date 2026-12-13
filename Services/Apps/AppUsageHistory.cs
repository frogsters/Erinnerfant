namespace Erinnerfant.Services.Apps;

/// <summary>
/// Rules of the app usage history (issue #65): the most recent launch first, every app once, and only approved apps offered.
/// </summary>
public static class AppUsageHistory
{
    /// <summary>Key of the stored history.</summary>
    public const string StorageKey = "quickLaunch.recent";

    /// <summary>
    /// Number of remembered apps. More than the drawer shows, so the row stays filled after an app lost its approval.
    /// </summary>
    public const int MaxEntries = 12;

    /// <summary>Puts <paramref name="packageName"/> first and keeps at most <see cref="MaxEntries"/> distinct apps.</summary>
    /// <param name="history">The history, most recent first.</param>
    /// <param name="packageName">The app just started.</param>
    public static IReadOnlyList<string> Record(IEnumerable<string> history, string packageName)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentException.ThrowIfNullOrWhiteSpace(packageName);
        return new[] { packageName }
            .Concat(history)
            .Distinct(StringComparer.Ordinal)
            .Take(MaxEntries)
            .ToList();
    }

    /// <summary>Gets the first <paramref name="count"/> apps of the history that are still approved, most recent first.</summary>
    /// <param name="history">The history, most recent first.</param>
    /// <param name="approved">The package names the admin approved.</param>
    /// <param name="count">Maximum number of apps.</param>
    public static IReadOnlyList<string> SelectRecent(IEnumerable<string> history, IEnumerable<string> approved, int count)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(approved);
        var allowed = approved.ToHashSet(StringComparer.Ordinal);
        return history
            .Distinct(StringComparer.Ordinal)
            .Where(allowed.Contains)
            .Take(Math.Max(0, count))
            .ToList();
    }
}
