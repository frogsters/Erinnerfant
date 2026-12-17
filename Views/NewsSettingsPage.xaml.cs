using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin settings page for enabling DACH news sources and managing custom RSS/Atom feeds (issue #120).
/// </summary>
public partial class NewsSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NewsSettingsPage"/> class.
    /// </summary>
    public NewsSettingsPage(NewsSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is NewsSettingsViewModel vm)
        {
            vm.LoadCommand.Execute(null);
        }
    }
}
