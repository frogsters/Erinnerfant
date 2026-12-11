namespace Erinnerfant.Services.Accessibility;

/// <summary>
/// Accessibility preferences set in the operating system.
/// </summary>
/// <param name="FontScale">System font scale (1.0 = default; Android allows up to 2.0).</param>
/// <param name="IsHighContrastEnabled">Whether high contrast text or a high contrast level is turned on.</param>
public sealed record SystemAccessibilityState(double FontScale = 1.0, bool IsHighContrastEnabled = false)
{
    /// <summary>Gets the state of a device with default accessibility settings.</summary>
    public static SystemAccessibilityState Default { get; } = new();

    /// <summary>Gets whether the system font is enlarged.</summary>
    public bool IsFontEnlarged => FontScale > 1.0;
}
