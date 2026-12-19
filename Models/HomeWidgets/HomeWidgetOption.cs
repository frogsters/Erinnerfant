namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Kind of caregiver-editable setting offered by a widget (issue #149).
/// </summary>
public enum HomeWidgetOptionKind
{
    /// <summary>Favorite contact selection, manual up/down ordering and automatic reset (issue #96).</summary>
    ContactOrder = 0,

    /// <summary>Place selection for the places widget.</summary>
    PlaceSelection = 1,

    /// <summary>Single gallery selection.</summary>
    GalleryPicker = 2,

    /// <summary>Single list selection.</summary>
    ListPicker = 3,

    /// <summary>Game selection (or random game).</summary>
    GamePicker = 4,

    /// <summary>Internal app target selection for an icon widget.</summary>
    IconTargetPicker = 5,

    /// <summary>Maximum number of items displayed.</summary>
    ItemCount = 6,

    /// <summary>Boolean toggle.</summary>
    Toggle = 7,

    /// <summary>Arrangeable internal app icons and custom URL shortcuts (issue #160).</summary>
    ShortcutIcons = 8
}

/// <summary>
/// Describes one caregiver-editable option exposed by a widget provider (issue #149).
/// </summary>
/// <param name="Key">Stable option key.</param>
/// <param name="Label">Localized German label for the caregiver editor.</param>
/// <param name="Kind">Editor control kind.</param>
public sealed record HomeWidgetOption(string Key, string Label, HomeWidgetOptionKind Kind);
