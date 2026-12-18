using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Senior overview page showing calm tiles for each curated memory gallery (issue #128).
/// </summary>
public partial class GalleriesPage : ContentPage
{
    private readonly GalleriesViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleriesPage"/> class.
    /// </summary>
    public GalleriesPage(GalleriesViewModel viewModel)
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
}
