using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Key figure dashboard of the admin tier: curves of calls, places, diary entries, play time and overall activity
/// (issue #32), shown as the games section or the training section (issue #83).
/// </summary>
public partial class AdminDashboardPage : ContentPage, IQueryAttributable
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
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _viewModel.ApplyQuery(query);

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }
}
