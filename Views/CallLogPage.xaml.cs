using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Recent phone calls with their "Worum ging es?" button, and manual call entry.
/// </summary>
public partial class CallLogPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CallLogPage"/> class.
    /// </summary>
    public CallLogPage(CallLogViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is CallLogViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }
}
