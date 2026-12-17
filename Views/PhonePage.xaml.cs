using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Phone page of the bottom navigation with the dialpad and the phonebook (issue #97); it works in the kiosk mode too.
/// </summary>
public partial class PhonePage : ContentPage
{
    private readonly PhoneViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonePage"/> class.
    /// </summary>
    public PhonePage(PhoneViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Activate();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        base.OnDisappearing();
    }
}
