using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Initial setup page for the primary user.
/// </summary>
public partial class SetupPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SetupPage"/> class.
    /// </summary>
    public SetupPage(SetupViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is SetupViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
