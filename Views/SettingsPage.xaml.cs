using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Settings start page with a compact tile per settings area (admin tier).
/// </summary>
public partial class SettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPage"/> class.
    /// </summary>
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is SettingsViewModel vm)
        {
            vm.LoadCommand.Execute(null);
        }
    }
}
