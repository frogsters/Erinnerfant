using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Admin-tier page adding or editing one person and the person's role.
/// </summary>
public partial class PersonEditPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PersonEditPage"/> class.
    /// </summary>
    public PersonEditPage(PersonEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is PersonEditViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
