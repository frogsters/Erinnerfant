using Erinnerfant.Models.PermissionOverview;

namespace Erinnerfant.Services.PermissionOverview;

/// <summary>
/// Central overview of all Android permissions and system roles of Erinnerfant (issue #124): live status, whether the
/// related function is switched on, and the actions to grant them.
/// </summary>
public interface IPermissionsOverviewService
{
    /// <summary>Gets a value indicating whether the platform has Android permissions at all.</summary>
    bool IsSupported { get; }

    /// <summary>Reads the live status of every catalog entry in display order. Never throws.</summary>
    Task<IReadOnlyList<AppPermissionStatus>> GetStatusesAsync();

    /// <summary>Requests the permission or opens its system settings page. Never throws.</summary>
    Task RequestAsync(AppPermissionId id);

    /// <summary>Opens the Android app info page of Erinnerfant. Never throws.</summary>
    /// <returns><c>true</c> if the page was opened.</returns>
    Task<bool> OpenAppSettingsAsync();

    /// <summary>Counts the granted entries and the applicable entries, for the summary "X von Y erteilt".</summary>
    static (int Granted, int Total) CountGranted(IEnumerable<AppPermissionStatus> statuses)
    {
        var applicable = statuses.Where(s => s.IsApplicable).ToList();
        return (applicable.Count(s => s.IsGranted), applicable.Count);
    }
}
