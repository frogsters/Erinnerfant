using Android.App;
using Android.Content;
using Android.OS;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// Brings up the own call screen (issue #97). A ringing call gets the call notification, whose full-screen intent shows the
/// call screen over the lock screen; while Erinnerfant is in use, e.g. in the kiosk mode, the screen opens at once. An
/// outgoing or answered call opens the call screen directly and keeps a notification leading back to it.
/// </summary>
public sealed class AndroidInCallPresenter : IInCallNavigator
{
    private readonly IOngoingCallService _calls;
    private readonly IPhoneNumberFormatter _formatter;
    private readonly ILogger<AndroidInCallPresenter> _logger;
    private readonly Handler _handler = new(Looper.MainLooper!);
    private bool _isStarted;
    private string? _notifiedRinging;
    private string? _openedFor;
    private (string Id, string Name)? _ongoingShown;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidInCallPresenter"/> class.
    /// </summary>
    public AndroidInCallPresenter(IOngoingCallService calls, IPhoneNumberFormatter formatter, ILogger<AndroidInCallPresenter> logger)
    {
        _calls = calls;
        _formatter = formatter;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool TryOpenRunningCall()
    {
        var call = _calls.Current;
        if (call is null || call.IsEnding)
        {
            return false;
        }

        var callId = call.Id;
        _handler.Post(() =>
        {
            try
            {
                Open(AndroidApplication.Context, callId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Re-opening the running call screen failed");
            }
        });
        return true;
    }

    /// <summary>Starts following the calls; called by the in-call service, idempotent.</summary>
    public void Start()
    {
        if (_isStarted)
        {
            return;
        }

        _isStarted = true;
        _calls.Changed += (_, _) => _handler.Post(Update);
        _handler.Post(Update);
    }

    private void Update()
    {
        var context = AndroidApplication.Context;
        try
        {
            var call = _calls.Current;
            if (call is null || call.IsEnding)
            {
                AndroidInCallNotifier.Cancel(context);
                _notifiedRinging = null;
                _openedFor = null;
                _ongoingShown = null;
                return;
            }

            var name = call.ContactName
                ?? (call.PhoneNumber is null ? AppResources.InCallUnknownCaller : _formatter.Format(call.PhoneNumber));
            if (call.State == PhoneCallState.Ringing)
            {
                if (_notifiedRinging == call.Id)
                {
                    return;
                }

                _notifiedRinging = call.Id;
                _ongoingShown = null;
                var notified = AndroidInCallNotifier.ShowIncoming(context, name);
                if (!notified || IsAppInForeground(context))
                {
                    // A visible app opens its own screen; the full-screen intent alone shows only a banner while the device is in use.
                    Open(context, call.Id);
                }

                return;
            }

            if (_ongoingShown != (call.Id, name))
            {
                _ongoingShown = (call.Id, name);
                AndroidInCallNotifier.ShowOngoing(context, name);
            }

            if (_openedFor != call.Id)
            {
                Open(context, call.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Showing the call screen failed");
        }
    }

    private void Open(Context context, string callId)
    {
        _openedFor = callId;
        context.StartActivity(InCallActivity.CreateIntent(context));
        _logger.LogDebug("Call screen opened");
    }

    private static bool IsAppInForeground(Context context)
    {
        var state = new ActivityManager.RunningAppProcessInfo();
        ActivityManager.GetMyMemoryState(state);
        return CardAlertForegroundPolicy.IsAppInForeground(
            state.Importance == Importance.Foreground,
            (context.GetSystemService(Context.PowerService) as PowerManager)?.IsInteractive ?? false,
            (context.GetSystemService(Context.KeyguardService) as KeyguardManager)?.IsKeyguardLocked ?? true);
    }
}
