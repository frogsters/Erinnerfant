using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Tasks page of the bottom navigation (issue #71): the open hint cards with the progress of today.
/// </summary>
public partial class TasksPage : ContentPage
{
    private readonly TasksViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="TasksPage"/> class.
    /// </summary>
    public TasksPage(TasksViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Activate();
        await _viewModel.LoadAsync();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        _viewModel.Feed.DismissUndo();
        base.OnDisappearing();
    }

    private void OnScrolled(object? sender, ScrolledEventArgs e) => _viewModel.Feed.NotifyScrolled();
}
