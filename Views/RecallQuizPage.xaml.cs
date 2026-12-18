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
        // The system back button opens the pause overlay of the shared game frame while a round runs (issue #136).
        _ = _viewModel.Scaffold.HandleBackAsync();
        return true;
    }
}
