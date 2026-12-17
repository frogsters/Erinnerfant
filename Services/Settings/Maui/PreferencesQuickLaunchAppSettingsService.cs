using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="IQuickLaunchAppSettingsService"/> storing the package names (issue #38) and the favorites (issue #65) in the
/// platform preferences; no database schema change is needed.
/// </summary>
public sealed class PreferencesQuickLaunchAppSettingsService : IQuickLaunchAppSettingsService
{
    private readonly IPreferences _preferences;
    private readonly ILogger<PreferencesQuickLaunchAppSettingsService> _logger;
    private IReadOnlyList<string> _packageNames;
    private IReadOnlyList<string> _favoritePackageNames;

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
        var storedFavorites = _preferences.ContainsKey(QuickLaunchAppSettingsStorage.FavoritesKey)
            ? _preferences.Get(QuickLaunchAppSettingsStorage.FavoritesKey, string.Empty)
            : null;
        _favoritePackageNames = QuickLaunchAppSettingsStorage.FavoritesFromStoredValue(storedFavorites, _packageNames, logger);
    }

    /// <inheritdoc />
    public event EventHandler<IReadOnlyList<string>>? Changed;

    /// <inheritdoc />
    public IReadOnlyList<string> PackageNames => _packageNames;

    /// <inheritdoc />
    public IReadOnlyList<string> FavoritePackageNames => _favoritePackageNames;

    /// <inheritdoc />
    public bool ShowBadges => _preferences.Get(QuickLaunchAppSettingsStorage.ShowBadgesKey, true);

    /// <inheritdoc />
    public void Save(IReadOnlyList<string> packageNames, IReadOnlyCollection<string> favoritePackageNames)
    {
        ArgumentNullException.ThrowIfNull(packageNames);
        ArgumentNullException.ThrowIfNull(favoritePackageNames);
        var normalized = QuickLaunchAppSettingsStorage.Normalize(packageNames, _logger);
        var favorites = QuickLaunchAppSettingsStorage.RestrictToApproved(normalized, favoritePackageNames);
        _preferences.Set(QuickLaunchAppSettingsStorage.PackagesKey, QuickLaunchAppSettingsStorage.ToStoredValue(normalized));
        _preferences.Set(QuickLaunchAppSettingsStorage.FavoritesKey, QuickLaunchAppSettingsStorage.ToStoredValue(favorites));
        _packageNames = normalized;
        _favoritePackageNames = favorites;
        _logger.LogInformation("Quick-launch apps saved: {Count} approved, {Favorites} on the start page", normalized.Count, favorites.Count);
        Changed?.Invoke(this, normalized);
    }

    /// <inheritdoc />
    public void SetShowBadges(bool showBadges)
    {
        _preferences.Set(QuickLaunchAppSettingsStorage.ShowBadgesKey, showBadges);
        _logger.LogInformation("Notification badges on the app tiles switched {State}", showBadges ? "on" : "off");
    }
}
