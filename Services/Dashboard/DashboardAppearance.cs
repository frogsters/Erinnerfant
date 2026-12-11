using Erinnerfant.Models;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// What the start page shows besides its content (issue #29): the decorative place pictures and the ambient
/// background, the style of the help button and whether changes are animated.
/// </summary>
/// <param name="ShowDecorations">
/// Whether place pictures and the ambient gradient are shown: only in the normal view, never in the simple view or with
/// high contrast.
/// </param>
/// <param name="HelpButtonStyle">How the help button is shown.</param>
/// <param name="AnimationsEnabled">Whether the header, hints and menus move; off when the device removes animations.</param>
public sealed record DashboardAppearance(bool ShowDecorations, HelpButtonStyle HelpButtonStyle, bool AnimationsEnabled)
{
    /// <summary>Gets the appearance of the given settings and system accessibility state.</summary>
    public static DashboardAppearance Resolve(AppSettings settings, SystemAccessibilityState system)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(system);

        var highContrast = ThemeResolver.UsesHighContrast(settings.Contrast, system.IsHighContrastEnabled);
        return new DashboardAppearance(
            ShowDecorations: !settings.SimpleView && !highContrast,
            settings.HelpButtonStyle,
            AnimationsEnabled: !system.AreAnimationsReduced);
    }
}
