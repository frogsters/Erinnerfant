using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page listing upcoming appointments.
/// </summary>
public partial class AppointmentPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppointmentPage"/> class.
    /// </summary>
    public AppointmentPage(AppointmentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AppointmentViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
