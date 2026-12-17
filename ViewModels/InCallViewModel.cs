using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the call screen of the own phone function (issue #97): who calls, the state and the talk time, large
/// buttons to answer, reject and hang up, and switches for the loudspeaker, the microphone and the keypad. It follows
/// <see cref="IOngoingCallService.Current"/> between <see cref="Activate"/> and <see cref="Deactivate"/> and asks to be
/// closed a moment after the last call ended.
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
    private OngoingCall? _shown;
    private ITimer? _ticker;
    private ITimer? _closer;
    private bool _isActive;

    [ObservableProperty]
    private string callerName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNumberText))]
    private string numberText = string.Empty;

    [ObservableProperty]
    private string statusText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDuration))]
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

    /// <summary>
    /// Initializes a new instance of the <see cref="InCallViewModel"/> class.
    /// </summary>
    public InCallViewModel(
        IOngoingCallService calls,
        IPhoneNumberFormatter formatter,
        IUiDispatcher dispatcher,
        TimeProvider time,
        ILogger<InCallViewModel> logger)
        : base(logger)
    {
        _calls = calls;
        _formatter = formatter;
        _dispatcher = dispatcher;
        _time = time;
    }

    /// <summary>Raised on the UI thread when the screen should close because no call is left.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets a value indicating whether the number is shown below the caller's name.</summary>
    public bool HasNumberText => NumberText.Length > 0;

    /// <summary>Gets a value indicating whether a talk time is shown.</summary>
    public bool HasDuration => DurationText.Length > 0;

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

    /// <summary>Starts following the calls and the talk time.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _calls.Changed += OnCallsChanged;
        _ticker = _time.CreateTimer(_ => _dispatcher.Post(UpdateDuration), null, TickInterval, TickInterval);
        Refresh();
    }

    /// <summary>Stops following the calls.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _calls.Changed -= OnCallsChanged;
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
