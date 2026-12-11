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
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum ContrastMode
{
    /// <summary>Calm palette meeting WCAG AA.</summary>
    Normal = 0,

    /// <summary>Maximum-contrast palette meeting WCAG AAA.</summary>
    High = 1,

    /// <summary>High contrast while the device asks for more contrast (Android accessibility settings), otherwise normal.</summary>
    System = 2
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
    Small = 3,

    /// <summary>Smallest text; also the fixed size of all settings pages.</summary>
    ExtraSmall = 4
}

/// <summary>
/// User-selectable appearance settings.
/// </summary>
/// <param name="Theme">Light, dark or system theme.</param>
/// <param name="Contrast">Normal, high or device-controlled contrast. An explicit choice always wins over the device.</param>
/// <param name="TextScale">Text size.</param>
/// <param name="UseDynamicColors">
/// Whether normal-contrast palettes follow the Material You wallpaper colors where the device supports them.
/// High contrast always keeps its fixed palettes.
/// </param>
/// <param name="MuteCardTones">
/// Whether the deep alert tone of newly arriving proactive cards is silenced while the app is open (issue #24).
/// System notifications in the background are not affected.
/// </param>
/// <param name="MinimumCallSeconds">
/// Minimum duration of a call, in seconds, for a contact to count as contacted (issue #22); the admin can lower it from
/// 60 down to 30 seconds, see <see cref="EvaluationLimits"/>.
/// </param>
/// <param name="MinimumTripMinutes">Minimum duration of a vehicle trip, in minutes, for it to count in scoring (issues #22, #26).</param>
/// <param name="MinimumTripMeters">Minimum distance of a vehicle trip, in meters, for it to count in scoring (issues #22, #26).</param>
public sealed record AppSettings(
    ThemeMode Theme = ThemeMode.System,
    ContrastMode Contrast = ContrastMode.System,
    TextScale TextScale = TextScale.Normal,
    bool UseDynamicColors = true,
    bool MuteCardTones = false,
    int MinimumCallSeconds = EvaluationLimits.DefaultMinimumCallSeconds,
    int MinimumTripMinutes = EvaluationLimits.DefaultMinimumTripMinutes,
    int MinimumTripMeters = EvaluationLimits.DefaultMinimumTripMeters);
