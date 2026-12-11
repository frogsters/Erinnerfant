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
/// <remarks>
/// Values are fixed explicitly: new options are appended, so stored settings never change meaning.
/// </remarks>
public enum TextScale
{
    /// <summary>Default sizes.</summary>
    Normal = 0,

    /// <summary>Larger text.</summary>
    Large = 1,

    /// <summary>Largest text.</summary>
    ExtraLarge = 2,

    /// <summary>Smaller text that fits more content on the screen.</summary>
    Small = 3
}

/// <summary>
/// User-selectable appearance settings.
/// </summary>
/// <param name="Theme">Light, dark or system theme.</param>
/// <param name="Contrast">Normal or high contrast.</param>
/// <param name="TextScale">Text size.</param>
/// <param name="UseDynamicColors">
/// Whether normal-contrast palettes follow the Material You wallpaper colors where the device supports them.
/// High contrast always keeps its fixed palettes.
/// </param>
public sealed record AppSettings(
    ThemeMode Theme = ThemeMode.System,
    ContrastMode Contrast = ContrastMode.Normal,
    TextScale TextScale = TextScale.Normal,
    bool UseDynamicColors = true);
