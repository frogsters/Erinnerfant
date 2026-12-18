using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Senior photo viewer for one curated gallery with large navigation buttons and manual read-aloud (issue #128).
/// </summary>
public partial class GalleryViewerPage : ContentPage
{
    private readonly GalleryViewerViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryViewerPage"/> class.
    /// </summary>
    public GalleryViewerPage(GalleryViewerViewModel viewModel)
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
    protected override void OnDisappearing()
    {
        _viewModel.StopReading();
        _viewModel.StopViewTracking();
        base.OnDisappearing();
    }
}
