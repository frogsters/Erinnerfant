using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One selectable choice inside a <see cref="SettingGroupViewModel"/>.
/// </summary>
public partial class SettingOptionViewModel : ObservableObject
{
    private readonly Action<SettingOptionViewModel> _select;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingOptionViewModel"/> class.
    /// </summary>
    public SettingOptionViewModel(string title, object value, Action<SettingOptionViewModel> select)
    {
        Title = title;
        Value = value;
        _select = select;
    }

    /// <summary>Gets the localized caption.</summary>
    public string Title { get; }

    /// <summary>Gets the value stored when this option is chosen.</summary>
    public object Value { get; }

    /// <summary>Gets the caption announced by screen readers, including the selection state.</summary>
    public string AccessibleName => IsSelected ? $"{Title}, {AppResources.SettingsSelectedHint}" : Title;

    [RelayCommand]
    private void Select() => _select(this);
}
