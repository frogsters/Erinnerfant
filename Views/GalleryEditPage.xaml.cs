using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin page editing one curated gallery, its sharing options and its photos with descriptions (issue #128).
/// </summary>
public partial class GalleryEditPage : ContentPage
{
    private readonly GalleryEditViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryEditPage"/> class.
    /// </summary>
    public GalleryEditPage(GalleryEditViewModel viewModel)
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
