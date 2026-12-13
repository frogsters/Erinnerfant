using Erinnerfant.Resources.Themes;

namespace Erinnerfant.Services.Theming.Maui;

/// <summary>
/// Builds the font size and spacing resources of one text size tier from <see cref="Sizes"/> and <see cref="Spacing"/>.
/// </summary>
internal static class ScaledResources
{
    /// <summary>
    /// Creates the app-wide dictionary with every font size scaled by <paramref name="fontScale"/> and every spacing
    /// value by <paramref name="spacingScale"/>. Each font size is also stored under its app tier key
    /// (<see cref="SettingsTypography.GetAppTierKey"/>), which settings pages do not override, and scaled by
    /// <paramref name="cardFontScale"/> under its card key (<see cref="CardTypography.GetKey"/>).
    /// </summary>
    public static ResourceDictionary CreateAppWide(double fontScale, double spacingScale, double cardFontScale)
    {
        var scaled = new ResourceDictionary();
        AddTo(scaled, fontScale, spacingScale);
        foreach (var (key, value) in new Sizes())
        {
            if (value is double size)
            {
                scaled[SettingsTypography.GetAppTierKey(key)] = SizeScaler.ScaleFontSize(size, fontScale);
                scaled[CardTypography.GetKey(key)] = SizeScaler.ScaleFontSize(size, cardFontScale);
            }
        }

        return scaled;
    }

    /// <summary>Adds every font size scaled by <paramref name="fontScale"/> and every spacing value by <paramref name="spacingScale"/> to <paramref name="target"/>.</summary>
    public static void AddTo(ResourceDictionary target, double fontScale, double spacingScale)
    {
        ArgumentNullException.ThrowIfNull(target);

        foreach (var (key, value) in new Sizes())
        {
            if (value is double size)
            {
                target[key] = SizeScaler.ScaleFontSize(size, fontScale);
            }
        }

        foreach (var (key, value) in new Spacing())
        {
            target[key] = value switch
            {
                double spacing => SizeScaler.ScaleSpacing(spacing, spacingScale),
                Thickness thickness => new Thickness(
                    ScaleThicknessPart(thickness.Left, spacingScale),
                    ScaleThicknessPart(thickness.Top, spacingScale),
                    ScaleThicknessPart(thickness.Right, spacingScale),
                    ScaleThicknessPart(thickness.Bottom, spacingScale)),
                _ => value
            };
        }
    }

    /// <summary>
    /// Scales one part of a thickness. A negative part (e.g. a margin that cancels the page padding) keeps its sign and
    /// scales with the same magnitude, so it still matches the padding at every text size.
    /// </summary>
    private static double ScaleThicknessPart(double value, double scale) =>
        value < 0 ? -SizeScaler.ScaleSpacing(-value, scale) : SizeScaler.ScaleSpacing(value, scale);
}
