namespace Erinnerfant.Models;

/// <summary>
/// How important a <see cref="SocialContact"/> is to the senior. Shown only as an icon, never as a number;
/// internally it sets how soon a gentle call reminder appears.
/// </summary>
/// <remarks>Stored as an integer: new members are appended only.</remarks>
public enum ContactImportance
{
    /// <summary>Not marked; shown without an icon.</summary>
    Unmarked = 0,

    /// <summary>Marked with a star.</summary>
    Star = 1,

    /// <summary>Marked with a heart, the closest contacts.</summary>
    Heart = 2
}
