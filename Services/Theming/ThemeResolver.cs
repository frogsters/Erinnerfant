using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>The four available color palettes.</summary>
public enum PaletteKind
{
    /// <summary>Light, normal contrast.</summary>
    LightNormal,

    /// <summary>Light, high contrast.</summary>
    LightHigh,

    /// <summary>Dark, normal contrast.</summary>
    DarkNormal,

    /// <summary>Dark, high contrast.</summary>
    DarkHigh
}

/// <summary>
/// Pure mapping from <see cref="AppSettings"/> to palette and font scale.
/// </summary>
public static class ThemeResolver
{
    /// <summary>Selects the palette for the given settings.</summary>
    /// <param name="settings">The user settings.</param>
    /// <param name="systemIsDark">Whether the device currently uses a dark theme.</param>
    public static PaletteKind ResolvePalette(AppSettings settings, bool systemIsDark)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var dark = settings.Theme switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => systemIsDark
        };

        return (dark, settings.Contrast) switch
        {
            (false, ContrastMode.Normal) => PaletteKind.LightNormal,
            (false, ContrastMode.High) => PaletteKind.LightHigh,
            (true, ContrastMode.Normal) => PaletteKind.DarkNormal,
            _ => PaletteKind.DarkHigh
        };
    }

    /// <summary>Gets the factor applied to all base font sizes.</summary>
    public static double GetFontScale(TextScale scale) => scale switch
    {
        TextScale.Small => 0.85,
        TextScale.Large => 1.2,
        TextScale.ExtraLarge => 1.4,
        _ => 1.0
    };
}
