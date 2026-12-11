using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Overview of all active lists.
/// </summary>
public partial class ListsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListsPage"/> class.
    /// </summary>
    public ListsPage(ListsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ListsViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
