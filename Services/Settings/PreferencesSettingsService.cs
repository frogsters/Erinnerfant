using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// <see cref="ISettingsService"/> storing values in the platform preferences.
/// </summary>
public sealed class PreferencesSettingsService : ISettingsService
{
    private const string ThemeKey = "settings.theme";
    private const string ContrastKey = "settings.contrast";
    private const string TextScaleKey = "settings.textScale";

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
        _current = Load();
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

        _preferences.Set(ThemeKey, settings.Theme.ToString());
        _preferences.Set(ContrastKey, settings.Contrast.ToString());
        _preferences.Set(TextScaleKey, settings.TextScale.ToString());
        _current = settings;

        _logger.LogInformation("Settings saved: {Settings}", settings);
        Changed?.Invoke(this, settings);
    }

    private AppSettings Load() => new(
        Read(ThemeKey, ThemeMode.System),
        Read(ContrastKey, ContrastMode.Normal),
        Read(TextScaleKey, TextScale.Normal));

    private T Read<T>(string key, T fallback)
        where T : struct, Enum
    {
        var stored = _preferences.Get(key, fallback.ToString());
        if (Enum.TryParse<T>(stored, out var value) && Enum.IsDefined(value))
        {
            return value;
        }

        _logger.LogWarning("Invalid stored value '{Value}' for {Key}; using {Fallback}", stored, key, fallback);
        return fallback;
    }
}
