using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Contacts page of the user (issue #119): the Erinnerfant contacts by group and, if the admin allows it, the other contacts of the
/// address book; reachable from the flyout menu, the phone page and optionally the bottom navigation, in the kiosk mode too.
/// </summary>
public partial class ContactBookPage : ContentPage
{
    private readonly ContactBookViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactBookPage"/> class.
    /// </summary>
    public ContactBookPage(ContactBookViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Activate();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Deactivate();
        base.OnDisappearing();
    }
}
