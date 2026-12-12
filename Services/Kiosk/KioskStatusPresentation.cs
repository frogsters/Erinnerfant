namespace Erinnerfant.Services.Kiosk;

/// <summary>Texts and glyphs of the kiosk status bar, ready for any UI (issue #50).</summary>
/// <param name="TimeText">Time on the left, e.g. <c>14:05</c>.</param>
/// <param name="NetworkGlyph">Material icon of the connection.</param>
/// <param name="BatteryGlyph">Material icon of the battery, or <c>null</c> if the level is unknown.</param>
/// <param name="BatteryText">Battery level, e.g. <c>84 %</c>, or <c>null</c> if unknown.</param>
/// <param name="IsBatteryWarning">Whether the battery is shown in the warning color.</param>
/// <param name="MuteGlyph">Material icon of the silent or vibrate mode, or <c>null</c> while the phone rings.</param>
/// <param name="Description">Screen reader text of the whole bar.</param>
public sealed record KioskStatusPresentation(
    string TimeText,
    string NetworkGlyph,
    string? BatteryGlyph,
    string? BatteryText,
    bool IsBatteryWarning,
    string? MuteGlyph,
    string Description);
