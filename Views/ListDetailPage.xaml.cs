using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page showing one list: add entries by text or voice and check them off.
/// </summary>
public partial class ListDetailPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListDetailPage"/> class.
    /// </summary>
    public ListDetailPage(ListDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ListDetailViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
