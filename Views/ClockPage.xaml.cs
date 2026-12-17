using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The own clock with the alarms (issue #106).
/// </summary>
public partial class ClockPage : ContentPage
{
    private readonly ClockViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClockPage"/> class.
    /// </summary>
    public ClockPage(ClockViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.ActivateAsync();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        base.OnDisappearing();
    }
}
