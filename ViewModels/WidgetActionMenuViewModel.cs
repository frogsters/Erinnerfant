using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The one action menu of the start page (issues #64, #63): the three-dot button or a long press on a hint, contact, place
/// or list opens the same full-width sheet over a dimmed backdrop, with the item's name as title and large action buttons.
/// The sheet never depends on the width of the tapped tile, so a narrow grid column can no longer squeeze it. At most one
/// item's menu is open at a time.
/// </summary>
public sealed partial class WidgetActionMenuViewModel : ObservableObject
{
    private ActionMenuItemViewModel? _open;

    /// <summary>Gets the item whose menu is open, or <c>null</c>.</summary>
    public ActionMenuItemViewModel? OpenItem => _open;

    /// <summary>Gets a value indicating whether the sheet is shown.</summary>
    public bool IsOpen => _open is not null;

    /// <summary>Gets the title of the sheet: the name of the item, e.g. the contact's name.</summary>
    public string Title => _open?.MenuTitle ?? string.Empty;

    /// <summary>Gets the line beneath the title, e.g. the address of a place; empty if the item has none.</summary>
    public string Subtitle => _open?.MenuSubtitle ?? string.Empty;

    /// <summary>Gets a value indicating whether <see cref="Subtitle"/> is shown.</summary>
    public bool HasSubtitle => Subtitle.Length > 0;

    /// <summary>Gets the actions of the open item; empty while the sheet is closed.</summary>
    public IReadOnlyList<MenuActionViewModel> Actions => _open?.MenuActions ?? [];

    /// <summary>Closes the menu that is open and shows the one of <paramref name="item"/>.</summary>
    public void NotifyOpened(ActionMenuItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (ReferenceEquals(_open, item))
        {
            return;
        }

        _open?.CloseMenu();
        Show(item);
    }

    /// <summary>Forgets <paramref name="item"/> after its menu closed.</summary>
    public void NotifyClosed(ActionMenuItemViewModel item)
    {
        if (ReferenceEquals(_open, item))
        {
            Show(null);
        }
    }

    /// <summary>Closes the open menu, e.g. when the page is left, the hints change or the back button is pressed.</summary>
    public void CloseAll() => _open?.CloseMenu();

    /// <summary>Closes the sheet; used by the close button and a tap on the dimmed backdrop.</summary>
    [RelayCommand]
    private void Close() => CloseAll();

    private void Show(ActionMenuItemViewModel? item)
    {
        if (_open is not null)
        {
            _open.PropertyChanged -= OnOpenItemChanged;
        }

        _open = item;
        if (_open is not null)
        {
            _open.PropertyChanged += OnOpenItemChanged;
        }

        OnPropertyChanged(nameof(OpenItem));
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(HasSubtitle));
        OnPropertyChanged(nameof(Actions));
    }

    private void OnOpenItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A reload may hand the open item new actions; the sheet follows instead of offering stale ones.
        if (e.PropertyName == nameof(ActionMenuItemViewModel.MenuActions))
        {
            OnPropertyChanged(nameof(Actions));
        }
    }
}
