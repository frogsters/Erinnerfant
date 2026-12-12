namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Timing of the help button. Tests use short values to stay fast and deterministic.
/// </summary>
public sealed class EmergencyOptions
{
    /// <summary>Default time the senior has to cancel an accidental tap.</summary>
    public static readonly TimeSpan DefaultUndoWindow = TimeSpan.FromSeconds(5);

    /// <summary>Gets the time between the tap and sending, during which the request can still be cancelled.</summary>
    public TimeSpan UndoWindow { get; init; } = DefaultUndoWindow;

    /// <summary>Gets how long a fresh position is awaited before the last known one is used.</summary>
    public TimeSpan LocationTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets the longest wait for the sent confirmation of the location text message. The call runs in parallel and never
    /// waits for it (issue #51); the message is already handed to the system when the wait ends.
    /// </summary>
    public TimeSpan SmsTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Gets how long the test message of the emergency settings waits for the sent confirmation (issue #51).</summary>
    public TimeSpan TestSmsTimeout { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>Gets how long a request kept offline is still delivered later; older ones would only cause confusion.</summary>
    public TimeSpan QueuedAlertLifetime { get; init; } = TimeSpan.FromHours(1);
}
