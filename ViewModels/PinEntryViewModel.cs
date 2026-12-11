using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the four-digit PIN keypad used to unlock either tier and to set up PINs.
/// </summary>
/// <remarks>
/// The biometric option is offered only in <see cref="PinEntryMode.UnlockUser"/>; the admin tier is
/// unlocked exclusively with the admin PIN.
/// </remarks>
public partial class PinEntryViewModel : ViewModelBase, IQueryAttributable
{
    private const string ModeParameter = "mode";
    private const string ReturnRouteParameter = "returnRoute";

    private readonly IAdminSessionService _adminSession;
    private readonly ISecurityService _security;
    private readonly IUserLockService _userLock;
    private readonly INavigationService _navigation;
    private PinEntryMode _mode = PinEntryMode.UnlockAdmin;
    private string _returnRoute = Routes.Settings;
    private string _entered = string.Empty;
    private string? _firstEntry;
    private bool _biometricsOffered;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string prompt = string.Empty;

    [ObservableProperty]
    private string progressDescription = string.Empty;

    [ObservableProperty]
    private bool canUseBiometrics;

    [ObservableProperty]
    private bool canCancel = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="PinEntryViewModel"/> class.
    /// </summary>
    public PinEntryViewModel(
        IAdminSessionService adminSession,
        ISecurityService security,
        IUserLockService userLock,
        INavigationService navigation,
        ILogger<PinEntryViewModel> logger)
        : base(logger)
    {
        _adminSession = adminSession;
        _security = security;
        _userLock = userLock;
        _navigation = navigation;
        Dots = Enumerable.Range(0, PinPolicy.Length).Select(_ => new PinDotViewModel()).ToList();
        Configure(PinEntryMode.UnlockAdmin);
    }

    /// <summary>Gets one indicator per PIN digit.</summary>
    public IReadOnlyList<PinDotViewModel> Dots { get; }

    /// <summary>Creates the navigation parameters that open the PIN entry.</summary>
    /// <param name="mode">Purpose of the entry.</param>
    /// <param name="returnRoute">Top-level route, optionally with sub-pages, opened after the admin tier has been unlocked.</param>
    public static IDictionary<string, object> CreateParameters(PinEntryMode mode, string? returnRoute = null)
    {
        var parameters = new Dictionary<string, object> { [ModeParameter] = mode };
        if (returnRoute is not null)
        {
            parameters[ReturnRouteParameter] = returnRoute;
        }

        return parameters;
    }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var mode = query.TryGetValue(ModeParameter, out var value) && value is PinEntryMode m ? m : PinEntryMode.UnlockAdmin;
        var returnRoute = query.TryGetValue(ReturnRouteParameter, out var route) ? route as string : null;
        Configure(mode, returnRoute);
    }

    /// <summary>Sets the purpose of the entry and resets the input.</summary>
    /// <param name="mode">Purpose of the entry.</param>
    /// <param name="returnRoute">Top-level route, optionally with sub-pages, opened after the admin tier has been unlocked.</param>
    public void Configure(PinEntryMode mode, string? returnRoute = null)
    {
        _mode = mode;
        _returnRoute = returnRoute ?? Routes.Settings;
        _firstEntry = null;
        CanCancel = mode != PinEntryMode.UnlockUser;
        ResetEntry();
        UpdateTexts();
    }

    /// <summary>Resolves the actual mode and offers biometrics once when unlocking the user tier.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunSafeAsync(async () =>
        {
            if (_mode == PinEntryMode.UnlockAdmin && !await _adminSession.IsAdminPinConfiguredAsync())
            {
                Configure(PinEntryMode.CreateAdminPin, _returnRoute);
            }

            if ((_mode is PinEntryMode.ChangeAdminPin or PinEntryMode.SetUserPin) && !_adminSession.IsAdminUnlocked)
            {
                Logger.LogWarning("PIN change in mode {Mode} refused: admin tier is locked", _mode);
                await _navigation.GoBackAsync();
                return;
            }

            CanUseBiometrics = _mode == PinEntryMode.UnlockUser && await _userLock.IsBiometricUnlockAvailableAsync();
        });

        if (CanUseBiometrics && !_biometricsOffered)
        {
            _biometricsOffered = true;
            await UseBiometricsAsync();
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task EnterDigitAsync(string digit)
    {
        if (IsBusy || _entered.Length >= PinPolicy.Length || digit is not { Length: 1 } || !char.IsAsciiDigit(digit[0]))
        {
            return;
        }

        _entered += digit;
        UpdateDots();

        if (_entered.Length == PinPolicy.Length)
        {
            var pin = _entered;
            ResetEntry();
            await RunSafeAsync(() => SubmitAsync(pin));
        }
    }

    [RelayCommand]
    private void Backspace()
    {
        if (_entered.Length > 0)
        {
            _entered = _entered[..^1];
            UpdateDots();
        }
    }

    [RelayCommand]
    private void Clear() => ResetEntry();

    [RelayCommand]
    private Task UseBiometricsAsync() => RunSafeAsync(async () =>
    {
        if (_mode != PinEntryMode.UnlockUser)
        {
            return;
        }

        var result = await _userLock.TryUnlockWithBiometricsAsync();
        if (result == BiometricAuthResult.Unavailable)
        {
            CanUseBiometrics = false;
        }
        else if (result != BiometricAuthResult.Succeeded)
        {
            ErrorMessage = AppResources.PinBiometricFallbackHint;
        }
    });

    [RelayCommand]
    private Task CancelAsync() => CanCancel ? _navigation.GoBackAsync() : Task.CompletedTask;

    private async Task SubmitAsync(string pin)
    {
        switch (_mode)
        {
            case PinEntryMode.UnlockAdmin:
                if (ShowVerificationError(await _adminSession.UnlockAsync(pin)))
                {
                    await _navigation.GoToAsync(_returnRoute);
                }

                break;

            case PinEntryMode.UnlockUser:
                // On success the lock screen is replaced by the app; nothing else to do here.
                ShowVerificationError(await _userLock.UnlockWithPinAsync(pin));
                break;

            default:
                await SubmitNewPinAsync(pin);
                break;
        }
    }

    private async Task SubmitNewPinAsync(string pin)
    {
        if (_firstEntry is null)
        {
            _firstEntry = pin;
            UpdateTexts();
            return;
        }

        var matches = _firstEntry == pin;
        _firstEntry = null;
        UpdateTexts();
        if (!matches)
        {
            ErrorMessage = AppResources.PinErrorMismatch;
            return;
        }

        var result = _mode switch
        {
            PinEntryMode.CreateAdminPin => await _adminSession.CreateAdminPinAndUnlockAsync(pin),
            PinEntryMode.ChangeAdminPin => await _security.SetPinAsync(PinKind.Admin, pin),
            _ => await _security.SetPinAsync(PinKind.User, pin)
        };

        switch (result)
        {
            case PinChangeResult.Saved when _mode == PinEntryMode.CreateAdminPin:
                await _navigation.GoToAsync(_returnRoute);
                break;
            case PinChangeResult.Saved:
                await _navigation.GoBackAsync();
                break;
            case PinChangeResult.SameAsOtherPin:
                ErrorMessage = AppResources.PinErrorSameAsOther;
                break;
            default:
                ErrorMessage = AppResources.ErrorGeneric;
                break;
        }
    }

    /// <returns><c>true</c> if the PIN matched; otherwise shows the reason and returns <c>false</c>.</returns>
    private bool ShowVerificationError(PinVerificationResult result)
    {
        ErrorMessage = result.Status switch
        {
            PinVerificationStatus.Success => null,
            PinVerificationStatus.WrongPin when result.RemainingAttempts == 1 => AppResources.PinErrorWrongOneLeft,
            PinVerificationStatus.WrongPin => string.Format(AppResources.PinErrorWrong, result.RemainingAttempts),
            PinVerificationStatus.LockedOut => string.Format(AppResources.PinErrorLockedOut, Math.Max(1, (int)Math.Ceiling(result.RetryAfter.TotalSeconds))),
            PinVerificationStatus.NotConfigured => AppResources.PinErrorNotConfigured,
            _ => AppResources.ErrorGeneric
        };
        return result.Succeeded;
    }

    private void UpdateTexts()
    {
        var confirming = _firstEntry is not null;
        (Title, Prompt) = _mode switch
        {
            PinEntryMode.UnlockAdmin => (AppResources.PinUnlockAdminTitle, AppResources.PinUnlockAdminPrompt),
            PinEntryMode.CreateAdminPin => (AppResources.PinCreateAdminTitle, confirming ? AppResources.PinConfirmAdminPrompt : AppResources.PinCreateAdminPrompt),
            PinEntryMode.ChangeAdminPin => (AppResources.PinChangeAdminTitle, confirming ? AppResources.PinConfirmAdminPrompt : AppResources.PinChangeAdminPrompt),
            PinEntryMode.SetUserPin => (AppResources.PinSetUserTitle, confirming ? AppResources.PinConfirmUserPrompt : AppResources.PinSetUserPrompt),
            _ => (AppResources.PinUnlockUserTitle, AppResources.PinUnlockUserPrompt)
        };
    }

    private void ResetEntry()
    {
        _entered = string.Empty;
        UpdateDots();
    }

    private void UpdateDots()
    {
        for (var i = 0; i < Dots.Count; i++)
        {
            Dots[i].IsFilled = i < _entered.Length;
        }

        ProgressDescription = string.Format(AppResources.PinProgressFormat, _entered.Length, PinPolicy.Length);
    }
}
