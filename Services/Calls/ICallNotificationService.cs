using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Shows the "Worum ging es?" notification after a call; tapping it opens the call note page with
/// voice input ready.
/// </summary>
public interface ICallNotificationService
{
    /// <summary>Gets a value indicating whether notifications can be shown, i.e. they are supported and allowed.</summary>
    bool CanNotify { get; }

    /// <summary>Shows the notification asking what <paramref name="call"/> was about.</summary>
    /// <param name="call">The processed call; its id is handed back through <see cref="CallNoteLaunch"/>.</param>
    /// <param name="callerName">Display name of the caller, see <see cref="CallerNames"/>.</param>
    Task ShowCallNoteRequestAsync(CallRecord call, string callerName);

    /// <summary>Removes the notification of a call, e.g. once its note has been saved; unknown ids are ignored.</summary>
    void Cancel(Guid callRecordId);
}
