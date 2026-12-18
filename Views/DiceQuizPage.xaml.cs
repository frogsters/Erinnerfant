using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The "Durchgerüttelt". Leaving the page pauses the clock and keeps the game.
/// </summary>
public partial class DiceQuizPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizPage"/> class.
    /// </summary>
    public DiceQuizPage(DiceQuizViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is DiceQuizViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is DiceQuizViewModel vm)
        {
            await vm.PauseAsync();
        }
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button opens the pause overlay of the shared game frame while a round runs (issue #136).
        if (BindingContext is DiceQuizViewModel vm)
        {
            _ = vm.Scaffold.HandleBackAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
