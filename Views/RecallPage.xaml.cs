using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

public partial class RecallPage : ContentPage
{
    public RecallPage(RecallViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is RecallViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
