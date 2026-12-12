using CommunityToolkit.Mvvm.ComponentModel;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One contact or place that can be chosen for the start page in the start page settings.
/// </summary>
public sealed partial class DashboardWidgetOptionViewModel : ObservableObject
{
    private readonly Action _changed;
    private bool _silent;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetOptionViewModel"/> class.
    /// </summary>
    /// <param name="id">Id of the contact or place.</param>
    /// <param name="title">Name shown.</param>
    /// <param name="detail">Optional second line, e.g. the group or the address.</param>
    /// <param name="isSelected">Whether it is chosen.</param>
    /// <param name="changed">Called whenever the user changes the choice.</param>
    public DashboardWidgetOptionViewModel(Guid id, string title, string detail, bool isSelected, Action changed)
    {
        Id = id;
        Title = title;
        Detail = detail;
        this.isSelected = isSelected;
        _changed = changed;
    }

    /// <summary>Gets the id of the contact or place.</summary>
    public Guid Id { get; }

    /// <summary>Gets the name shown.</summary>
    public string Title { get; }

    /// <summary>Gets the second line; empty if none.</summary>
    public string Detail { get; }

    /// <summary>Gets a value indicating whether <see cref="Detail"/> is shown.</summary>
    public bool HasDetail => Detail.Length > 0;

    /// <summary>Sets the choice without reporting it as a change of the user.</summary>
    public void SetSilently(bool value)
    {
        _silent = true;
        IsSelected = value;
        _silent = false;
    }

    partial void OnIsSelectedChanged(bool value)
    {
        if (!_silent)
        {
            _changed();
        }
    }
}
