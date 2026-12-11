namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Runs a help request once its undo window has passed: locate, notify all admin contacts and, if the admin
/// switched it on, call the first emergency contact.
/// </summary>
public interface IEmergencyHelpService
{
    /// <summary>Gets the time the senior has to cancel an accidental tap.</summary>
    TimeSpan UndoWindow { get; }

    /// <summary>Sends the help request. Never throws; problems are reported in the result.</summary>
    Task<EmergencyHelpResult> SendHelpAsync();

    /// <summary>Sends recent requests again that were kept offline. Never throws.</summary>
    Task RetryQueuedAsync();
}
