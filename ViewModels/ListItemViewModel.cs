using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry on the list detail page, checked off with a large check mark.
/// </summary>
public sealed partial class ListItemViewModel : ObservableObject
{
    private readonly Func<ListItemViewModel, Task> _toggle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isChecked;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListItemViewModel"/> class.
    /// </summary>
    /// <param name="item">The entry.</param>
    /// <param name="toggle">Called when the user taps the entry to check or uncheck it.</param>
    public ListItemViewModel(ListItem item, Func<ListItemViewModel, Task> toggle)
    {
        ArgumentNullException.ThrowIfNull(item);
        Id = item.Id;
        Text = item.Text;
        isChecked = item.IsChecked;
        _toggle = toggle;
    }

    /// <summary>Gets the entry id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the entry text.</summary>
    public string Text { get; }

    /// <summary>Gets the text announced by screen readers, including the state.</summary>
    public string AccessibleName =>
        $"{Text}, {(IsChecked ? AppResources.ListItemStateDone : AppResources.ListItemStateOpen)}";

    [RelayCommand]
    private Task ToggleAsync() => _toggle(this);
}
