namespace Erinnerfant.Services.Apps;

/// <summary>
/// Remembers which apps were last started from Erinnerfant, for the row "Zuletzt genutzt" of the app drawer (issue #65).
/// Starts from the Android launcher are not seen.
/// </summary>
public interface IAppUsageHistoryService
{
    /// <summary>Gets the package names of the last started apps, most recent first and without duplicates.</summary>
    IReadOnlyList<string> RecentPackageNames { get; }

    /// <summary>Records that the app <paramref name="packageName"/> was just started; never throws.</summary>
    void RecordLaunch(string packageName);
}
