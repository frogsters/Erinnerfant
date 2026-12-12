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
/// <param name="ShowTamagotchi">
/// Whether the header shows the sky, the landscape and the elephant (issue #31): only when enabled in the settings and
/// in the normal view, never in the simple view or with high contrast.
/// </param>
/// <param name="TamagotchiScene">The landscape the elephant stands in.</param>
/// <param name="ShowAttentionCues">
/// Whether cards waiting for the senior breathe gently (issue #37): only with animations, in the normal view and with
/// normal contrast.
/// </param>
public sealed record DashboardAppearance(
    bool ShowDecorations,
    HelpButtonStyle HelpButtonStyle,
    bool AnimationsEnabled,
    bool ShowTamagotchi = false,
    TamagotchiScene TamagotchiScene = TamagotchiScene.Meadow,
    bool ShowAttentionCues = false)
{
    /// <summary>Gets the appearance of the given settings and system accessibility state.</summary>
    public static DashboardAppearance Resolve(AppSettings settings, SystemAccessibilityState system)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(system);

        var highContrast = ThemeResolver.UsesHighContrast(settings.Contrast, system.IsHighContrastEnabled);
        var showDecorations = !settings.SimpleView && !highContrast;
        return new DashboardAppearance(
            showDecorations,
            settings.HelpButtonStyle,
            AnimationsEnabled: !system.AreAnimationsReduced,
            ShowTamagotchi: showDecorations && settings.ShowTamagotchi,
            settings.TamagotchiScene,
            ShowAttentionCues: showDecorations && !system.AreAnimationsReduced);
    }
}
