using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Demo area of the admin settings (issue #73): demo notifications, the real sounds and a temporary elephant mood.
/// </summary>
public partial class DemoSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DemoSettingsPage"/> class.
    /// </summary>
    public DemoSettingsPage(DemoSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
