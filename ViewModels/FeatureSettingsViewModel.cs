using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier feature management: switches feature packages and single features per installation.
/// </summary>
public partial class FeatureSettingsViewModel : AdminViewModelBase
{
    private readonly IFeatureFlagService _features;

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureSettingsViewModel"/> class.
    /// </summary>
    public FeatureSettingsViewModel(
        IFeatureFlagService features,
        IAdminSessionService adminSession,
        ILogger<FeatureSettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _features = features;
    }

    /// <summary>Gets the packages in catalog order.</summary>
    public ObservableCollection<FeaturePackageViewModel> Packages { get; } = new();

    /// <summary>Shows the current state of all packages and features.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(() =>
    {
        Refresh();
        return Task.CompletedTask;
    });

    private Task SetPackageEnabledAsync(string packageName, bool isEnabled) => RunAdminAsync(async () =>
    {
        try
        {
            await _features.SetPackageEnabledAsync(packageName, isEnabled);
        }
        finally
        {
            Refresh();
        }
    });

    private Task SetFeatureEnabledAsync(string featureName, bool isEnabled) => RunAdminAsync(async () =>
    {
        try
        {
            await _features.SetFeatureEnabledAsync(featureName, isEnabled);
        }
        finally
        {
            Refresh();
        }
    });

    private void Refresh()
    {
        var states = _features.GetPackages();
        if (Packages.Count != states.Count)
        {
            Packages.Clear();
            foreach (var state in states)
            {
                Packages.Add(new FeaturePackageViewModel(state, SetPackageEnabledAsync, SetFeatureEnabledAsync));
            }

            return;
        }

        foreach (var (package, state) in Packages.Zip(states))
        {
            package.Update(state);
        }
    }
}
