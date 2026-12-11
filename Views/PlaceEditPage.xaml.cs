using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page adding or editing one place or the vehicle.
/// </summary>
public partial class PlaceEditPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceEditPage"/> class.
    /// </summary>
    public PlaceEditPage(PlaceEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PlaceEditViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
