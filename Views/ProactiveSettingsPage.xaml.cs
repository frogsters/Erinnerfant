using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for the minimum call duration and the trip thresholds of the proactive hints.
/// </summary>
public partial class ProactiveSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveSettingsPage"/> class.
    /// </summary>
    public ProactiveSettingsPage(ProactiveSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ProactiveSettingsViewModel viewModel)
        {
            viewModel.RefreshBatteryStatusCommand.Execute(null);
        }
    }
}
