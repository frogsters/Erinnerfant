using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Base of start page items with secondary actions (issues #29, #64): the visible three-dot button, or a long press as a
/// silent alias, opens the shared full-width action sheet of the start page (<see cref="WidgetActionMenuViewModel"/>).
/// </summary>
public abstract partial class ActionMenuItemViewModel : ObservableObject
{
    private readonly WidgetActionMenuViewModel _coordinator;
    private IReadOnlyList<MenuActionViewModel> _menuActions = [];

    [ObservableProperty]
    private bool isMenuOpen;

    /// <summary>
    /// Initializes a new instance of the <see cref="ActionMenuItemViewModel"/> class.
    /// </summary>
    protected ActionMenuItemViewModel(WidgetActionMenuViewModel coordinator)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        _coordinator = coordinator;
    }

    /// <summary>Gets the name read by screen readers, e.g. the contact's name.</summary>
    public abstract string AccessibleName { get; }

    /// <summary>Gets the title of the action sheet; the accessible name unless an item has a shorter one.</summary>
    public virtual string MenuTitle => AccessibleName;

    /// <summary>Gets the line shown beneath the name in the action sheet, e.g. the address of a place; empty by default.</summary>
    public virtual string MenuSubtitle => string.Empty;

    /// <summary>Gets the actions of the menu.</summary>
    public IReadOnlyList<MenuActionViewModel> MenuActions => _menuActions;

    /// <summary>Gets a value indicating whether secondary actions exist; otherwise the three-dot button is hidden.</summary>
    public bool HasMenu => _menuActions.Count > 0;

    /// <summary>Gets the description of the three-dot button.</summary>
    public string MoreActionsDescription =>
        string.Format(CultureInfo.CurrentCulture, AppResources.DashboardMoreActionsFormat, AccessibleName);

    /// <summary>Opens the menu, e.g. after a long press; does nothing without actions, and screen readers only offer it with them.</summary>
    [RelayCommand(CanExecute = nameof(HasMenu))]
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
    protected bool HasSameMenuAs(ActionMenuItemViewModel other)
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
        OpenMenuCommand.NotifyCanExecuteChanged();
        if (IsMenuOpen && !HasMenu)
        {
            CloseMenu();
        }
    }
}
