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
        GameHeader.BindingContext = viewModel.PlayerBar;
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
        // The system back button asks like the back arrow of the title bar before a running round is left.
        if (BindingContext is ReactionTestViewModel vm)
        {
            vm.LeaveCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
