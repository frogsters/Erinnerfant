using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Profile information page of the admin tier (issue #83): the collected profile answers of the "Durchgerüttelt".
/// </summary>
public partial class AdminProfilePage : ContentPage
{
    private readonly AdminProfileViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminProfilePage"/> class.
    /// </summary>
    public AdminProfilePage(AdminProfileViewModel viewModel)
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
