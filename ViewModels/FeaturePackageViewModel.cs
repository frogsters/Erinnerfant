using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One feature package card in the feature settings: the package switch and its features.
/// </summary>
public partial class FeaturePackageViewModel : ObservableObject
{
    private readonly IReadOnlyDictionary<string, FeatureToggleViewModel> _featureToggles;

    [ObservableProperty]
    private bool showNotEntitledHint;

    [ObservableProperty]
    private bool showPackageOffHint;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeaturePackageViewModel"/> class.
    /// </summary>
    /// <param name="state">Current state of the package.</param>
    /// <param name="setPackageEnabled">Switches the package; receives the package key and the requested value.</param>
    /// <param name="setFeatureEnabled">Switches a feature; receives the feature key and the requested value.</param>
    public FeaturePackageViewModel(
        FeaturePackageState state,
        Func<string, bool, Task> setPackageEnabled,
        Func<string, bool, Task> setFeatureEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);
        Name = state.Name;
        Title = FeaturePresentation.GetPackageTitle(state.Name);
        Description = FeaturePresentation.GetPackageDescription(state.Name);
        Note = FeaturePresentation.GetPackageNote(state.Name);
        PackageToggle = new FeatureToggleViewModel(
            AppResources.FeaturesPackageToggle,
            isEnabled => setPackageEnabled(state.Name, isEnabled));
        _featureToggles = state.Features
            .Select(f => (f.Name, Toggle: new FeatureToggleViewModel(
                FeaturePresentation.GetFeatureTitle(f.Name),
                isEnabled => setFeatureEnabled(f.Name, isEnabled))))
            .ToDictionary(x => x.Name, x => x.Toggle);
        FeatureToggles = state.Features.Select(f => _featureToggles[f.Name]).ToArray();
        Update(state);
    }

    /// <summary>Gets the package key.</summary>
    public string Name { get; }

    /// <summary>Gets the localized package name.</summary>
    public string Title { get; }

    /// <summary>Gets the localized description of what the package contains.</summary>
    public string Description { get; }

    /// <summary>Gets an additional note, e.g. the planned billing of the AI package, or <c>null</c>.</summary>
    public string? Note { get; }

    /// <summary>Gets a value indicating whether <see cref="Note"/> is shown.</summary>
    public bool HasNote => Note is not null;

    /// <summary>Gets the detailed explanation shown on demand behind the "?" button: the description and, if present, the note.</summary>
    public string Explanation => string.IsNullOrEmpty(Note) ? Description : $"{Description}\n\n{Note}";

    /// <summary>Gets the switch of the whole package.</summary>
    public FeatureToggleViewModel PackageToggle { get; }

    /// <summary>Gets <see cref="PackageToggle"/> as a collection, so it shares the item template of the features.</summary>
    public IReadOnlyList<FeatureToggleViewModel> PackageToggles => new[] { PackageToggle };

    /// <summary>Gets the switches of the single features in catalog order.</summary>
    public IReadOnlyList<FeatureToggleViewModel> FeatureToggles { get; }

    /// <summary>Applies the current state from <see cref="IFeatureFlagService.GetPackages"/>.</summary>
    public void Update(FeaturePackageState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        ShowNotEntitledHint = !state.IsEntitled;
        ShowPackageOffHint = state.IsEntitled && !state.IsSwitchedOn;
        PackageToggle.IsSwitchedOn = state.IsSwitchedOn;
        PackageToggle.IsEditable = state.IsEntitled;
        foreach (var feature in state.Features)
        {
            var toggle = _featureToggles[feature.Name];
            toggle.IsSwitchedOn = feature.IsSwitchedOn;
            toggle.IsEditable = state.IsEnabled;
        }
    }
}
