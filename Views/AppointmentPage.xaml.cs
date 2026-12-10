using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

public partial class AppointmentPage : ContentPage
{
    public AppointmentPage(AppointmentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AppointmentViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
