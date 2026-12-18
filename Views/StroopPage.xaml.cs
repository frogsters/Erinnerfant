using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The Stroop test "Startampel". Leaving the page pauses the round.
/// </summary>
public partial class StroopPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StroopPage"/> class.
    /// </summary>
    public StroopPage(StroopViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is StroopViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is StroopViewModel vm)
        {
            vm.Pause();
        }
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button opens the pause overlay of the shared game frame while a round runs (issue #136).
        if (BindingContext is StroopViewModel vm)
        {
            _ = vm.Scaffold.HandleBackAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
