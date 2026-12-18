using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the four-digit PIN keypad used to unlock either tier and to set up PINs.
/// </summary>
/// <remarks>
/// The biometric option is offered only in <see cref="PinEntryMode.UnlockUser"/>; the admin tier is
/// unlocked exclusively with the admin PIN. Digits typed while a PIN is checked are kept for the next
/// entry instead of being dropped, and a lockout after too many wrong PINs is shown as a live countdown
/// with the keypad disabled (issue #109).
/// </remarks>
public partial class PinEntryViewModel : ViewModelBase
{
    /// <summary>Minimum time the four filled dots stay visible after the last digit, so the entry is seen as complete.</summary>
    public static readonly TimeSpan CompletedEntryDisplayTime = TimeSpan.FromMilliseconds(250);

    private const string ModeParameter = "mode";
    private const string ReturnRouteParameter = "returnRoute";
    private static readonly TimeSpan CountdownInterval = TimeSpan.FromSeconds(1);

    private readonly IAdminSessionService _adminSession;
    private readonly ISecurityService _security;
    private readonly IUserLockService _userLock;
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _timeProvider;
    private PinEntryMode _mode = PinEntryMode.UnlockAdmin;
    private string _returnRoute = Routes.Settings;
    private string _entered = string.Empty;
    private string? _firstEntry;
    private bool _biometricsOffered;
    private bool _isLoading;
    private bool _isSubmitting;
    private bool _showsCompletedEntry;
    private DateTimeOffset _lockedUntil;
    private ITimer? _countdownTimer;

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

    [ObservableProperty]
    private bool isCaregiverEntry = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKeypadEnabled))]
    [NotifyCanExecuteChangedFor(nameof(EnterDigitCommand), nameof(BackspaceCommand), nameof(ClearCommand))]
    private bool isLockedOut;

    /// <summary>
    /// Initializes a new instance of the <see cref="PinEntryViewModel"/> class.
    /// </summary>
    public PinEntryViewModel(
        IAdminSessionService adminSession,
        ISecurityService security,
        IUserLockService userLock,
        INavigationService navigation,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ILogger<PinEntryViewModel> logger)
        : base(logger)
    {
        _adminSession = adminSession;
        _security = security;
        _userLock = userLock;
        _navigation = navigation;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider;
        Dots = Enumerable.Range(0, PinPolicy.Length).Select(_ => new PinDotViewModel()).ToList();
        Configure(PinEntryMode.UnlockAdmin);
    }

    /// <summary>Gets one indicator per PIN digit.</summary>
    public IReadOnlyList<PinDotViewModel> Dots { get; }

    /// <summary>Gets a value indicating whether digits can be typed; not while a lockout runs.</summary>
    public bool IsKeypadEnabled => !IsLockedOut;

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

    /// <summary>Applies the navigation parameters created by <see cref="CreateParameters"/>.</summary>
    public void ApplyQuery(IDictionary<string, object> query)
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
        IsCaregiverEntry = mode != PinEntryMode.UnlockUser;
        ResetEntry();
        UpdateTexts();
    }

    /// <summary>Stops the lockout countdown, e.g. when the page is left.</summary>
    public void Deactivate()
    {
        _countdownTimer?.Dispose();
        _countdownTimer = null;
    }

    /// <summary>Resolves the actual mode, shows a running lockout and offers biometrics once when unlocking the user tier.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        _isLoading = true;
        try
        {
            await RunSafeAsync(async () =>
            {
                if (_mode == PinEntryMode.UnlockAdmin && !await _adminSession.IsAdminPinConfiguredAsync())
                {
                    // Keeps digits typed while the page was loading.
                    var typed = _entered;
                    Configure(PinEntryMode.CreateAdminPin, _returnRoute);
                    _entered = typed;
                    UpdateDots();
                }

                if ((_mode is PinEntryMode.ChangeAdminPin or PinEntryMode.SetUserPin) && !_adminSession.IsAdminUnlocked)
                {
                    Logger.LogWarning("PIN change in mode {Mode} refused: admin tier is locked", _mode);
                    await _navigation.GoBackAsync();
                    return;
                }

                if (VerifiedKind is { } kind && await _security.GetLockoutRemainingAsync(kind) is { } remaining && remaining > TimeSpan.Zero)
                {
                    StartLockout(remaining);
                }

                CanUseBiometrics = _mode == PinEntryMode.UnlockUser && await _userLock.IsBiometricUnlockAvailableAsync();
            });
        }
        finally
        {
            _isLoading = false;
        }

        await SubmitCompletedEntriesAsync();

        if (CanUseBiometrics && !_biometricsOffered)
        {
            _biometricsOffered = true;
            await UseBiometricsAsync();
        }
    }

    /// <summary>Gets the PIN checked in the current mode, or <c>null</c> when a new PIN is being set.</summary>
    private PinKind? VerifiedKind => _mode switch
    {
        PinEntryMode.UnlockAdmin => PinKind.Admin,
        PinEntryMode.UnlockUser => PinKind.User,
        _ => null
    };

    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(IsKeypadEnabled))]
    private async Task EnterDigitAsync(string digit)
    {
        if (IsLockedOut || _entered.Length >= PinPolicy.Length || digit is not { Length: 1 } || !char.IsAsciiDigit(digit[0]))
        {
            return;
        }

        // While a PIN is checked, the digit is kept for the next entry; it is shown once the check is done.
        _entered += digit;
        UpdateDots();
        await SubmitCompletedEntriesAsync();
    }

    [RelayCommand(CanExecute = nameof(IsKeypadEnabled))]
    private void Backspace()
    {
        if (_entered.Length > 0)
        {
            _entered = _entered[..^1];
            UpdateDots();
        }
    }

    [RelayCommand(CanExecute = nameof(IsKeypadEnabled))]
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

    /// <summary>
    /// Opens the return route in place of the PIN page, so the PIN page does not stay on the stack of the page it was
    /// pushed on (issue #147). An absolute route would only switch the visible page and leave the PIN page underneath,
    /// which would show up again when the user returns to that page.
    /// </summary>
    private async Task OpenReturnRouteAsync()
    {
        await _navigation.GoBackAsync();
        await _navigation.GoToAsync(_returnRoute);
    }

    /// <summary>
    /// Submits every complete entry one after the other. Only one check runs at a time; digits typed meanwhile
    /// collect in <see cref="_entered"/> and are submitted next if they form a whole PIN.
    /// </summary>
    private async Task SubmitCompletedEntriesAsync()
    {
        if (_isSubmitting || _isLoading)
        {
            return;
        }

        _isSubmitting = true;
        try
        {
            while (_entered.Length == PinPolicy.Length && !IsLockedOut)
            {
                var pin = _entered;
                _entered = string.Empty;
                _showsCompletedEntry = true;
                UpdateDots();

                var displayTime = Task.Delay(CompletedEntryDisplayTime, _timeProvider);
                var finished = false;
                await RunSafeAsync(async () => finished = await SubmitAsync(pin));
                if (finished)
                {
                    // The page is being left; the filled dots stay until then.
                    return;
                }

                await displayTime;
                _showsCompletedEntry = false;
                UpdateDots();
            }
        }
        finally
        {
            _isSubmitting = false;
        }
    }

    /// <returns><c>true</c> if the entry is done and the page is being replaced or left.</returns>
    private async Task<bool> SubmitAsync(string pin)
    {
        switch (_mode)
        {
            case PinEntryMode.UnlockAdmin:
                if (ShowVerificationResult(await _adminSession.UnlockAsync(pin)))
                {
                    await OpenReturnRouteAsync();
                    return true;
                }

                return false;

            case PinEntryMode.UnlockUser:
                // On success the lock screen is replaced by the app; nothing else to do here.
                return ShowVerificationResult(await _userLock.UnlockWithPinAsync(pin));

            default:
                return await SubmitNewPinAsync(pin);
        }
    }

    private async Task<bool> SubmitNewPinAsync(string pin)
    {
        if (_firstEntry is null)
        {
            _firstEntry = pin;
            UpdateTexts();
            return false;
        }

        var matches = _firstEntry == pin;
        _firstEntry = null;
        UpdateTexts();
        if (!matches)
        {
            ErrorMessage = AppResources.PinErrorMismatch;
            return false;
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
                await OpenReturnRouteAsync();
                return true;
            case PinChangeResult.Saved:
                await _navigation.GoBackAsync();
                return true;
            case PinChangeResult.SameAsOtherPin:
                ErrorMessage = AppResources.PinErrorSameAsOther;
                return false;
            default:
                ErrorMessage = AppResources.ErrorGeneric;
                return false;
        }
    }

    /// <returns><c>true</c> if the PIN matched; otherwise shows the reason and returns <c>false</c>.</returns>
    private bool ShowVerificationResult(PinVerificationResult result)
    {
        var lockoutSeconds = ToWholeSeconds(PinPolicy.LockoutDuration);
        switch (result.Status)
        {
            case PinVerificationStatus.Success:
                ErrorMessage = null;
                return true;
            case PinVerificationStatus.WrongPin when result.RemainingAttempts == 1:
                ErrorMessage = string.Format(AppResources.PinErrorWrongOneLeft, lockoutSeconds);
                break;
            case PinVerificationStatus.WrongPin:
                ErrorMessage = string.Format(AppResources.PinErrorWrong, result.RemainingAttempts, lockoutSeconds);
                break;
            case PinVerificationStatus.LockedOut:
                StartLockout(result.RetryAfter);
                break;
            case PinVerificationStatus.NotConfigured:
                ErrorMessage = AppResources.PinErrorNotConfigured;
                break;
            default:
                ErrorMessage = AppResources.ErrorGeneric;
                break;
        }

        return false;
    }

    /// <summary>Disables the keypad, drops typed digits and counts down the remaining lockout every second.</summary>
    private void StartLockout(TimeSpan retryAfter)
    {
        _lockedUntil = _timeProvider.GetUtcNow() + retryAfter;
        _entered = string.Empty;
        IsLockedOut = true;
        UpdateDots();
        UpdateLockoutMessage();

        _countdownTimer?.Dispose();
        _countdownTimer = _timeProvider.CreateTimer(_ => _dispatcher.Post(OnCountdownTick), null, CountdownInterval, Timeout.InfiniteTimeSpan);
        Logger.LogInformation("PIN entry locked for {RetryAfter}", retryAfter);
    }

    private void OnCountdownTick()
    {
        if (!IsLockedOut)
        {
            return;
        }

        if (_lockedUntil > _timeProvider.GetUtcNow())
        {
            UpdateLockoutMessage();
            _countdownTimer?.Change(CountdownInterval, Timeout.InfiniteTimeSpan);
            return;
        }

        Deactivate();
        IsLockedOut = false;
        ErrorMessage = null;
        UpdateDots();
    }

    private void UpdateLockoutMessage()
    {
        var remaining = _lockedUntil - _timeProvider.GetUtcNow();
        ErrorMessage = string.Format(AppResources.PinErrorLockedOut, Math.Max(1, ToWholeSeconds(remaining)));
    }

    private static int ToWholeSeconds(TimeSpan duration) => (int)Math.Ceiling(duration.TotalSeconds);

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

    /// <summary>Shows all dots filled while an entry is checked, otherwise one per typed digit.</summary>
    private void UpdateDots()
    {
        var filled = _showsCompletedEntry ? PinPolicy.Length : _entered.Length;
        for (var i = 0; i < Dots.Count; i++)
        {
            Dots[i].IsFilled = i < filled;
        }

        ProgressDescription = string.Format(AppResources.PinProgressFormat, filled, PinPolicy.Length);
    }
}
