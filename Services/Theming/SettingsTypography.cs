using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Fixed typography of the settings pages: caregivers manage them, so they always use the smallest text size
/// tier and its spacing to show as much as possible at once, whatever text size the senior chose for the app.
/// </summary>
public static class SettingsTypography
{
    /// <summary>Prefix of the resource keys that keep the app's own font sizes inside a settings page, e.g. for the text size preview.</summary>
    public const string AppTierKeyPrefix = "AppTier";

    /// <summary>Gets the text size tier of every settings page.</summary>
    public static TextScale TextScale => TextScale.ExtraSmall;

    /// <summary>Gets the factor applied to the base font sizes on settings pages.</summary>
    public static double FontScale => ThemeResolver.GetFontScale(TextScale);

    /// <summary>Gets the factor applied to the base spacing on settings pages.</summary>
    public static double SpacingScale => SizeScaler.GetSpacingScale(TextScale);

    /// <summary>Gets the key under which the app-wide size of <paramref name="fontSizeKey"/> stays available on settings pages.</summary>
    /// <param name="fontSizeKey">A key of <c>Resources/Themes/Sizes.xaml</c>, e.g. <c>FontSizeBody</c>.</param>
    public static string GetAppTierKey(string fontSizeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fontSizeKey);
        return AppTierKeyPrefix + fontSizeKey;
    }
}
