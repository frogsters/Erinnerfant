using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Theming.Maui;

namespace Erinnerfant.Resources.Themes;

/// <summary>
/// Font sizes and spacing of the fixed settings text size (<see cref="SettingsTypography"/>). Merged into the
/// resources of every settings page, it overrides the app-wide sizes for that page only: the user's text size
/// setting stays untouched and the page is laid out in its final size right away.
/// </summary>
public sealed class SettingsSizes : ResourceDictionary
{
    /// <summary>Initializes a new instance of the <see cref="SettingsSizes"/> class.</summary>
    public SettingsSizes()
    {
        ScaledResources.AddTo(this, SettingsTypography.FontScale, SettingsTypography.SpacingScale);
    }
}
