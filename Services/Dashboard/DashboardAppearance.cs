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
/// <param name="ShowAttentionCues">
/// Whether cards waiting for the senior breathe gently (issue #37): only with animations, in the normal view and with
/// normal contrast.
/// </param>
/// <param name="InteractionMode">
/// How the actions of cards, contacts, places and lists are opened (issues #42, #76): by a long press, the three-dot button
/// or both; chosen in the settings and independent of the simple view.
/// </param>
/// <param name="ShowContactNames">
/// Whether the grid of contacts shows the name beneath each round picture (issue #42): up to the text size "Normal";
/// at "Groß" and "Sehr groß" only the pictures are shown to save space, screen readers still read the names.
/// </param>
/// <param name="StacksTodayActions">
/// Whether the buttons "Notiz" and "Tagebuch" stand one beneath the other (issue #80): from "Groß" on, where
/// "Tagebuch" would otherwise break inside the word.
/// </param>
public sealed record DashboardAppearance(
    bool ShowDecorations,
    HelpButtonStyle HelpButtonStyle,
    bool AnimationsEnabled,
    bool ShowTamagotchi = false,
    bool ShowAttentionCues = false,
    InteractionMode InteractionMode = InteractionMode.Both,
    bool ShowContactNames = true,
    bool StacksTodayActions = false)
{
    /// <summary>Gets a value indicating whether the three-dot buttons are shown.</summary>
    public bool ShowMoreButtons => InteractionModePolicy.ShowsMoreButton(InteractionMode);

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
            ShowAttentionCues: showDecorations && !system.AreAnimationsReduced,
            InteractionMode: settings.InteractionMode,
            ShowContactNames: settings.TextScale is TextScale.ExtraSmall or TextScale.Small or TextScale.Normal,
            StacksTodayActions: DashboardLayoutMetrics.StacksTodayActions(settings.TextScale));
    }
}
