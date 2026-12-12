using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry of a list opened in the overlay of the start page (issue #11); toggling it checks it off directly.
/// </summary>
public sealed partial class DashboardListItemViewModel : ObservableObject
{
    private readonly Func<DashboardListItemViewModel, bool, Task> _toggled;
    private bool _reverting;

    [ObservableProperty]
    private bool isChecked;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardListItemViewModel"/> class.
    /// </summary>
    /// <param name="id">Id of the entry.</param>
    /// <param name="text">Text of the entry.</param>
    /// <param name="isChecked">Whether the entry is checked off.</param>
    /// <param name="toggled">Persists a new state; called with the entry and its new state.</param>
    public DashboardListItemViewModel(Guid id, string text, bool isChecked, Func<DashboardListItemViewModel, bool, Task> toggled)
    {
        Id = id;
        Text = text;
        this.isChecked = isChecked;
        _toggled = toggled;
    }

    /// <summary>Gets the id of the entry.</summary>
    public Guid Id { get; }

    /// <summary>Gets the text of the entry.</summary>
    public string Text { get; }

    /// <summary>Sets the state back without persisting it, e.g. after saving failed.</summary>
    public void Revert(bool value)
    {
        _reverting = true;
        IsChecked = value;
        _reverting = false;
    }

    /// <summary>Checks the entry off or unchecks it, e.g. on a tap on its text.</summary>
    [RelayCommand]
    private void Toggle() => IsChecked = !IsChecked;

    partial void OnIsCheckedChanged(bool value)
    {
        if (!_reverting)
        {
            _ = _toggled(this, value);
        }
    }
}
