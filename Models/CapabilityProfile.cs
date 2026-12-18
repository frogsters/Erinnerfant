namespace Erinnerfant.Models;

/// <summary>
/// Friendly everyday support level for one capability area in the setup assistant (issue #129).
/// </summary>
/// <remarks>Values are fixed explicitly: stored preferences rely on these numeric values.</remarks>
public enum CapabilityLevel
{
    /// <summary>No extra support needed in this area.</summary>
    Independent = 0,

    /// <summary>Moderate, comfortable support helps in everyday life.</summary>
    SomeSupport = 1,

    /// <summary>Strong, calm and maximum-clarity support is helpful.</summary>
    StrongSupport = 2
}

/// <summary>
/// The five everyday capability areas assessed during caregiver setup (issue #129), replacing the four coarse display packages.
/// </summary>
/// <param name="Vision">Seeing and reading text/icons on the screen.</param>
/// <param name="Hearing">Hearing tones, chimes and spoken instructions.</param>
/// <param name="Dexterity">Hands and fine motor comfort when tapping buttons.</param>
/// <param name="Memory">Memory, orientation and need for a calm start page.</param>
/// <param name="PhoneExperience">Familiarity with smartphones in daily life.</param>
public sealed record CapabilityProfile(
    CapabilityLevel Vision = CapabilityLevel.Independent,
    CapabilityLevel Hearing = CapabilityLevel.Independent,
    CapabilityLevel Dexterity = CapabilityLevel.Independent,
    CapabilityLevel Memory = CapabilityLevel.SomeSupport,
    CapabilityLevel PhoneExperience = CapabilityLevel.SomeSupport);
