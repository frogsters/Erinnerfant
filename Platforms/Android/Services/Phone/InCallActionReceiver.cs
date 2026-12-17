using Android.App;
using Android.Content;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>Carries out the buttons of the call notifications (issue #97): answer, reject and hang up.</summary>
[BroadcastReceiver(Name = "at.erinnerfant.app.InCallActionReceiver", Exported = false)]
public sealed class InCallActionReceiver : BroadcastReceiver
{
    /// <summary>Answers the ringing call.</summary>
    public const string ActionAnswer = "at.erinnerfant.app.action.CALL_ANSWER";

    /// <summary>Rejects the ringing call.</summary>
    public const string ActionReject = "at.erinnerfant.app.action.CALL_REJECT";

    /// <summary>Ends the running call.</summary>
    public const string ActionHangUp = "at.erinnerfant.app.action.CALL_HANG_UP";

    /// <summary>Creates the pending intent of a notification button.</summary>
    internal static PendingIntent CreatePendingIntent(Context context, string action, int requestCode) =>
        PendingIntent.GetBroadcast(
            context,
            requestCode,
            new Intent(context, typeof(InCallActionReceiver)).SetAction(action),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;

    /// <inheritdoc />
    public override void OnReceive(Context? context, Intent? intent)
    {
        var services = IPlatformApplication.Current?.Services;
        var calls = services?.GetService<IOngoingCallService>();
        if (calls is null)
        {
            return;
        }

        var done = intent?.Action switch
        {
            ActionAnswer => calls.Answer(),
            ActionReject => calls.Reject(),
            ActionHangUp => calls.HangUp(),
            _ => true
        };
        if (!done)
        {
            services?.GetService<ILogger<InCallActionReceiver>>()?.LogWarning("The call notification action {Action} had no effect", intent?.Action);
        }
    }
}
