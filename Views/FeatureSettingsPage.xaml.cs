using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page for switching feature packages and single features per installation.
/// </summary>
public partial class FeatureSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureSettingsPage"/> class.
    /// </summary>
    public FeatureSettingsPage(FeatureSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is FeatureSettingsViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
