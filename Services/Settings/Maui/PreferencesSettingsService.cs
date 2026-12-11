using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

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

        _preferences.Set(ThemeKey, SettingsValueParser.ToStoredValue(settings.Theme));
        _preferences.Set(ContrastKey, SettingsValueParser.ToStoredValue(settings.Contrast));
        _preferences.Set(TextScaleKey, SettingsValueParser.ToStoredValue(settings.TextScale));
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
        var stored = _preferences.Get(key, SettingsValueParser.ToStoredValue(fallback));
        if (SettingsValueParser.TryParse<T>(stored, out var value))
        {
            return value;
        }

        _logger.LogWarning("Invalid stored value '{Value}' for {Key}; using {Fallback}", stored, key, fallback);
        return fallback;
    }
}
