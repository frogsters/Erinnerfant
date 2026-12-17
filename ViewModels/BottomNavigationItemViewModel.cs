using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry of the bottom navigation editor (issue #98): a chosen entry with buttons to move it up or down and to remove it,
/// or an entry that can still be added.
/// </summary>
public sealed partial class BottomNavigationItemViewModel
{
    private readonly Action<BottomNavigationItem, int> _move;
    private readonly Action<BottomNavigationItem> _remove;
    private readonly Action<BottomNavigationItem> _add;

    /// <summary>
    /// Initializes a new instance of the <see cref="BottomNavigationItemViewModel"/> class.
    /// </summary>
    /// <param name="item">The entry.</param>
    /// <param name="position">The position among the chosen entries, starting at 0; -1 for an entry not chosen yet.</param>
    /// <param name="chosenCount">The number of chosen entries.</param>
    /// <param name="canAdd">Whether another entry fits into the bar.</param>
    /// <param name="move">Moves the entry by the given number of positions.</param>
    /// <param name="remove">Removes the entry from the bar.</param>
    /// <param name="add">Adds the entry to the bar.</param>
    public BottomNavigationItemViewModel(
        BottomNavigationItem item,
        int position,
        int chosenCount,
        bool canAdd,
        Action<BottomNavigationItem, int> move,
        Action<BottomNavigationItem> remove,
        Action<BottomNavigationItem> add)
    {
        Item = item;
        Position = position;
        CanMoveUp = position > 0;
        CanMoveDown = position >= 0 && position < chosenCount - 1;
        CanAdd = canAdd;
        _move = move;
        _remove = remove;
        _add = add;
    }

    /// <summary>Gets the entry.</summary>
    public BottomNavigationItem Item { get; }

    /// <summary>Gets the position among the chosen entries, starting at 0.</summary>
    public int Position { get; }

    /// <summary>Gets the name shown in the bar.</summary>
    public string Title => TitleOf(Item);

    /// <summary>Gets the position as shown, starting at 2 because the start entry always comes first.</summary>
    public string PositionText => (Position + 2).ToString(CultureInfo.CurrentCulture);

    /// <summary>Gets a value indicating whether the entry can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether the entry can move down.</summary>
    public bool CanMoveDown { get; }

    /// <summary>Gets a value indicating whether the entry can be added, which needs a free place in the bar.</summary>
    public bool CanAdd { get; }

    /// <summary>Gets the screen reader text of the up button.</summary>
    public string MoveUpDescription => string.Format(CultureInfo.CurrentCulture, AppResources.DashboardSectionMoveUpFormat, Title);

    /// <summary>Gets the screen reader text of the down button.</summary>
    public string MoveDownDescription => string.Format(CultureInfo.CurrentCulture, AppResources.DashboardSectionMoveDownFormat, Title);

    /// <summary>Gets the screen reader text of the remove button.</summary>
    public string RemoveDescription => string.Format(CultureInfo.CurrentCulture, AppResources.BottomNavigationRemoveFormat, Title);

    /// <summary>Gets the screen reader text of the add button.</summary>
    public string AddDescription => string.Format(CultureInfo.CurrentCulture, AppResources.BottomNavigationAddFormat, Title);

    /// <summary>Gets the name of <paramref name="item"/> as shown in the bar.</summary>
    public static string TitleOf(BottomNavigationItem item) => item switch
    {
        BottomNavigationItem.Tasks => AppResources.NavTasks,
        BottomNavigationItem.Diary => AppResources.NavDiary,
        BottomNavigationItem.Appointments => AppResources.NavAppointments,
        BottomNavigationItem.Lists => AppResources.NavLists,
        BottomNavigationItem.Phone => AppResources.NavPhone,
        BottomNavigationItem.Games => AppResources.NavGames,
        BottomNavigationItem.Contacts => AppResources.NavContacts,
        _ => item.ToString()
    };

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => _move(Item, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => _move(Item, 1);

    [RelayCommand]
    private void Remove() => _remove(Item);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => _add(Item);
}
