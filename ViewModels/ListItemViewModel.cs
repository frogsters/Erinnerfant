using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry on the list detail page. A tap checks it off with a large check mark; on an active list a long press or
/// the three-dot button opens "Bearbeiten" and "Löschen" (issue #107).
/// </summary>
public sealed partial class ListItemViewModel : ActionMenuItemViewModel
{
    private readonly Func<ListItemViewModel, Task> _toggle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName), nameof(MoreActionsDescription))]
    private bool isChecked;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName), nameof(MoreActionsDescription), nameof(MenuTitle))]
    private string text;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListItemViewModel"/> class.
    /// </summary>
    /// <param name="item">The entry.</param>
    /// <param name="menus">The action sheet of the page.</param>
    /// <param name="toggle">Called when the user taps the entry to check or uncheck it.</param>
    /// <param name="edit">Called by "Bearbeiten"; <c>null</c> together with <paramref name="delete"/> for an entry without actions.</param>
    /// <param name="delete">Called by "Löschen"; <c>null</c> together with <paramref name="edit"/> for an entry without actions.</param>
    public ListItemViewModel(
        ListItem item,
        WidgetActionMenuViewModel menus,
        Func<ListItemViewModel, Task> toggle,
        Func<ListItemViewModel, Task>? edit = null,
        Func<ListItemViewModel, Task>? delete = null)
        : base(menus)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(toggle);
        Id = item.Id;
        text = item.Text;
        isChecked = item.IsChecked;
        _toggle = toggle;

        if (edit is not null && delete is not null)
        {
            SetMenuActions(
            [
                (AppResources.ListItemMenuEdit, Icons.Edit, () => edit(this)),
                (AppResources.ListItemMenuDelete, Icons.Delete, () => delete(this))
            ]);
        }
    }

    /// <summary>Gets the entry id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the text announced by screen readers, including the state.</summary>
    public override string AccessibleName =>
        $"{Text}, {(IsChecked ? AppResources.ListItemStateDone : AppResources.ListItemStateOpen)}";

    /// <inheritdoc />
    public override string MenuTitle => Text;

    [RelayCommand]
    private Task ToggleAsync() => _toggle(this);
}
