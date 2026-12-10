using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Start page with greeting, date, upcoming appointments and main actions.
/// </summary>
public partial class MainPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is MainViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
