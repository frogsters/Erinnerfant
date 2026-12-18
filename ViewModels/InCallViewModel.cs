using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the call screen of the own phone function (issues #97, #134): who calls (with photo or initials),
/// the state and talk time, buttons respecting <see cref="ButtonPresentation"/>, a compact keypad sheet that closes
/// without ending the call, and answer/hang-up buttons that always carry a short label.
/// </summary>
public sealed partial class InCallViewModel : ViewModelBase
{
    /// <summary>How long "Beendet" stays visible before the screen closes.</summary>
    public static readonly TimeSpan EndedDisplayTime = TimeSpan.FromSeconds(2);

    /// <summary>Most key tones shown above the keypad.</summary>
    public const int MaxKeypadDigits = 24;

    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly IOngoingCallService _calls;
    private readonly IPhoneNumberFormatter _formatter;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private readonly ISettingsService? _settings;
    private OngoingCall? _shown;
    private ITimer? _ticker;
    private ITimer? _closer;
    private bool _isActive;

    [ObservableProperty]
    private string callerName = string.Empty;

    [ObservableProperty]
    private string? callerPhotoUri;

    [ObservableProperty]
    private string? callerInitials;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNumberText))]
    private string numberText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusWithDurationText))]
    private string statusText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDuration))]
    [NotifyPropertyChangedFor(nameof(StatusWithDurationText))]
    private string durationText = string.Empty;

    [ObservableProperty]
    private bool isRinging;

    [ObservableProperty]
    private bool showsCallControls;

    [ObservableProperty]
    private bool isHolding;

    [ObservableProperty]
    private bool isMuted;

    [ObservableProperty]
    private bool isSpeakerOn;

    [ObservableProperty]
    private bool isKeypadVisible;

    [ObservableProperty]
    private bool isEnded;

    [ObservableProperty]
    private string keypadDigits = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleColumns))]
    private ButtonPresentation buttonPresentation = ButtonPresentation.IconWithLabel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleColumns))]
    private TextScale textScale = TextScale.Normal;

    /// <summary>
    /// Initializes a new instance of the <see cref="InCallViewModel"/> class.
    /// </summary>
    public InCallViewModel(
        IOngoingCallService calls,
        IPhoneNumberFormatter formatter,
        IUiDispatcher dispatcher,
        TimeProvider time,
        ILogger<InCallViewModel> logger,
        ISettingsService? settings = null)
        : base(logger)
    {
        _calls = calls;
        _formatter = formatter;
        _dispatcher = dispatcher;
        _time = time;
        _settings = settings;
        ApplySettings();
    }

    /// <summary>Raised on the UI thread when the screen should close because no call is left.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets a value indicating whether the number is shown below the caller's name.</summary>
    public bool HasNumberText => NumberText.Length > 0;

    /// <summary>Gets a value indicating whether a talk time is shown.</summary>
    public bool HasDuration => DurationText.Length > 0;

    /// <summary>Gets the combined status and duration line (e.g. "Du telefonierst · 02:14").</summary>
    public string StatusWithDurationText => HasDuration && !IsEnded && !IsRinging
        ? string.Format(CultureInfo.CurrentCulture, AppResources.InCallStatusActiveWithDurationFormat, DurationText)
        : StatusText;

    /// <summary>Gets the number of columns for the call toggle buttons (3 → 2 → 1 per docs/DESIGN.md).</summary>
    public int ToggleColumns => GetToggleColumns(TextScale, ButtonPresentation);

    /// <summary>
    /// Computes how many columns the call toggle buttons use so labels never clip or break awkwardly (docs/DESIGN.md).
    /// </summary>
    public static int GetToggleColumns(TextScale scale, ButtonPresentation presentation)
    {
        var isLargeText = scale is TextScale.Large or TextScale.ExtraLarge;
        if (presentation == ButtonPresentation.TextOnly)
        {
            return isLargeText ? 1 : 2;
        }

        return isLargeText ? 2 : 3;
    }

    /// <summary>Formats a talk time as "m:ss", or "h:mm:ss" from one hour on.</summary>
    public static string FormatDuration(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            duration = TimeSpan.Zero;
        }

        return duration.TotalHours >= 1
            ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)duration.TotalHours, duration.Minutes, duration.Seconds)
            : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", (int)duration.TotalMinutes, duration.Seconds);
    }

    /// <summary>Starts following the calls, settings and talk time.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _calls.Changed += OnCallsChanged;
        if (_settings is not null)
        {
            _settings.Changed += OnSettingsChanged;
        }

        ApplySettings();
        _ticker = _time.CreateTimer(_ => _dispatcher.Post(UpdateDuration), null, TickInterval, TickInterval);
        Refresh();
    }

    /// <summary>Stops following the calls and settings.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _calls.Changed -= OnCallsChanged;
        if (_settings is not null)
        {
            _settings.Changed -= OnSettingsChanged;
        }

        _ticker?.Dispose();
        _ticker = null;
        _closer?.Dispose();
        _closer = null;
    }

    [RelayCommand]
    private void Answer() => Run(_calls.Answer());

    [RelayCommand]
    private void Reject() => Run(_calls.Reject());

    [RelayCommand]
    private void HangUp() => Run(_calls.HangUp());

    [RelayCommand]
    private void Resume() => Run(_calls.Resume());

    [RelayCommand]
    private void ToggleMute() => Run(_calls.ToggleMute());

    [RelayCommand]
    private void ToggleSpeaker() => Run(_calls.ToggleSpeaker());

    [RelayCommand]
    private void ToggleKeypad() => IsKeypadVisible = ShowsCallControls && !IsKeypadVisible;

    /// <summary>Closes the keypad sheet without ending or changing the running call (issue #134).</summary>
    [RelayCommand]
    private void CloseKeypad() => IsKeypadVisible = false;

    [RelayCommand]
    private void SendTone(string? key)
    {
        if (string.IsNullOrEmpty(key) || key.Length != 1)
        {
            return;
        }

        if (_calls.SendTone(key[0]))
        {
            var digits = KeypadDigits + key;
            KeypadDigits = digits.Length > MaxKeypadDigits ? digits[^MaxKeypadDigits..] : digits;
        }
    }

    private void Run(bool succeeded)
    {
        ErrorMessage = succeeded ? null : AppResources.InCallActionFailed;
        Refresh();
    }

    private void OnCallsChanged(object? sender, EventArgs e) => _dispatcher.Post(Refresh);

    private void OnSettingsChanged(object? sender, AppSettings e) => _dispatcher.Post(ApplySettings);

    private void ApplySettings()
    {
        if (_settings is null)
        {
            return;
        }

        ButtonPresentation = _settings.Current.ButtonPresentation;
        TextScale = _settings.Current.TextScale;
    }

    private void Refresh()
    {
        if (!_isActive)
        {
            return;
        }

        var call = _calls.Current;
        if (call is null || call.IsEnding)
        {
            ShowEnded();
            return;
        }

        _closer?.Dispose();
        _closer = null;
        if (_shown?.Id != call.Id)
        {
            KeypadDigits = string.Empty;
            IsKeypadVisible = false;
            ErrorMessage = null;
        }

        _shown = call;
        var audio = _calls.Audio;
        var number = call.PhoneNumber is null ? null : _formatter.Format(call.PhoneNumber);
        CallerName = call.ContactName ?? number ?? AppResources.InCallUnknownCaller;
        CallerPhotoUri = call.PhotoUri;
        CallerInitials = AvatarInitials.FromName(call.ContactName);
        NumberText = call.ContactName is not null && number is not null ? number : string.Empty;
        StatusText = call.State switch
        {
            PhoneCallState.Ringing => AppResources.InCallStatusIncoming,
            PhoneCallState.Dialing or PhoneCallState.Connecting => AppResources.InCallStatusDialing,
            PhoneCallState.Holding => AppResources.InCallStatusHolding,
            _ => AppResources.InCallStatusActive
        };
        IsEnded = false;
        IsRinging = call.State == PhoneCallState.Ringing;
        ShowsCallControls = !IsRinging;
        IsHolding = call.State == PhoneCallState.Holding;
        IsMuted = audio.IsMuted;
        IsSpeakerOn = audio.IsSpeakerOn;
        if (!ShowsCallControls)
        {
            IsKeypadVisible = false;
        }

        UpdateDuration();
    }

    private void ShowEnded()
    {
        IsEnded = true;
        IsRinging = false;
        ShowsCallControls = false;
        IsHolding = false;
        IsKeypadVisible = false;
        StatusText = AppResources.InCallStatusEnded;
        if (_shown is null)
        {
            CallerName = string.Empty;
            CallerPhotoUri = null;
            CallerInitials = null;
        }

        _closer ??= _time.CreateTimer(_ => _dispatcher.Post(RequestClose), null, EndedDisplayTime, Timeout.InfiniteTimeSpan);
    }

    private void RequestClose()
    {
        if (!_isActive || !IsEnded)
        {
            return;
        }

        Logger.LogDebug("The call screen closes: no call left");
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateDuration()
    {
        if (IsEnded)
        {
            return;
        }

        DurationText = _shown?.ConnectedAtUtc is { } connectedAt && _shown.State is PhoneCallState.Active or PhoneCallState.Holding
            ? FormatDuration(_time.GetUtcNow().UtcDateTime - connectedAt)
            : string.Empty;
    }
}
