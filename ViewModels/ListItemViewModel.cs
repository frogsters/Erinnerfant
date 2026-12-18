using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Navigation;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry on the list detail page. A tap checks it off with a large check mark; on an active list a long press or
/// the three-dot button opens "Bearbeiten" and "Löschen" (issue #107).
/// </summary>
public sealed partial class ListItemViewModel : ActionMenuItemViewModel
{
    private readonly Func<ListItemViewModel, Task> _toggle;
    private readonly Func<ListItemViewModel, Task>? _swipeDelete;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName), nameof(MoreActionsDescription), nameof(SwipeRightCue))]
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
    /// <param name="swipeDelete">Called by a swipe to the left, which deletes without asking and offers "Rückgängig" (issue #158).</param>
    public ListItemViewModel(
        ListItem item,
        WidgetActionMenuViewModel menus,
        Func<ListItemViewModel, Task> toggle,
        Func<ListItemViewModel, Task>? edit = null,
        Func<ListItemViewModel, Task>? delete = null,
        Func<ListItemViewModel, Task>? swipeDelete = null)
        : base(menus)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(toggle);
        Id = item.Id;
        text = item.Text;
        isChecked = item.IsChecked;
        _toggle = toggle;
        _swipeDelete = swipeDelete;

        if (edit is not null && delete is not null)
        {
            SetMenuActions(
            [
                (AppResources.ListItemMenuEdit, Icons.Edit, () => edit(this)),
                (AppResources.ListItemMenuDelete, Icons.Delete, () => delete(this))
            ]);
        }
    }

    /// <summary>Gets the swipe directions this entry offers: to the right to check it off or on, to the left to delete it on an active list.</summary>
    public HorizontalSwipeDirections SwipeDirections =>
        _swipeDelete is null ? HorizontalSwipeDirections.Right : HorizontalSwipeDirections.Left | HorizontalSwipeDirections.Right;

    /// <summary>Gets the cue shown behind the entry while it moves to the right.</summary>
    public string SwipeRightCue => IsChecked ? AppResources.ListItemSwipeUncheck : AppResources.ListItemSwipeCheck;

    /// <summary>Gets the entry id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the text announced by screen readers, including the state.</summary>
    public override string AccessibleName =>
        $"{Text}, {(IsChecked ? AppResources.ListItemStateDone : AppResources.ListItemStateOpen)}";

    /// <inheritdoc />
    public override string MenuTitle => Text;

    [RelayCommand]
    private Task ToggleAsync() => _toggle(this);

    /// <summary>A completed swipe to the right checks the entry off or on, like a tap.</summary>
    [RelayCommand]
    private Task SwipeRightAsync() => _toggle(this);

    /// <summary>A completed swipe to the left deletes the entry of an active list and offers "Rückgängig".</summary>
    [RelayCommand]
    private Task SwipeLeftAsync() => _swipeDelete?.Invoke(this) ?? Task.CompletedTask;
}
