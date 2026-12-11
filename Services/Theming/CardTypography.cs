using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Typography of the proactive cards (issue #24): every card keeps the same height at every text size tier, so the
/// text inside is capped at the "Groß" tier, including the system font scale, while the rest of the app uses the full
/// chosen tier. Card labels therefore use the <see cref="GetKey">card font size keys</see> with platform font
/// auto-scaling switched off.
/// </summary>
public static class CardTypography
{
    /// <summary>Prefix of the resource keys of the capped card font sizes.</summary>
    public const string KeyPrefix = "Card";

    /// <summary>
    /// Constant height of a proactive card in device-independent units: room for the bold one-line title and the
    /// two-line text at the capped size, with the largest card padding.
    /// </summary>
    public const double CardHeight = 148;

    /// <summary>Diameter of the round photo or icon in the left column; not scaled.</summary>
    public const double AvatarSize = 56;

    /// <summary>Gets the largest tier used inside cards.</summary>
    public static TextScale MaxTextScale => TextScale.Large;

    /// <summary>Gets the largest factor applied to the base font sizes inside cards.</summary>
    public static double MaxFontScale => ThemeResolver.GetFontScale(MaxTextScale);

    /// <summary>
    /// Gets the factor applied to the base font sizes inside cards: the app's effective factor combined with the
    /// system font scale, capped at <see cref="MaxFontScale"/>.
    /// </summary>
    /// <param name="scale">The app's text size tier.</param>
    /// <param name="systemFontScale">The platform's font scale; invalid values count as 1.</param>
    public static double GetFontScale(TextScale scale, double systemFontScale)
    {
        var system = double.IsFinite(systemFontScale) && systemFontScale > 0 ? systemFontScale : 1.0;
        var combined = ThemeResolver.GetEffectiveFontScale(scale, system) * system;
        return Math.Min(combined, MaxFontScale);
    }

    /// <summary>Gets the key of the capped card size of <paramref name="fontSizeKey"/>.</summary>
    /// <param name="fontSizeKey">A key of <c>Resources/Themes/Sizes.xaml</c>, e.g. <c>FontSizeBody</c>.</param>
    public static string GetKey(string fontSizeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fontSizeKey);
        return KeyPrefix + fontSizeKey;
    }
}
