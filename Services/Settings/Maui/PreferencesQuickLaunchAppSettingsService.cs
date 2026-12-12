using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="IQuickLaunchAppSettingsService"/> storing the package names in the platform preferences; no database
/// schema change is needed (issue #38).
/// </summary>
public sealed class PreferencesQuickLaunchAppSettingsService : IQuickLaunchAppSettingsService
{
    private readonly IPreferences _preferences;
    private readonly ILogger<PreferencesQuickLaunchAppSettingsService> _logger;
    private IReadOnlyList<string> _packageNames;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesQuickLaunchAppSettingsService"/> class.
    /// </summary>
    public PreferencesQuickLaunchAppSettingsService(IPreferences preferences, ILogger<PreferencesQuickLaunchAppSettingsService> logger)
    {
        _preferences = preferences;
        _logger = logger;
        _packageNames = QuickLaunchAppSettingsStorage.FromStoredValue(
            _preferences.Get(QuickLaunchAppSettingsStorage.PackagesKey, (string?)null),
            logger);
    }

    /// <inheritdoc />
    public event EventHandler<IReadOnlyList<string>>? Changed;

    /// <inheritdoc />
    public IReadOnlyList<string> PackageNames => _packageNames;

    /// <inheritdoc />
    public void Save(IReadOnlyList<string> packageNames)
    {
        ArgumentNullException.ThrowIfNull(packageNames);
        var normalized = QuickLaunchAppSettingsStorage.Normalize(packageNames, _logger);
        _preferences.Set(QuickLaunchAppSettingsStorage.PackagesKey, QuickLaunchAppSettingsStorage.ToStoredValue(normalized));
        _packageNames = normalized;
        _logger.LogInformation("Quick-launch apps saved: {Count} chosen", normalized.Count);
        Changed?.Invoke(this, normalized);
    }
}
