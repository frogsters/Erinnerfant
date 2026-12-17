using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Large four-digit PIN keypad for unlocking a tier or setting up a PIN.
/// </summary>
public partial class PinEntryPage : ContentPage, IQueryAttributable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PinEntryPage"/> class.
    /// </summary>
    public PinEntryPage(PinEntryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    /// <summary>Gets the view model, e.g. to configure the page when it is shown without Shell navigation.</summary>
    public PinEntryViewModel ViewModel => (PinEntryViewModel)BindingContext;

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query) => ViewModel.ApplyQuery(query);

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        ViewModel.Deactivate();
        base.OnDisappearing();
    }

    /// <inheritdoc />
    /// <remarks>The lock screen of the user tier cannot be dismissed with the back button.</remarks>
    protected override bool OnBackButtonPressed() => !ViewModel.CanCancel || base.OnBackButtonPressed();
}
