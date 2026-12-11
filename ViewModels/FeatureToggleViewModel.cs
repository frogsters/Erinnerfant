using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// A large on/off row for a feature package or a single feature in the feature settings.
/// </summary>
public partial class FeatureToggleViewModel : ObservableObject
{
    private readonly Func<bool, Task> _setEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(AccessibleName))]
    private bool isSwitchedOn;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleCommand))]
    private bool isEditable = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureToggleViewModel"/> class.
    /// </summary>
    /// <param name="title">Localized caption.</param>
    /// <param name="setEnabled">Stores the new state; receives the requested value.</param>
    public FeatureToggleViewModel(string title, Func<bool, Task> setEnabled)
    {
        Title = title;
        _setEnabled = setEnabled;
    }

    /// <summary>Gets the localized caption.</summary>
    public string Title { get; }

    /// <summary>Gets the localized on/off state.</summary>
    public string StateText => IsSwitchedOn ? AppResources.FeaturesStateOn : AppResources.FeaturesStateOff;

    /// <summary>Gets the caption announced by screen readers, including the state.</summary>
    public string AccessibleName => $"{Title}, {StateText}";

    [RelayCommand(CanExecute = nameof(IsEditable))]
    private Task ToggleAsync() => _setEnabled(!IsSwitchedOn);
}
