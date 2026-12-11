using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for the optional kiosk mode: screen pinning on start and Erinnerfant as home app (issue #30).
/// </summary>
public partial class KioskSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="KioskSettingsPage"/> class.
    /// </summary>
    public KioskSettingsPage(KioskSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is KioskSettingsViewModel vm)
        {
            vm.RefreshCommand.Execute(null);
        }
    }
}
