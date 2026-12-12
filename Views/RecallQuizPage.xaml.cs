using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>The "Erinnerungs-Quiz" with a question source chosen at launch (issue #49).</summary>
public partial class RecallQuizPage : ContentPage
{
    private readonly RecallQuizViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecallQuizPage"/> class.
    /// </summary>
    public RecallQuizPage(RecallQuizViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        GameHeader.BindingContext = viewModel.PlayerBar;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.StopReading();
        base.OnDisappearing();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The system back button asks like the back arrow of the title bar before a running round is left.
        _viewModel.LeaveCommand.Execute(null);
        return true;
    }
}
