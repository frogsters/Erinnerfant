using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// The setup assistant for the primary user (issue #117).
/// </summary>
public partial class SetupPage : ContentPage
{
    private readonly SetupViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="SetupPage"/> class.
    /// </summary>
    public SetupPage(SetupViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed() => _viewModel.TryGoBack() || base.OnBackButtonPressed();
}
