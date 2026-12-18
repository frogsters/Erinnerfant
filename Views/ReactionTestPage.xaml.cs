using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The reaction test "Blitzschnell". Leaving the page pauses the round.
/// </summary>
public partial class ReactionTestPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReactionTestPage"/> class.
    /// </summary>
    public ReactionTestPage(ReactionTestViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ReactionTestViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is ReactionTestViewModel vm)
        {
            vm.Pause();
        }
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button opens the pause overlay of the shared game frame while a round runs (issue #136).
        if (BindingContext is ReactionTestViewModel vm)
        {
            _ = vm.Scaffold.HandleBackAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
