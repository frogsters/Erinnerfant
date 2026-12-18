using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin page listing curated memory galleries (issue #128).
/// </summary>
public partial class GalleryManagementPage : ContentPage
{
    private readonly GalleryManagementViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryManagementPage"/> class.
    /// </summary>
    public GalleryManagementPage(GalleryManagementViewModel viewModel)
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
