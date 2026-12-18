namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Static metadata describing one widget type offered by an internal app (issue #149).
/// </summary>
/// <param name="TypeKey">Stable widget type key (see <see cref="HomeWidgetTypes"/>).</param>
/// <param name="Category">App group in the caregiver catalog.</param>
/// <param name="Title">Localized German display name.</param>
/// <param name="Description">Short localized German explanation.</param>
/// <param name="Glyph">Material Icons glyph representing the widget.</param>
/// <param name="AllowedSizes">Display sizes supported by this widget.</param>
/// <param name="DefaultSize">Initial size when added by the caregiver.</param>
/// <param name="AllowMultiple">Whether multiple instances of this widget type may be placed on the start page.</param>
/// <param name="IsConfigurable">Whether the widget has instance-specific settings.</param>
/// <param name="RequiredFeature">Optional feature flag name required for this widget to be available.</param>
public sealed record HomeWidgetDescriptor(
    string TypeKey,
    HomeWidgetCategory Category,
    string Title,
    string Description,
    string Glyph,
    IReadOnlyList<HomeWidgetSize> AllowedSizes,
    HomeWidgetSize DefaultSize,
    bool AllowMultiple = false,
    bool IsConfigurable = false,
    string? RequiredFeature = null);
