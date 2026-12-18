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

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button opens the pause overlay of the shared game frame while a round runs (issue #136).
        if (BindingContext is FindHugoViewModel vm)
        {
            _ = vm.Scaffold.HandleBackAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
