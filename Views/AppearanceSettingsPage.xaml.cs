using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for choosing theme, contrast, colors and text size.
/// </summary>
public partial class AppearanceSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppearanceSettingsPage"/> class.
    /// </summary>
    public AppearanceSettingsPage(AppearanceSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
