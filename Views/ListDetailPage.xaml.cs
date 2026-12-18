using System.ComponentModel;
using Erinnerfant.Controls;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page showing one list: add entries by text or voice, check them off, and edit or delete them.
/// </summary>
public partial class ListDetailPage : ContentPage
{
    private readonly ListDetailViewModel _viewModel;
    private readonly DashboardAppearanceViewModel _appearance;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListDetailPage"/> class.
    /// </summary>
    /// <param name="viewModel">The page view model.</param>
    /// <param name="appearance">The appearance settings; its interaction mode decides between long press and three-dot button.</param>
    public ListDetailPage(ListDetailViewModel viewModel, DashboardAppearanceViewModel appearance)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _appearance = appearance;
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _appearance.PropertyChanged += OnAppearanceChanged;
        _appearance.Activate();
        ApplyInteractionMode();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Menus.CloseAll();
        _viewModel.DismissUndo();
        _appearance.PropertyChanged -= OnAppearanceChanged;
        _appearance.Deactivate();
        base.OnDisappearing();
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.Menus.IsOpen)
        {
            _viewModel.Menus.CloseAll();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DashboardAppearanceViewModel.Appearance) or nameof(DashboardAppearanceViewModel.InteractionMode))
        {
            ApplyInteractionMode();
        }
    }

    // PressBehavior and MoreActionsButton read the mode as a dynamic resource, as on the start page.
    private void ApplyInteractionMode() => Resources[DashboardResourceKeys.InteractionMode] = _appearance.InteractionMode;
}
