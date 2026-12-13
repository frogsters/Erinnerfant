using Erinnerfant.Services.Apps;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="IAppUsageHistoryService"/> storing the last started apps in the platform preferences (issue #65); no database
/// schema change is needed.
/// </summary>
public sealed class PreferencesAppUsageHistoryService : IAppUsageHistoryService
{
    private readonly IPreferences _preferences;
    private readonly ILogger<PreferencesAppUsageHistoryService> _logger;
    private IReadOnlyList<string> _recent;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesAppUsageHistoryService"/> class.
    /// </summary>
    public PreferencesAppUsageHistoryService(IPreferences preferences, ILogger<PreferencesAppUsageHistoryService> logger)
    {
        _preferences = preferences;
        _logger = logger;
        _recent = QuickLaunchAppSettingsStorage.FromStoredValue(_preferences.Get(AppUsageHistory.StorageKey, (string?)null), logger);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> RecentPackageNames => _recent;

    /// <inheritdoc />
    public void RecordLaunch(string packageName)
    {
        if (!QuickLaunchAppSettingsStorage.IsValidPackageName(packageName))
        {
            _logger.LogWarning("App launch of invalid package name '{Value}' not recorded", packageName);
            return;
        }

        _recent = AppUsageHistory.Record(_recent, packageName);
        try
        {
            _preferences.Set(AppUsageHistory.StorageKey, QuickLaunchAppSettingsStorage.ToStoredValue(_recent));
        }
        catch (Exception ex)
        {
            // The row "Zuletzt genutzt" is a convenience; a failed write must never disturb starting the app.
            _logger.LogWarning(ex, "Storing the app usage history failed");
        }
    }
}
