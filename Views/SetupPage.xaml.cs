using System.ComponentModel;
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
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed() => _viewModel.TryGoBack() || base.OnBackButtonPressed();

    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SetupViewModel.CurrentStep))
        {
            return;
        }

        try
        {
            await StepScroll.ScrollToAsync(0, 0, animated: false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
