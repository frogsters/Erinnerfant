using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page for PINs, biometric unlock and the people of the household.
/// </summary>
public partial class SecuritySettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SecuritySettingsPage"/> class.
    /// </summary>
    public SecuritySettingsPage(SecuritySettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is SecuritySettingsViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
