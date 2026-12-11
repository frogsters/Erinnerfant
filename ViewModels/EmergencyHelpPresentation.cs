using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Emergency;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Calm, localized texts of the help button.
/// </summary>
public static class EmergencyHelpPresentation
{
    /// <summary>Gets the countdown text, e.g. "Hilferuf wird in 5 Sekunden gesendet.".</summary>
    public static string GetCountdownText(int remainingSeconds) => remainingSeconds == 1
        ? AppResources.EmergencyCountdownOneSecond
        : string.Format(AppResources.EmergencyCountdownFormat, remainingSeconds);

    /// <summary>Gets the confirmation telling the senior what happened with the help request.</summary>
    public static string GetConfirmation(EmergencyHelpResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var text = result.Dispatch.Status switch
        {
            EmergencyAlertStatus.Sent when result.Dispatch.HasLocation => AppResources.EmergencySent,
            EmergencyAlertStatus.Sent => AppResources.EmergencySentWithoutLocation,
            EmergencyAlertStatus.QueuedOffline => AppResources.EmergencyQueued,
            EmergencyAlertStatus.NoRecipients => AppResources.EmergencyNoRecipients,
            _ => AppResources.EmergencyFailed
        };

        return result.IsCallPlaced ? $"{text} {AppResources.EmergencyCalling}" : text;
    }
}
