using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One weekday button of the alarm editor (issue #106); a tap selects or deselects it.
/// </summary>
public sealed partial class WeekdayToggleViewModel : ObservableObject
{
    private readonly Action _changed;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeekdayToggleViewModel"/> class.
    /// </summary>
    /// <param name="day">The weekday.</param>
    /// <param name="isSelected">Whether it is selected at first.</param>
    /// <param name="changed">Called after the user toggled it.</param>
    public WeekdayToggleViewModel(DayOfWeek day, bool isSelected, Action changed)
    {
        Day = day;
        Name = ClockPresentation.GetShortName(day);
        this.isSelected = isSelected;
        _changed = changed;
    }

    /// <summary>Gets the weekday.</summary>
    public DayOfWeek Day { get; }

    /// <summary>Gets the short name, e.g. "Mo".</summary>
    public string Name { get; }

    [RelayCommand]
    private void Toggle()
    {
        IsSelected = !IsSelected;
        _changed();
    }
}
