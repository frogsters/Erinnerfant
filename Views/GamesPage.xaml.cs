using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The games menu with an illustrated tile per game.
/// </summary>
public partial class GamesPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GamesPage"/> class.
    /// </summary>
    public GamesPage(GamesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is GamesViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
