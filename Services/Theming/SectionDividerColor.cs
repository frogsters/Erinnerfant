namespace Erinnerfant.Services.Theming;

/// <summary>
/// Derives the faint color of the line above the section titles of the start page from the page background (issue #81):
/// slightly darker than a light background, slightly lighter than a dark one, so it separates without competing.
/// </summary>
public static class SectionDividerColor
{
    /// <summary>Share of the text color mixed into the background in the normal palettes.</summary>
    public const double NormalAmount = 0.07;

    /// <summary>Share of the text color mixed into the background in the high contrast palettes, where the line may be clearer.</summary>
    public const double HighContrastAmount = 0.22;

    /// <summary>
    /// Mixes <paramref name="background"/> towards <paramref name="onBackground"/> by <see cref="NormalAmount"/>, or by
    /// <see cref="HighContrastAmount"/> when <paramref name="highContrast"/> is set.
    /// </summary>
    public static RgbColor Derive(RgbColor background, RgbColor onBackground, bool highContrast) =>
        background.Blend(onBackground, highContrast ? HighContrastAmount : NormalAmount);
}
