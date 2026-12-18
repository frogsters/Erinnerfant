namespace Erinnerfant.Services.Theming;

/// <summary>A foreground color that must stay readable on a background color of the same palette.</summary>
/// <param name="Foreground">Key of the foreground color.</param>
/// <param name="Background">Key of the background color.</param>
public sealed record ContrastPair(string Foreground, string Background);

/// <summary>
/// The color combinations every palette must keep readable. Used by the dynamic palette builder at runtime
/// and by the palette tests, so both check exactly the same pairs.
/// </summary>
public static class PaletteContrastRules
{
    /// <summary>Gets the text-on-background combinations (normal text, WCAG 1.4.3 / 1.4.6).</summary>
    public static IReadOnlyList<ContrastPair> TextPairs { get; } = new ContrastPair[]
    {
        new(ThemeColorKeys.TextPrimary, ThemeColorKeys.PageBackground),
        new(ThemeColorKeys.TextPrimary, ThemeColorKeys.Surface),
        new(ThemeColorKeys.TextPrimary, ThemeColorKeys.FocusBackground),

        // The inverted three-dot button of widgets.
        new(ThemeColorKeys.Surface, ThemeColorKeys.TextPrimary),
        new(ThemeColorKeys.TextSecondary, ThemeColorKeys.PageBackground),
        new(ThemeColorKeys.TextSecondary, ThemeColorKeys.Surface),
        new(ThemeColorKeys.OnPrimary, ThemeColorKeys.Primary),
        new(ThemeColorKeys.OnPrimary, ThemeColorKeys.PrimaryPressed),
        new(ThemeColorKeys.Primary, ThemeColorKeys.PageBackground),
        new(ThemeColorKeys.Primary, ThemeColorKeys.Surface),
        new(ThemeColorKeys.Primary, ThemeColorKeys.SecondaryPressed),
        new(ThemeColorKeys.TextPlaceholder, ThemeColorKeys.InputBackground),
        new(ThemeColorKeys.Danger, ThemeColorKeys.PageBackground),
        new(ThemeColorKeys.Danger, ThemeColorKeys.Surface),
        new(ThemeColorKeys.OnEmergency, ThemeColorKeys.Emergency),
        new(ThemeColorKeys.OnEmergency, ThemeColorKeys.EmergencyPressed),
        new(ThemeColorKeys.OnOngoingCallBanner, ThemeColorKeys.OngoingCallBanner)
    };

    /// <summary>Gets the outlines of interactive components (WCAG 1.4.11).</summary>
    public static IReadOnlyList<ContrastPair> ComponentPairs { get; } = new ContrastPair[]
    {
        new(ThemeColorKeys.InputStroke, ThemeColorKeys.InputBackground),
        new(ThemeColorKeys.InputStroke, ThemeColorKeys.PageBackground),
        new(ThemeColorKeys.EmergencyStroke, ThemeColorKeys.PageBackground)
    };

    /// <summary>Gets the minimum text contrast of a palette.</summary>
    public static double TextMinimum(bool highContrast) =>
        highContrast ? ColorContrastHelper.Enhanced : ColorContrastHelper.NormalText;

    /// <summary>Gets the minimum outline contrast; high contrast palettes use the text level.</summary>
    public static double ComponentMinimum(bool highContrast) =>
        highContrast ? ColorContrastHelper.Enhanced : ColorContrastHelper.LargeUi;

    /// <summary>Gets the combinations of <paramref name="palette"/> that miss their minimum contrast.</summary>
    public static IReadOnlyList<ContrastPair> FindViolations(ThemePalette palette, bool highContrast)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return Check(palette, TextPairs, TextMinimum(highContrast))
            .Concat(Check(palette, ComponentPairs, ComponentMinimum(highContrast)))
            .ToList();
    }

    private static IEnumerable<ContrastPair> Check(ThemePalette palette, IEnumerable<ContrastPair> pairs, double minimum) =>
        pairs.Where(p => !ColorContrastHelper.MeetsContrast(palette[p.Foreground], palette[p.Background], minimum));
}
