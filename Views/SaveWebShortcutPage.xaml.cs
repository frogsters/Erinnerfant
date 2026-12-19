using Erinnerfant.ViewModels.HomeWidgets;

namespace Erinnerfant.Views;

/// <summary>
/// Caregiver page confirming and saving a shared browser or in-app web link onto the start page (issue #161).
/// </summary>
public partial class SaveWebShortcutPage : ContentPage
{
    private readonly SaveWebShortcutViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveWebShortcutPage"/> class.
    /// </summary>
    public SaveWebShortcutPage(SaveWebShortcutViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
