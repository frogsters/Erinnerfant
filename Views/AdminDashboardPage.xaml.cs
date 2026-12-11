using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Key figure dashboard of the admin tier: curves of calls, places, diary entries, play time and overall activity
/// (issue #32).
/// </summary>
public partial class AdminDashboardPage : ContentPage
{
    private readonly AdminDashboardViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminDashboardPage"/> class.
    /// </summary>
    public AdminDashboardPage(AdminDashboardViewModel viewModel)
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
