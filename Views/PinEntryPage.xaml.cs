using System.ComponentModel;
using Erinnerfant.Controls;
using Erinnerfant.Resources.Themes;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Large four-digit PIN keypad for unlocking a tier or setting up a PIN.
/// </summary>
/// <remarks>
/// The page also serves as the senior's lock screen. Only for the caregiver's entries it switches to the fixed
/// settings text size without the device font scale, like the settings pages (issue #109); the lock screen keeps
/// the senior's text size.
/// </remarks>
public partial class PinEntryPage : ContentPage, IQueryAttributable
{
    private readonly SettingsSizes _caregiverSizes = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PinEntryPage"/> class.
    /// </summary>
    public PinEntryPage(PinEntryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ApplyTextSize();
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

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PinEntryViewModel.IsCaregiverEntry))
        {
            ApplyTextSize();
        }
    }

    private void ApplyTextSize()
    {
        var caregiver = ViewModel.IsCaregiverEntry;
        var merged = Resources.MergedDictionaries;
        if (caregiver && !merged.Contains(_caregiverSizes))
        {
            merged.Add(_caregiverSizes);
        }
        else if (!caregiver)
        {
            merged.Remove(_caregiverSizes);
        }

        SystemFontScaling.SetIsEnabled(this, !caregiver);
    }
}
