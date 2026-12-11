using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page adding or editing one vehicle of the household.
/// </summary>
public partial class VehicleEditPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VehicleEditPage"/> class.
    /// </summary>
    public VehicleEditPage(VehicleEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is VehicleEditViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
