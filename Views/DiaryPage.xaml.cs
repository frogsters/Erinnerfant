using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Standalone diary of the bottom navigation: the proactive card feed (issue #24) above the flat timeline of one day
/// at a time.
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
        _viewModel.Activate();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        base.OnDisappearing();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The back button first closes the fullscreen photo view.
        if (_viewModel.Timeline.Viewer.IsOpen)
        {
            _viewModel.Timeline.Viewer.CloseCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void OnScrolled(object? sender, ScrolledEventArgs e) => _viewModel.Cards.NotifyScrolled();
}
