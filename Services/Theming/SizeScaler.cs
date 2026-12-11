using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Pure rules for scaling the base font sizes and layout spacing to a text size tier.
/// </summary>
public static class SizeScaler
{
    /// <summary>Smallest spacing a non-zero base value shrinks to, so neighboring elements never touch.</summary>
    public const double MinimumSpacing = 1;

    /// <summary>
    /// Gets the factor applied to all base spacing values. Spacing follows the in-app text size tier
    /// proportionally; the system font scale only enlarges text, so the layout does not grow twice.
    /// </summary>
    public static double GetSpacingScale(TextScale scale) => ThemeResolver.GetFontScale(scale);

    /// <summary>Scales a base font size by <paramref name="factor"/> to whole device-independent units.</summary>
    public static double ScaleFontSize(double baseSize, double factor) => Math.Round(baseSize * factor);

    /// <summary>
    /// Scales a base spacing value by <paramref name="factor"/> to whole device-independent units.
    /// Zero stays zero; any other value keeps at least <see cref="MinimumSpacing"/>.
    /// </summary>
    public static double ScaleSpacing(double baseSpacing, double factor)
    {
        if (baseSpacing <= 0 || !double.IsFinite(baseSpacing))
        {
            return 0;
        }

        return Math.Max(MinimumSpacing, Math.Round(baseSpacing * factor, MidpointRounding.AwayFromZero));
    }
}
