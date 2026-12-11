namespace Erinnerfant.ViewModels;

/// <summary>
/// Keeps at most one anchored context menu of the start page open (issue #29): opening a menu closes the previous one.
/// </summary>
public sealed class AnchoredMenuCoordinator
{
    private AnchoredMenuItemViewModel? _open;

    /// <summary>Gets the item whose menu is open, or <c>null</c>.</summary>
    public AnchoredMenuItemViewModel? OpenItem => _open;

    /// <summary>Closes the menu that is open and remembers <paramref name="item"/> as the open one.</summary>
    public void NotifyOpened(AnchoredMenuItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!ReferenceEquals(_open, item))
        {
            _open?.CloseMenu();
        }

        _open = item;
    }

    /// <summary>Forgets <paramref name="item"/> after its menu closed.</summary>
    public void NotifyClosed(AnchoredMenuItemViewModel item)
    {
        if (ReferenceEquals(_open, item))
        {
            _open = null;
        }
    }

    /// <summary>Closes the open menu, e.g. when the page is left or scrolled.</summary>
    public void CloseAll() => _open?.CloseMenu();
}
