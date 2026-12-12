namespace Erinnerfant.Models;

/// <summary>How the start page greets the senior after a longer pause (issue #37).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum AppOpenGreeting
{
    /// <summary>No greeting.</summary>
    Off = 0,

    /// <summary>A soft chime with a gentle vibration.</summary>
    Chime = 1,

    /// <summary>The soft chime followed by a short spoken suggestion.</summary>
    ChimeAndVoice = 2
}
