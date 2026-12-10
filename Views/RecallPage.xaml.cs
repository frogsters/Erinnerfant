using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Page asking what happened yesterday.
/// </summary>
public partial class RecallPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RecallPage"/> class.
    /// </summary>
    public RecallPage(RecallViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is RecallViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
