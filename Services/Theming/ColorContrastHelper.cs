namespace Erinnerfant.Services.Theming;

/// <summary>
/// Deterministic WCAG 2.x contrast calculations used to keep every color combination readable.
/// </summary>
public static class ColorContrastHelper
{
    /// <summary>Minimum contrast for normal text (WCAG 1.4.3, level AA).</summary>
    public const double NormalText = 4.5;

    /// <summary>Minimum contrast for large text and essential UI components (WCAG 1.4.3 and 1.4.11).</summary>
    public const double LargeUi = 3.0;

    /// <summary>Minimum contrast for text in the high contrast palettes (WCAG 1.4.6, level AAA).</summary>
    public const double Enhanced = 7.0;

    private const double AdjustmentStep = 0.05;

    /// <summary>Gets the relative luminance between 0 (black) and 1 (white).</summary>
    public static double RelativeLuminance(RgbColor color) =>
        (0.2126 * Linearize(color.R)) + (0.7152 * Linearize(color.G)) + (0.0722 * Linearize(color.B));

    /// <summary>Gets the contrast ratio between 1:1 and 21:1; the order of the colors does not matter.</summary>
    public static double ContrastRatio(RgbColor first, RgbColor second)
    {
        var a = RelativeLuminance(first);
        var b = RelativeLuminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>Gets whether <paramref name="foreground"/> on <paramref name="background"/> reaches <paramref name="minimum"/>.</summary>
    public static bool MeetsContrast(RgbColor foreground, RgbColor background, double minimum) =>
        ContrastRatio(foreground, background) >= minimum;

    /// <summary>Gets black or white, whichever contrasts more with <paramref name="background"/>.</summary>
    public static RgbColor BestOfBlackAndWhite(RgbColor background) =>
        ContrastRatio(RgbColor.Black, background) >= ContrastRatio(RgbColor.White, background) ? RgbColor.Black : RgbColor.White;

    /// <summary>
    /// Returns <paramref name="foreground"/> if it is readable on <paramref name="background"/>; otherwise moves it
    /// step by step towards black or white (whichever contrasts more with the background) until
    /// <paramref name="minimum"/> is reached. The hue is kept as long as possible.
    /// </summary>
    /// <returns>The adjusted color, or black or white if even that does not reach <paramref name="minimum"/>.</returns>
    public static RgbColor EnsureContrast(RgbColor foreground, RgbColor background, double minimum)
    {
        if (MeetsContrast(foreground, background, minimum))
        {
            return foreground;
        }

        var target = BestOfBlackAndWhite(background);
        for (var amount = AdjustmentStep; amount < 1; amount += AdjustmentStep)
        {
            var candidate = foreground.Blend(target, amount);
            if (MeetsContrast(candidate, background, minimum))
            {
                return candidate;
            }
        }

        return target;
    }

    private static double Linearize(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
