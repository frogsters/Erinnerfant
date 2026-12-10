namespace Erinnerfant.Models;

/// <summary>Color theme choice.</summary>
public enum ThemeMode
{
    /// <summary>Follow the device setting.</summary>
    System,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark
}

/// <summary>Contrast level of the color palette.</summary>
public enum ContrastMode
{
    /// <summary>Calm palette meeting WCAG AA.</summary>
    Normal,

    /// <summary>Maximum-contrast palette meeting WCAG AAA.</summary>
    High
}

/// <summary>Text size choice.</summary>
public enum TextScale
{
    /// <summary>Default sizes.</summary>
    Normal,

    /// <summary>Larger text.</summary>
    Large,

    /// <summary>Largest text.</summary>
    ExtraLarge
}

/// <summary>
/// User-selectable appearance settings.
/// </summary>
/// <param name="Theme">Light, dark or system theme.</param>
/// <param name="Contrast">Normal or high contrast.</param>
/// <param name="TextScale">Text size.</param>
public sealed record AppSettings(
    ThemeMode Theme = ThemeMode.System,
    ContrastMode Contrast = ContrastMode.Normal,
    TextScale TextScale = TextScale.Normal);
