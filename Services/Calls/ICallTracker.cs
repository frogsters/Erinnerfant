namespace Erinnerfant.Services.Calls;

/// <summary>
/// Turns the platform's call events into finished calls without the device call log (issue #69): the call screening
/// service and the in-app dialer tell who a call is with, the phone state tells whether it was answered and how long it
/// lasted. Every method never throws.
/// </summary>
public interface ICallTracker
{
    /// <summary>Handles a call reported by the call screening service.</summary>
    /// <param name="phoneNumber">The number, or <c>null</c> if withheld.</param>
    /// <param name="direction"><see cref="Models.CallDirection.Incoming"/> or <see cref="Models.CallDirection.Outgoing"/>.</param>
    Task OnCallScreenedAsync(string? phoneNumber, Models.CallDirection direction);

    /// <summary>Handles a call Erinnerfant started itself, e.g. from a contact tile; works without the screening role.</summary>
    Task OnInAppCallStartedAsync(string phoneNumber);

    /// <summary>Handles a change of the phone state.</summary>
    Task OnCallStateChangedAsync(CallState state);
}
