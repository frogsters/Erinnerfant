using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The picture puzzle. Leaving the page pauses the clock and keeps the game.
/// </summary>
public partial class ImagePuzzlePage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ImagePuzzlePage"/> class.
    /// </summary>
    public ImagePuzzlePage(ImagePuzzleViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ImagePuzzleViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is ImagePuzzleViewModel vm)
        {
            await vm.PauseAsync();
        }
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button opens the pause overlay of the shared game frame while a round runs (issue #136).
        if (BindingContext is ImagePuzzleViewModel vm)
        {
            _ = vm.Scaffold.HandleBackAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
