using System.Diagnostics.CodeAnalysis;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Derives a normal-contrast palette from Material You tokens and guarantees that every combination in
/// <see cref="PaletteContrastRules"/> stays readable. High contrast palettes never pass through here.
/// </summary>
public static class DynamicPaletteBuilder
{
    private const int MaxContrastPasses = 4;

    // State fills adapt to the content shown on them; all other pairs adjust their foreground.
    private static readonly HashSet<string> StateFills = new()
    {
        ThemeColorKeys.FocusBackground,
        ThemeColorKeys.SecondaryPressed,
        ThemeColorKeys.PrimaryPressed
    };

    /// <summary>
    /// Builds a dynamic palette. Error, help button and disabled colors are kept from <paramref name="basePalette"/>,
    /// colors that miss their minimum contrast are adjusted towards black or white.
    /// </summary>
    /// <param name="basePalette">The Erinnerfant palette of the same light/dark variant.</param>
    /// <param name="seed">The Material You tokens.</param>
    /// <param name="dark">Whether a dark palette is built.</param>
    /// <param name="palette">The accessible dynamic palette when successful.</param>
    /// <returns><c>false</c> if no accessible palette could be derived; callers keep <paramref name="basePalette"/>.</returns>
    public static bool TryBuild(ThemePalette basePalette, DynamicColorSeed seed, bool dark, [NotNullWhen(true)] out ThemePalette? palette)
    {
        ArgumentNullException.ThrowIfNull(basePalette);
        ArgumentNullException.ThrowIfNull(seed);

        var candidate = EnforceContrast(dark ? MapDark(basePalette, seed) : MapLight(basePalette, seed));
        palette = PaletteContrastRules.FindViolations(candidate, highContrast: false).Count == 0 ? candidate : null;
        return palette is not null;
    }

    /// <summary>
    /// Moves colors that miss their normal-contrast minimum towards black or white: state fills (focus and
    /// pressed backgrounds) adapt to their content, otherwise the foreground adapts to its background.
    /// Several passes are needed because a color can be the foreground of one pair and the background of another.
    /// </summary>
    public static ThemePalette EnforceContrast(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);

        var adjusted = palette;
        for (var pass = 0; pass < MaxContrastPasses; pass++)
        {
            var violations = PaletteContrastRules.FindViolations(adjusted, highContrast: false);
            if (violations.Count == 0)
            {
                break;
            }

            foreach (var pair in violations)
            {
                var minimum = PaletteContrastRules.ComponentPairs.Contains(pair)
                    ? PaletteContrastRules.ComponentMinimum(highContrast: false)
                    : PaletteContrastRules.TextMinimum(highContrast: false);
                var (moving, anchor) = StateFills.Contains(pair.Background)
                    ? (pair.Background, pair.Foreground)
                    : (pair.Foreground, pair.Background);
                adjusted = adjusted.With(moving, ColorContrastHelper.EnsureContrast(adjusted[moving], adjusted[anchor], minimum));
            }
        }

        return adjusted;
    }

    private static ThemePalette MapLight(ThemePalette basePalette, DynamicColorSeed seed) => basePalette with
    {
        PageBackground = seed.Neutral1[50],
        Surface = seed.Neutral1[10],
        SurfaceStroke = seed.Neutral2[200],
        InputBackground = seed.Neutral1[10],
        InputStroke = seed.Neutral2[500],
        FocusBackground = seed.Accent2[100],
        TextPrimary = seed.Neutral1[900],
        TextSecondary = seed.Neutral2[700],
        TextPlaceholder = seed.Neutral2[600],
        Primary = seed.Accent1[600],
        OnPrimary = seed.Accent1[0],
        PrimaryPressed = seed.Accent1[700],
        SecondaryPressed = seed.Accent2[100]
    };

    private static ThemePalette MapDark(ThemePalette basePalette, DynamicColorSeed seed) => basePalette with
    {
        PageBackground = seed.Neutral1[900],
        Surface = seed.Neutral1[800],
        SurfaceStroke = seed.Neutral2[700],
        InputBackground = seed.Neutral1[800],
        InputStroke = seed.Neutral2[400],
        FocusBackground = seed.Accent2[800],
        TextPrimary = seed.Neutral1[50],
        TextSecondary = seed.Neutral2[200],
        TextPlaceholder = seed.Neutral2[300],
        Primary = seed.Accent1[200],
        OnPrimary = seed.Accent1[800],
        PrimaryPressed = seed.Accent1[100],
        SecondaryPressed = seed.Accent2[800]
    };
}
