using System.ComponentModel;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for the start page widgets: the order of the sections (issue #72), the bottom navigation (issue #98) and which contacts and places are shown (issues #29, #11, #42). Contacts are chosen in
/// a search overlay; the arrangement of the widgets follows the text size and is not set here.
/// </summary>
public partial class DashboardWidgetSettingsPage : ContentPage
{
    private readonly DashboardWidgetSettingsViewModel _viewModel;
    private readonly DashboardSectionOrderEditorViewModel _sectionOrder;
    private readonly BottomNavigationEditorViewModel _bottomNavigation;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSettingsPage"/> class.
    /// </summary>
    public DashboardWidgetSettingsPage(
        DashboardWidgetSettingsViewModel viewModel,
        DashboardSectionOrderEditorViewModel sectionOrder,
        BottomNavigationEditorViewModel bottomNavigation)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _sectionOrder = sectionOrder;
        _bottomNavigation = bottomNavigation;
        BindingContext = viewModel;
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
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The back button first closes the contact search, as users expect from a pop-up.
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

        // The keyboard opens with the search and goes away with it.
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
