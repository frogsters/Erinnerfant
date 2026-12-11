using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps <see cref="AppSettings"/> to and from stored key/value pairs. Missing or invalid values fall back
/// to the defaults, so settings written by older app versions keep working.
/// </summary>
public static class AppSettingsStorage
{
    /// <summary>Key of <see cref="AppSettings.Theme"/>.</summary>
    public const string ThemeKey = "settings.theme";

    /// <summary>Key of <see cref="AppSettings.Contrast"/>.</summary>
    public const string ContrastKey = "settings.contrast";

    /// <summary>Key of <see cref="AppSettings.TextScale"/>.</summary>
    public const string TextScaleKey = "settings.textScale";

    /// <summary>Key of <see cref="AppSettings.UseDynamicColors"/> (added in 1.5).</summary>
    public const string DynamicColorsKey = "settings.dynamicColors";

    /// <summary>Key of <see cref="AppSettings.MuteCardTones"/> (added with the proactive cards of issue #24).</summary>
    public const string MuteCardTonesKey = "settings.muteCardTones";

    private static readonly AppSettings Defaults = new();

    /// <summary>Gets the values to store for <paramref name="settings"/>.</summary>
    public static IReadOnlyDictionary<string, string> ToStoredValues(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new Dictionary<string, string>
        {
            [ThemeKey] = SettingsValueParser.ToStoredValue(settings.Theme),
            [ContrastKey] = SettingsValueParser.ToStoredValue(settings.Contrast),
            [TextScaleKey] = SettingsValueParser.ToStoredValue(settings.TextScale),
            [DynamicColorsKey] = SettingsValueParser.ToStoredValue(settings.UseDynamicColors),
            [MuteCardTonesKey] = SettingsValueParser.ToStoredValue(settings.MuteCardTones)
        };
    }

    /// <summary>Reads settings from stored values.</summary>
    /// <param name="read">Returns the stored value of a key, or <c>null</c> if none is stored.</param>
    /// <param name="logger">Receives a warning for every invalid stored value.</param>
    public static AppSettings FromStoredValues(Func<string, string?> read, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(logger);

        return new AppSettings(
            Read(read, ThemeKey, Defaults.Theme, SettingsValueParser.TryParse, logger),
            Read(read, ContrastKey, Defaults.Contrast, SettingsValueParser.TryParse, logger),
            Read(read, TextScaleKey, Defaults.TextScale, SettingsValueParser.TryParse, logger),
            Read(read, DynamicColorsKey, Defaults.UseDynamicColors, SettingsValueParser.TryParseFlag, logger),
            Read(read, MuteCardTonesKey, Defaults.MuteCardTones, SettingsValueParser.TryParseFlag, logger));
    }

    private delegate bool Parser<T>(string stored, out T value);

    private static T Read<T>(Func<string, string?> read, string key, T fallback, Parser<T> parse, ILogger logger)
    {
        var stored = read(key);
        if (stored is null)
        {
            return fallback;
        }

        if (parse(stored, out var value))
        {
            return value;
        }

        logger.LogWarning("Invalid stored value '{Value}' for {Key}; using {Fallback}", stored, key, fallback);
        return fallback;
    }
}
