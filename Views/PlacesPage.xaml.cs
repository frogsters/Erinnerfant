using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page for the location tracking, suggested and stored places and the vehicle.
/// </summary>
public partial class PlacesPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlacesPage"/> class.
    /// </summary>
    public PlacesPage(PlacesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PlacesViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
