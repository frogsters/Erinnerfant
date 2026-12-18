namespace Erinnerfant.Models;

/// <summary>The kind of small graphical preview (pseudo screenshot) shown on a visual selection card (issue #126).</summary>
public enum ChoicePreviewKind
{
    /// <summary>No preview; the option is shown as text only.</summary>
    None,

    /// <summary>A stylized phone showing where the red help button sits.</summary>
    HelpButton,

    /// <summary>A mini screen in the colors of a theme.</summary>
    Theme,

    /// <summary>A mini card comparing normal and high contrast.</summary>
    Contrast,

    /// <summary>A stepped "Aa" sample of a text size.</summary>
    TextSize,

    /// <summary>A mini phone as a normal app among other apps, or as the home screen (issue #131).</summary>
    HomeScreen,

    /// <summary>A mini phone with or without the pin that keeps the app in the foreground (issue #131).</summary>
    Pinning,

    /// <summary>A mini start page with pictures and color, or the calm simple view (issue #131).</summary>
    StartPageLook,

    /// <summary>A mini game briefing with or without the speaker of automatic read-aloud (issue #131).</summary>
    ReadAloud,

    /// <summary>A mini start page header with or without Eli the elephant (issue #131).</summary>
    Mascot,

    /// <summary>A mini button showing icon + small label, larger icon + label, or text only (issues #133, #134).</summary>
    ButtonPresentation,
}

/// <summary>
/// Describes the graphical preview of one choice on a visual selection card (issue #126). Colors are fixed hex values of
/// the previewed palette, independent of the currently active theme, so every card shows its own look.
/// </summary>
/// <param name="Kind">Which preview to draw.</param>
/// <param name="HelpStyle">The help button style shown in the phone wireframe, for <see cref="ChoicePreviewKind.HelpButton"/>.</param>
/// <param name="Background">Hex color of the previewed page background.</param>
/// <param name="Surface">Hex color of the previewed card surface.</param>
/// <param name="Stroke">Hex color of the previewed card outline.</param>
/// <param name="Text">Hex color of the previewed text.</param>
/// <param name="Accent">Hex color of the previewed accent.</param>
/// <param name="Alternate">The second preview shown beside the first in a split preview (device-controlled choices), or <see langword="null"/>.</param>
/// <param name="SampleFontSize">Font size of the "Aa" sample, for <see cref="ChoicePreviewKind.TextSize"/>.</param>
/// <param name="StrokeThickness">Outline thickness of the previewed card.</param>
public sealed record ChoicePreview(
    ChoicePreviewKind Kind,
    HelpButtonStyle HelpStyle = HelpButtonStyle.Prominent,
    string Background = "#FFFFFF",
    string Surface = "#FFFFFF",
    string Stroke = "#D3D9E1",
    string Text = "#1A1F26",
    string Accent = "#1D5BBF",
    ChoicePreview? Alternate = null,
    double SampleFontSize = 16,
    double StrokeThickness = 1,
    bool IsOn = false,
    ButtonPresentation ButtonMode = ButtonPresentation.IconWithLabel)
{
    /// <summary>Font size of the "Aa" sample at the normal text size.</summary>
    public const double BaseSampleFontSize = 20;

    /// <summary>Gets whether the preview shows two looks side by side.</summary>
    public bool IsSplit => Alternate is not null;

    /// <summary>Gets whether the preview shows only one look.</summary>
    public bool IsSingle => Alternate is null;

    /// <summary>Gets whether the wide red help strip beneath the header is drawn.</summary>
    public bool ShowsProminentHelp => Kind == ChoicePreviewKind.HelpButton && HelpStyle == HelpButtonStyle.Prominent;

    /// <summary>Gets whether the small red help button in the header is drawn.</summary>
    public bool ShowsCompactHelp => Kind == ChoicePreviewKind.HelpButton && HelpStyle == HelpButtonStyle.Compact;

    /// <summary>Gets whether the home screen preview shows the home bar and the Erinnerfant start page.</summary>
    public bool ShowsHomeScreen => Kind == ChoicePreviewKind.HomeScreen && IsOn;

    /// <summary>Gets whether the home screen preview shows other app icons around a normal app.</summary>
    public bool ShowsOtherApps => Kind == ChoicePreviewKind.HomeScreen && !IsOn;

    /// <summary>Gets whether the pinning preview shows the pin.</summary>
    public bool ShowsPin => Kind == ChoicePreviewKind.Pinning && IsOn;

    /// <summary>Gets whether the pinning preview shows the app without a pin.</summary>
    public bool ShowsUnpinned => Kind == ChoicePreviewKind.Pinning && !IsOn;

    /// <summary>Gets whether the start page preview shows the plain rows of the simple view.</summary>
    public bool ShowsPlainRows => Kind == ChoicePreviewKind.StartPageLook && IsOn;

    /// <summary>Gets whether the start page preview shows pictures and the color band of the normal view.</summary>
    public bool ShowsPictures => Kind == ChoicePreviewKind.StartPageLook && !IsOn;

    /// <summary>Gets whether the read-aloud preview shows the speaker.</summary>
    public bool ShowsSpeaker => Kind == ChoicePreviewKind.ReadAloud && IsOn;

    /// <summary>Gets whether the mascot preview shows Eli.</summary>
    public bool ShowsMascot => Kind == ChoicePreviewKind.Mascot && IsOn;

    /// <summary>Gets whether the button presentation preview shows a compact icon + small label.</summary>
    public bool ShowsCompactButton => Kind == ChoicePreviewKind.ButtonPresentation && ButtonMode == ButtonPresentation.IconWithLabel;

    /// <summary>Gets whether the button presentation preview shows a larger icon + label.</summary>
    public bool ShowsLargeIconButton => Kind == ChoicePreviewKind.ButtonPresentation && ButtonMode == ButtonPresentation.LargeIconWithLabel;

    /// <summary>Gets whether the button presentation preview shows text only.</summary>
    public bool ShowsTextOnlyButton => Kind == ChoicePreviewKind.ButtonPresentation && ButtonMode == ButtonPresentation.TextOnly;

    /// <summary>Creates the mini phone preview of using Erinnerfant as the home screen (<paramref name="asHomeScreen"/>) or as a normal app.</summary>
    public static ChoicePreview ForHomeScreen(bool asHomeScreen) => new(ChoicePreviewKind.HomeScreen, IsOn: asHomeScreen);

    /// <summary>Creates the mini phone preview of pinning the app (<paramref name="pinned"/>) or leaving it unpinned.</summary>
    public static ChoicePreview ForPinning(bool pinned) => new(ChoicePreviewKind.Pinning, IsOn: pinned);

    /// <summary>Creates the mini start page preview of the simple view (<paramref name="simple"/>) or the normal view.</summary>
    public static ChoicePreview ForStartPageLook(bool simple) => new(ChoicePreviewKind.StartPageLook, IsOn: simple);

    /// <summary>Creates the mini briefing preview with (<paramref name="readsAloud"/>) or without automatic read-aloud.</summary>
    public static ChoicePreview ForReadAloud(bool readsAloud) => new(ChoicePreviewKind.ReadAloud, IsOn: readsAloud);

    /// <summary>Creates the mini header preview with (<paramref name="shown"/>) or without Eli.</summary>
    public static ChoicePreview ForMascot(bool shown) => new(ChoicePreviewKind.Mascot, IsOn: shown);

    /// <summary>Creates the mini button preview for <paramref name="mode"/>.</summary>
    public static ChoicePreview ForButtonPresentation(ButtonPresentation mode) => new(ChoicePreviewKind.ButtonPresentation, ButtonMode: mode);

    /// <summary>Creates the phone wireframe preview of a help button style.</summary>
    public static ChoicePreview ForHelpButton(HelpButtonStyle style) => new(ChoicePreviewKind.HelpButton, HelpStyle: style);

    /// <summary>Creates the mini screen of a theme; the device setting shows light and dark side by side.</summary>
    public static ChoicePreview ForTheme(ThemeMode theme) => theme switch
    {
        ThemeMode.Light => Light,
        ThemeMode.Dark => Dark,
        _ => Light with { Alternate = Dark },
    };

    /// <summary>Creates the mini card of a contrast level; the device setting shows normal and high side by side.</summary>
    public static ChoicePreview ForContrast(ContrastMode contrast) => contrast switch
    {
        ContrastMode.Normal => NormalContrast,
        ContrastMode.High => HighContrast,
        _ => NormalContrast with { Alternate = HighContrast },
    };

    /// <summary>Creates the "Aa" sample of a text size, stepped by the same factors as the app text.</summary>
    public static ChoicePreview ForTextScale(TextScale scale) => new(
        ChoicePreviewKind.TextSize,
        SampleFontSize: Math.Round(BaseSampleFontSize * scale switch
        {
            TextScale.ExtraSmall => 0.75,
            TextScale.Small => 0.85,
            TextScale.Large => 1.2,
            TextScale.ExtraLarge => 1.4,
            _ => 1.0,
        }, 1));

    private static ChoicePreview Light { get; } = new(
        ChoicePreviewKind.Theme, Background: "#F6F7F9", Surface: "#FFFFFF", Stroke: "#D3D9E1", Text: "#1A1F26", Accent: "#1D5BBF");

    private static ChoicePreview Dark { get; } = new(
        ChoicePreviewKind.Theme, Background: "#0F1318", Surface: "#1A2029", Stroke: "#333D4A", Text: "#EEF1F5", Accent: "#8DB6F5");

    private static ChoicePreview NormalContrast { get; } = new(
        ChoicePreviewKind.Contrast, Background: "#F6F7F9", Surface: "#FFFFFF", Stroke: "#D3D9E1", Text: "#4A5565", Accent: "#1D5BBF");

    private static ChoicePreview HighContrast { get; } = new(
        ChoicePreviewKind.Contrast, Background: "#FFFFFF", Surface: "#FFFFFF", Stroke: "#000000", Text: "#000000", Accent: "#0A3677", StrokeThickness: 2.5);
}
