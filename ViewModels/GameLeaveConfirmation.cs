using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The question shared by all games when a running round is left by the back button: the round stays kept as an open game.
/// </summary>
internal static class GameLeaveConfirmation
{
    /// <summary>Asks whether the running round should really be left.</summary>
    /// <param name="dialogs">The dialog service.</param>
    /// <returns><c>true</c> for "Wirklich verlassen", <c>false</c> for "Zurück zum Spiel".</returns>
    public static Task<bool> AskAsync(IDialogService dialogs) => dialogs.ConfirmAsync(
        AppResources.GameLeaveTitle,
        AppResources.GameLeaveMessage,
        AppResources.GameLeaveConfirm,
        AppResources.GameLeaveStay);
}
