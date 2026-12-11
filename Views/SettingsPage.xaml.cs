using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for choosing theme, contrast, colors and text size.
/// </summary>
public partial class SettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPage"/> class.
    /// </summary>
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
