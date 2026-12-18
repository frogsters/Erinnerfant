using System.ComponentModel;
using Erinnerfant.ViewModels;
using Erinnerfant.ViewModels.HomeWidgets;

namespace Erinnerfant.Views;

/// <summary>
/// Caregiver page for configuring start-page widgets, kiosk icon shortcuts, contact sorting (#96),
/// section order (#72), bottom navigation (#98) and favorite contacts/places (#149).
/// </summary>
public partial class DashboardWidgetSettingsPage : ContentPage
{
    private readonly DashboardWidgetSettingsViewModel _viewModel;
    private readonly DashboardSectionOrderEditorViewModel _sectionOrder;
    private readonly BottomNavigationEditorViewModel _bottomNavigation;
    private readonly HomeWidgetEditorViewModel _homeWidgets;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSettingsPage"/> class.
    /// </summary>
    public DashboardWidgetSettingsPage(
        DashboardWidgetSettingsViewModel viewModel,
        DashboardSectionOrderEditorViewModel sectionOrder,
        BottomNavigationEditorViewModel bottomNavigation,
        HomeWidgetEditorViewModel homeWidgets)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _sectionOrder = sectionOrder;
        _bottomNavigation = bottomNavigation;
        _homeWidgets = homeWidgets;
        BindingContext = viewModel;
        HomeWidgetPreviewPanel.BindingContext = homeWidgets;
        HomeWidgetEditorPanel.BindingContext = homeWidgets;
        WidgetCatalogHost.BindingContext = homeWidgets;
        WidgetConfigHost.BindingContext = homeWidgets;
        SectionOrderPanel.BindingContext = sectionOrder;
        BottomNavigationPanel.BindingContext = bottomNavigation;
        viewModel.ContactPicker.PropertyChanged += OnContactPickerChanged;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _sectionOrder.Load();
        _bottomNavigation.Load();
        _viewModel.LoadCommand.Execute(null);
        _homeWidgets.LoadCommand.Execute(null);
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        if (_homeWidgets.IsConfigOpen)
        {
            _homeWidgets.CloseConfigCommand.Execute(null);
            return true;
        }

        if (_homeWidgets.IsCatalogOpen)
        {
            _homeWidgets.CloseCatalogCommand.Execute(null);
            return true;
        }

        if (_viewModel.ContactPicker.IsOpen)
        {
            _viewModel.ContactPicker.CloseCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void OnContactPickerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DashboardContactPickerViewModel.IsOpen))
        {
            return;
        }

        if (_viewModel.ContactPicker.IsOpen)
        {
            Dispatcher.Dispatch(() => SearchEntry.Focus());
        }
        else
        {
            SearchEntry.Unfocus();
        }
    }
}
