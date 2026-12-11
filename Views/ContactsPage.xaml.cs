using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page for the contact groups and the address book sync.
/// </summary>
public partial class ContactsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContactsPage"/> class.
    /// </summary>
    public ContactsPage(ContactsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ContactsViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
