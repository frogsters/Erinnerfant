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
/// Pure mapping from <see cref="AppSettings"/> and the system preferences to palette, colors and font scale.
/// </summary>
public static class ThemeResolver
{
    /// <summary>
    /// Largest combined text scale (system font scale × in-app text size). Android itself allows up to 2.0;
    /// beyond that the large senior-friendly base sizes would clip text in buttons and rows.
    /// </summary>
    public const double MaxCombinedFontScale = 2.0;

    /// <summary>Selects the palette for the given settings.</summary>
    /// <param name="settings">The user settings.</param>
    /// <param name="systemIsDark">Whether the device currently uses a dark theme.</param>
    /// <param name="systemHighContrast">Whether the device asks for high contrast.</param>
    public static PaletteKind ResolvePalette(AppSettings settings, bool systemIsDark, bool systemHighContrast = false)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var dark = settings.Theme switch
        {
            ThemeMode.Dark => true,
            ThemeMode.Light => false,
            _ => systemIsDark
        };

        return (dark, UsesHighContrast(settings.Contrast, systemHighContrast)) switch
        {
            (false, false) => PaletteKind.LightNormal,
            (false, true) => PaletteKind.LightHigh,
            (true, false) => PaletteKind.DarkNormal,
            _ => PaletteKind.DarkHigh
        };
    }

    /// <summary>Gets whether the palette uses high contrast; an explicit in-app choice wins over the device.</summary>
    public static bool UsesHighContrast(ContrastMode contrast, bool systemHighContrast) => contrast switch
    {
        ContrastMode.High => true,
        ContrastMode.Normal => false,
        _ => systemHighContrast
    };

    /// <summary>Gets whether <paramref name="palette"/> is dark.</summary>
    public static bool IsDark(PaletteKind palette) => palette is PaletteKind.DarkNormal or PaletteKind.DarkHigh;

    /// <summary>
    /// Gets whether Material You colors replace the signature colors: only when the user keeps them on,
    /// the device supports them and the palette has normal contrast. High contrast is never tinted.
    /// </summary>
    public static bool ShouldUseDynamicColors(AppSettings settings, PaletteKind palette, bool dynamicColorsSupported)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.UseDynamicColors
            && dynamicColorsSupported
            && palette is PaletteKind.LightNormal or PaletteKind.DarkNormal;
    }

    /// <summary>Gets the factor applied to all base font sizes.</summary>
    public static double GetFontScale(TextScale scale) => scale switch
    {
        TextScale.ExtraSmall => 0.75,
        TextScale.Small => 0.85,
        TextScale.Large => 1.2,
        TextScale.ExtraLarge => 1.4,
        _ => 1.0
    };

    /// <summary>
    /// Gets the in-app factor applied to all base font sizes when the platform additionally scales text by
    /// <paramref name="systemFontScale"/>. Enlarging choices are reduced so the combined scale stays within
    /// <see cref="MaxCombinedFontScale"/>, but never below the system size; smaller choices are kept.
    /// </summary>
    public static double GetEffectiveFontScale(TextScale scale, double systemFontScale)
    {
        var factor = GetFontScale(scale);
        if (!double.IsFinite(systemFontScale) || systemFontScale <= 0)
        {
            return factor;
        }

        var capped = Math.Min(factor, MaxCombinedFontScale / systemFontScale);
        return Math.Max(capped, Math.Min(factor, 1.0));
    }
}
