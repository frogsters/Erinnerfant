using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="ISettingsService"/> storing values in the platform preferences.
/// </summary>
public sealed class PreferencesSettingsService : ISettingsService
{
    private readonly IPreferences _preferences;
    private readonly ILogger<PreferencesSettingsService> _logger;
    private AppSettings _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesSettingsService"/> class.
    /// </summary>
    public PreferencesSettingsService(IPreferences preferences, ILogger<PreferencesSettingsService> logger)
    {
        _preferences = preferences;
        _logger = logger;
        _current = AppSettingsStorage.FromStoredValues(key => _preferences.Get(key, (string?)null), logger);
    }

    /// <inheritdoc />
    public event EventHandler<AppSettings>? Changed;

    /// <inheritdoc />
    public AppSettings Current => _current;

    /// <inheritdoc />
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings == _current)
        {
            return;
        }

        foreach (var (key, value) in AppSettingsStorage.ToStoredValues(settings))
        {
            _preferences.Set(key, value);
        }

        _current = settings;

        _logger.LogInformation("Settings saved: {Settings}", settings);
        Changed?.Invoke(this, settings);
    }
}
