using Erinnerfant.Models;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// The rules of the three interaction modes of the start page tiles (issue #76): whether the three-dot button is shown,
/// what a long press does and how an existing simple view setting migrates. Free of MAUI types, so it is unit-tested.
/// </summary>
public static class InteractionModePolicy
{
    /// <summary>Gets a value indicating whether the three-dot button is shown.</summary>
    public static bool ShowsMoreButton(InteractionMode mode) => mode != InteractionMode.LongPressOnly;

    /// <summary>Gets a value indicating whether a long press opens the actions menu; otherwise it counts as a tap.</summary>
    public static bool OpensMenuOnLongPress(InteractionMode mode) => mode != InteractionMode.ButtonOnly;

    /// <summary>
    /// Gets a value indicating whether the three-dot button of a contact tile in the grid sits apart from the picture and
    /// the name instead of on the picture: when it is the only way to the menu.
    /// </summary>
    public static bool SeparatesMoreButton(InteractionMode mode) => mode == InteractionMode.ButtonOnly;

    /// <summary>
    /// Gets a value indicating whether a particular three-dot button is shown. A button apart from the content appears only
    /// when <see cref="SeparatesMoreButton"/> applies, and a button on the content that has such a twin (a contact in the
    /// grid) gives way to it then. Every other button is the only way to its menu and follows <see cref="ShowsMoreButton(InteractionMode)"/>.
    /// </summary>
    /// <param name="mode">The interaction mode.</param>
    /// <param name="isSeparate">Whether the button sits apart from the content.</param>
    /// <param name="hasSeparateTwin">Whether a button on the content has a twin apart from it.</param>
    public static bool ShowsMoreButton(InteractionMode mode, bool isSeparate, bool hasSeparateTwin) =>
        ShowsMoreButton(mode) && (isSeparate ? SeparatesMoreButton(mode) : !(hasSeparateTwin && SeparatesMoreButton(mode)));

    /// <summary>
    /// Gets the mode of a user who has none stored yet: the simple view used to hide the three-dot buttons, so it maps to
    /// <see cref="InteractionMode.LongPressOnly"/>, everything else to <see cref="InteractionMode.Both"/>.
    /// </summary>
    public static InteractionMode MigrateFromSimpleView(bool simpleView) =>
        simpleView ? InteractionMode.LongPressOnly : InteractionMode.Both;
}
