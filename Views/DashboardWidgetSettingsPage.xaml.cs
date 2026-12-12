using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for the start page widgets: which contacts and places are shown and whether contacts, places and open lists
/// appear as a list or as a grid (issues #29, #11).
/// </summary>
public partial class DashboardWidgetSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSettingsPage"/> class.
    /// </summary>
    public DashboardWidgetSettingsPage(DashboardWidgetSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is DashboardWidgetSettingsViewModel vm)
        {
            vm.LoadCommand.Execute(null);
        }
    }
}
