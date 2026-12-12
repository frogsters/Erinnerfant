using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// "Klangfolge" (Simon-Says). Leaving the page pauses the round and stops its tones.
/// </summary>
public partial class SimonSaysPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SimonSaysPage"/> class.
    /// </summary>
    public SimonSaysPage(SimonSaysViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        GameHeader.BindingContext = viewModel.PlayerBar;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is SimonSaysViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is SimonSaysViewModel vm)
        {
            vm.Pause();
        }
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button asks like the back arrow of the title bar before a running round is left.
        if (BindingContext is SimonSaysViewModel vm)
        {
            vm.LeaveCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
