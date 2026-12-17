using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Creates, edits and deletes a contact of the address book from the phone page (issue #97).
/// </summary>
public partial class PhoneContactEditPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneContactEditPage"/> class.
    /// </summary>
    public PhoneContactEditPage(PhoneContactEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PhoneContactEditViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
