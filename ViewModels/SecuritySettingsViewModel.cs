using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Admin-tier settings: admin PIN, optional user PIN, biometric unlock of the user tier, the entry to the
/// help button settings and the people of the household with their roles.
/// </summary>
public partial class SecuritySettingsViewModel : AdminViewModelBase
{
    private readonly ISecurityService _security;
    private readonly IBiometricAuthService _biometrics;
    private readonly IPersonRepository _people;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IFeatureFlagService _features;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UserPinStatus), nameof(UserPinButtonText))]
    private bool hasUserPin;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BiometricButtonText))]
    private bool isBiometricUnlockEnabled;

    [ObservableProperty]
    private string biometricStatus = string.Empty;

    [ObservableProperty]
    private bool canChangeBiometrics;

    [ObservableProperty]
    private bool isEmergencyHelpAvailable;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecuritySettingsViewModel"/> class.
    /// </summary>
    public SecuritySettingsViewModel(
        ISecurityService security,
        IBiometricAuthService biometrics,
        IAdminSessionService adminSession,
        IPersonRepository people,
        INavigationService navigation,
        IDialogService dialogs,
        IFeatureFlagService features,
        ILogger<SecuritySettingsViewModel> logger)
        : base(adminSession, logger)
    {
        _features = features;
        _security = security;
        _biometrics = biometrics;
        _people = people;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    /// <summary>Gets the people of the household, primary user first.</summary>
    public ObservableCollection<PersonCardViewModel> People { get; } = new();

    /// <summary>Gets the description of the user lock state.</summary>
    public string UserPinStatus => HasUserPin ? AppResources.SecurityUserPinOn : AppResources.SecurityUserPinOff;

    /// <summary>Gets the caption of the button setting or changing the user PIN.</summary>
    public string UserPinButtonText => HasUserPin ? AppResources.SecurityChangeUserPinButton : AppResources.SecuritySetUserPinButton;

    /// <summary>Gets the caption of the button switching biometric unlock.</summary>
    public string BiometricButtonText => IsBiometricUnlockEnabled
        ? AppResources.SecurityBiometricDisableButton
        : AppResources.SecurityBiometricEnableButton;

    /// <summary>Loads the PIN and biometric state and the people.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        await RefreshSecurityStateAsync();
        IsEmergencyHelpAvailable = _features.IsEnabled(FeatureNames.EmergencyHelp);

        var people = await _people.GetPeopleAsync();
        People.Clear();
        foreach (var person in people)
        {
            People.Add(new PersonCardViewModel(person, OpenPersonAsync));
        }
    });

    [RelayCommand]
    private Task ChangeAdminPinAsync() => RunAdminAsync(() =>
        _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.ChangeAdminPin)));

    [RelayCommand]
    private Task SetUserPinAsync() => RunAdminAsync(() =>
        _navigation.PushAsync(Routes.PinEntry, PinEntryViewModel.CreateParameters(PinEntryMode.SetUserPin)));

    [RelayCommand]
    private Task RemoveUserPinAsync() => RunAdminAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.SecurityRemoveUserPinConfirmTitle,
            AppResources.SecurityRemoveUserPinConfirmMessage,
            AppResources.SecurityRemoveButton,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _security.RemoveUserPinAsync();
        await RefreshSecurityStateAsync();
    });

    [RelayCommand]
    private Task ToggleBiometricsAsync() => RunAdminAsync(async () =>
    {
        var result = await _security.SetBiometricUnlockEnabledAsync(!IsBiometricUnlockEnabled);
        await RefreshSecurityStateAsync();
        if (result == BiometricSetupResult.NotConfirmed)
        {
            BiometricStatus = AppResources.SecurityBiometricNotConfirmed;
        }
    });

    [RelayCommand]
    private Task OpenEmergencySettingsAsync() => RunAdminAsync(() => _navigation.PushAsync(Routes.EmergencySettings));

    [RelayCommand]
    private Task AddPersonAsync() => RunAdminAsync(() =>
        _navigation.PushAsync(Routes.PersonEdit, PersonEditViewModel.CreateParameters(personId: null)));

    private Task OpenPersonAsync(Guid personId) => RunAdminAsync(() =>
        _navigation.PushAsync(Routes.PersonEdit, PersonEditViewModel.CreateParameters(personId)));

    private async Task RefreshSecurityStateAsync()
    {
        HasUserPin = await _security.HasPinAsync(PinKind.User);
        IsBiometricUnlockEnabled = await _security.IsBiometricUnlockEnabledAsync();
        var available = await _biometrics.GetAvailabilityAsync() == BiometricAvailability.Available;

        CanChangeBiometrics = IsBiometricUnlockEnabled || (HasUserPin && available);
        BiometricStatus = IsBiometricUnlockEnabled ? AppResources.SecurityBiometricOn
            : !available ? AppResources.SecurityBiometricUnavailable
            : !HasUserPin ? AppResources.SecurityBiometricNeedsUserPin
            : AppResources.SecurityBiometricOff;
    }
}
