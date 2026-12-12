using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>The calm morning review of yesterday and the last week (issue #49).</summary>
public partial class MorningRoutinePage : ContentPage
{
    private readonly MorningRoutineViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MorningRoutinePage"/> class.
    /// </summary>
    public MorningRoutinePage(MorningRoutineViewModel viewModel)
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
}
