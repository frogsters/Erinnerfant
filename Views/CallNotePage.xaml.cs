using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Captures what a phone call was about, by voice or text.
/// </summary>
public partial class CallNotePage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CallNotePage"/> class.
    /// </summary>
    public CallNotePage(CallNoteViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is CallNoteViewModel vm)
        {
            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is CallNoteViewModel vm)
        {
            vm.Voice.Stop();
        }
    }
}
