using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for the green ongoing-call status banner shown at the top of app pages while a call is running (issue #134).
/// Tapping the banner returns directly to the active call screen, even while the app is pinned.
/// </summary>
public partial class OngoingCallBannerViewModel : ViewModelBase, IDisposable
{
    private readonly IOngoingCallService _calls;
    private readonly IInCallNavigator _navigator;
    private readonly IPhoneNumberFormatter _formatter;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private bool _disposed;

    [ObservableProperty]
    private bool isVisible;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string subtitle = string.Empty;

    [ObservableProperty]
    private string accessibleDescription = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="OngoingCallBannerViewModel"/> class.
    /// </summary>
    public OngoingCallBannerViewModel(
        IOngoingCallService calls,
        IInCallNavigator navigator,
        IPhoneNumberFormatter formatter,
        IUiDispatcher dispatcher,
        TimeProvider time,
        ILogger<OngoingCallBannerViewModel> logger)
        : base(logger)
    {
        _calls = calls;
        _navigator = navigator;
        _formatter = formatter;
        _dispatcher = dispatcher;
        _time = time;
        _calls.Changed += OnCallsChanged;
        Refresh();
    }

    /// <summary>Refreshes the banner state and duration from the current call.</summary>
    public void Refresh()
    {
        var call = _calls.Current;
        if (call is null || call.IsEnding)
        {
            IsVisible = false;
            Title = string.Empty;
            Subtitle = string.Empty;
            AccessibleDescription = string.Empty;
            return;
        }

        var name = ResolveCallerLabel(call);
        IsVisible = true;
        Title = string.Format(CultureInfo.CurrentCulture, AppResources.OngoingCallBannerTitleFormat, name);
        Subtitle = BuildSubtitle(call);
        AccessibleDescription = string.Format(CultureInfo.CurrentCulture, AppResources.OngoingCallBannerDescriptionFormat, name);
    }

    [RelayCommand]
    private void ReturnToCall()
    {
        try
        {
            _navigator.TryOpenRunningCall();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Returning to the running call failed");
        }
    }

    private string ResolveCallerLabel(OngoingCall call)
    {
        if (!string.IsNullOrWhiteSpace(call.ContactName))
        {
            return call.ContactName;
        }

        if (!string.IsNullOrWhiteSpace(call.PhoneNumber))
        {
            return _formatter.Format(call.PhoneNumber);
        }

        return AppResources.InCallUnknownCaller;
    }

    private string BuildSubtitle(OngoingCall call)
    {
        if (call.ConnectedAtUtc is not { } started)
        {
            return AppResources.OngoingCallBannerAction;
        }

        var elapsed = _time.GetUtcNow().UtcDateTime - started;
        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }

        var duration = elapsed.TotalHours >= 1
            ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", (int)elapsed.TotalHours, elapsed.Minutes, elapsed.Seconds)
            : string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)elapsed.TotalMinutes, elapsed.Seconds);
        return string.Format(CultureInfo.CurrentCulture, AppResources.OngoingCallBannerActionWithDurationFormat, duration);
    }

    private void OnCallsChanged(object? sender, EventArgs e) => _dispatcher.Post(Refresh);

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _calls.Changed -= OnCallsChanged;
    }
}
