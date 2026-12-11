using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page for creating a new list.
/// </summary>
public partial class CreateListPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateListPage"/> class.
    /// </summary>
    public CreateListPage(CreateListViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
