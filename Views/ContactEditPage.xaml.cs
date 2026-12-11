using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page assigning one contact to a group and rating its importance.
/// </summary>
public partial class ContactEditPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContactEditPage"/> class.
    /// </summary>
    public ContactEditPage(ContactEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ContactEditViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
