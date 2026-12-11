using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page listing the recorded entries of the last days, where single entries can be excluded from evaluation.
/// </summary>
public partial class ScoringRecordsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringRecordsPage"/> class.
    /// </summary>
    public ScoringRecordsPage(ScoringRecordsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ScoringRecordsViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
