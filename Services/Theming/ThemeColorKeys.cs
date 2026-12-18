namespace Erinnerfant.Services.Theming;

/// <summary>
/// Resource keys shared by all palettes in <c>Resources/Themes</c>.
/// </summary>
public static class ThemeColorKeys
{
    /// <summary>Background of every page and the shell.</summary>
    public const string PageBackground = "PageBackground";

    /// <summary>Background of cards and the flyout.</summary>
    public const string Surface = "Surface";

    /// <summary>Card outline.</summary>
    public const string SurfaceStroke = "SurfaceStroke";

    /// <summary>Background of text inputs.</summary>
    public const string InputBackground = "InputBackground";

    /// <summary>Outline of inputs and options.</summary>
    public const string InputStroke = "InputStroke";

    /// <summary>Background of focused or highlighted areas.</summary>
    public const string FocusBackground = "FocusBackground";

    /// <summary>Main text color.</summary>
    public const string TextPrimary = "TextPrimary";

    /// <summary>Secondary text color.</summary>
    public const string TextSecondary = "TextSecondary";

    /// <summary>Placeholder text in inputs.</summary>
    public const string TextPlaceholder = "TextPlaceholder";

    /// <summary>Accent color of primary actions.</summary>
    public const string Primary = "Primary";

    /// <summary>Text and icons on <see cref="Primary"/>.</summary>
    public const string OnPrimary = "OnPrimary";

    /// <summary>Pressed state of primary actions.</summary>
    public const string PrimaryPressed = "PrimaryPressed";

    /// <summary>Pressed state of secondary actions.</summary>
    public const string SecondaryPressed = "SecondaryPressed";

    /// <summary>Errors and destructive actions.</summary>
    public const string Danger = "Danger";

    /// <summary>Background of disabled controls.</summary>
    public const string DisabledBackground = "DisabledBackground";

    /// <summary>Text of disabled controls.</summary>
    public const string DisabledText = "DisabledText";

    /// <summary>Fill of the red help button.</summary>
    public const string Emergency = "Emergency";

    /// <summary>Text and icons on <see cref="Emergency"/>.</summary>
    public const string OnEmergency = "OnEmergency";

    /// <summary>Fill of the pressed help button.</summary>
    public const string EmergencyPressed = "EmergencyPressed";

    /// <summary>Outline of the help button, keeping it visible against the page.</summary>
    public const string EmergencyStroke = "EmergencyStroke";

    /// <summary>Green fill of the ongoing-call status banner (issues #133, #134).</summary>
    public const string OngoingCallBanner = "OngoingCallBanner";

    /// <summary>Text and icons on <see cref="OngoingCallBanner"/>.</summary>
    public const string OnOngoingCallBanner = "OnOngoingCallBanner";

    /// <summary>
    /// Brush resources for brush-typed properties such as <c>Border.Stroke</c>, mapped to the color they mirror.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Brushes { get; } = new Dictionary<string, string>
    {
        ["SurfaceStrokeBrush"] = SurfaceStroke,
        ["InputStrokeBrush"] = InputStroke,
        ["PrimaryBrush"] = Primary,
        ["EmergencyStrokeBrush"] = EmergencyStroke
    };
}
