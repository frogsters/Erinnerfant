using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// "Finde Hugo". Leaving the page pauses the clock and keeps the game.
/// </summary>
public partial class FindHugoPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FindHugoPage"/> class.
    /// </summary>
    public FindHugoPage(FindHugoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        GameHeader.BindingContext = viewModel.PlayerBar;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is FindHugoViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is FindHugoViewModel vm)
        {
            await vm.PauseAsync();
        }
    }
}
