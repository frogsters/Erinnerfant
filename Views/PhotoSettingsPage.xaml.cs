using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for the central photo pool: pool size, device gallery and own photos picked into the app (issue #34).
/// </summary>
public partial class PhotoSettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoSettingsPage"/> class.
    /// </summary>
    public PhotoSettingsPage(PhotoSettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PhotoSettingsViewModel vm)
        {
            vm.RefreshCommand.Execute(null);
        }
    }
}
