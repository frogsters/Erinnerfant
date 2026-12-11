using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page setting up the help button and the first emergency contact.
/// </summary>
public partial class EmergencySettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencySettingsPage"/> class.
    /// </summary>
    public EmergencySettingsPage(EmergencySettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is EmergencySettingsViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
