namespace Erinnerfant.Models;

/// <summary>
/// Preconfigured display package the setup assistant offers, from "still fit" to "no longer quite fit" (issue #117).
/// A package is only a starting point: every value it sets stays adjustable in the settings afterwards.
/// </summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored values never change meaning.</remarks>
public enum DisplayPackage
{
    /// <summary>Small text, normal view with the elephant, long press and three-dot button ("Noch fit").</summary>
    StillFit = 0,

    /// <summary>Normal text, normal view with the elephant, long press and three-dot button ("Leicht unterstützt").</summary>
    LightlySupported = 1,

    /// <summary>Large text, simple view, only the three-dot button ("Deutlich unterstützt").</summary>
    ClearlySupported = 2,

    /// <summary>Largest text, simple view, high contrast, only the three-dot button ("Stark unterstützt").</summary>
    StronglySupported = 3
}
