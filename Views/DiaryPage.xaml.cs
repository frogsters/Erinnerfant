using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Standalone diary of the bottom navigation: a gentle call reminder above the flat timeline of one day at a time.
/// </summary>
public partial class DiaryPage : ContentPage, IQueryAttributable
{
    private readonly DiaryViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryPage"/> class.
    /// </summary>
    public DiaryPage(DiaryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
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
