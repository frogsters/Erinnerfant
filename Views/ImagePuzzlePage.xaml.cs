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
        GameHeader.BindingContext = viewModel.PlayerBar;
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
        // The system back button asks like the back arrow of the title bar before a running round is left.
        if (BindingContext is ImagePuzzleViewModel vm)
        {
            vm.LeaveCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
