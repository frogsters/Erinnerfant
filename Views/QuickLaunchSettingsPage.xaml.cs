using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page choosing and ordering the quick-launch apps of the start page and the app drawer (issue #38, admin tier).
/// </summary>
public partial class QuickLaunchSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="QuickLaunchSettingsPage"/> class.
    /// </summary>
    public QuickLaunchSettingsPage(QuickLaunchSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is QuickLaunchSettingsViewModel vm)
        {
            vm.LoadCommand.Execute(null);
        }
    }
}
