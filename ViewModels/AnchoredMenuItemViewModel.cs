using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Base of start page items with secondary actions (issue #29): the three-dot button or a long press opens a menu
/// anchored directly beneath the item, never a sheet at the bottom of the screen.
/// </summary>
public abstract partial class AnchoredMenuItemViewModel : ObservableObject
{
    private readonly AnchoredMenuCoordinator _coordinator;
    private IReadOnlyList<MenuActionViewModel> _menuActions = [];

    [ObservableProperty]
    private bool isMenuOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnchoredMenuItemViewModel"/> class.
    /// </summary>
    protected AnchoredMenuItemViewModel(AnchoredMenuCoordinator coordinator)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        _coordinator = coordinator;
    }

    /// <summary>Gets the name read by screen readers, e.g. the contact's name.</summary>
    public abstract string AccessibleName { get; }

    /// <summary>Gets the actions of the menu.</summary>
    public IReadOnlyList<MenuActionViewModel> MenuActions => _menuActions;

    /// <summary>Gets a value indicating whether secondary actions exist; otherwise the three-dot button is hidden.</summary>
    public bool HasMenu => _menuActions.Count > 0;

    /// <summary>Gets the description of the three-dot button.</summary>
    public string MoreActionsDescription =>
        string.Format(CultureInfo.CurrentCulture, AppResources.DashboardMoreActionsFormat, AccessibleName);

    /// <summary>Opens the menu, e.g. after a long press; does nothing without actions.</summary>
    [RelayCommand]
    public void OpenMenu()
    {
        if (!HasMenu)
        {
            return;
        }

        _coordinator.NotifyOpened(this);
        IsMenuOpen = true;
    }

    /// <summary>Closes the menu.</summary>
    [RelayCommand]
    public void CloseMenu()
    {
        IsMenuOpen = false;
        _coordinator.NotifyClosed(this);
    }

    /// <summary>Opens a closed menu and closes an open one; used by the three-dot button.</summary>
    [RelayCommand]
    private void ToggleMenu()
    {
        if (IsMenuOpen)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    /// <summary>Gets a value indicating whether <paramref name="other"/> offers the same menu entries in the same order (issue #54).</summary>
    protected bool HasSameMenuAs(AnchoredMenuItemViewModel other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return MenuActions.Select(a => (a.Title, a.Glyph)).SequenceEqual(other.MenuActions.Select(a => (a.Title, a.Glyph)));
    }

    /// <summary>Sets the menu actions; each closes the menu before it runs.</summary>
    protected void SetMenuActions(IEnumerable<(string Title, string Glyph, Func<Task> Run)> actions)
    {
        _menuActions = actions
            .Select(a => new MenuActionViewModel(a.Title, a.Glyph, () =>
            {
                CloseMenu();
                return a.Run();
            }))
            .ToList();
        OnPropertyChanged(nameof(MenuActions));
        OnPropertyChanged(nameof(HasMenu));
    }
}
