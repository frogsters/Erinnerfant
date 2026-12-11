namespace Erinnerfant.Services.Demo;

/// <summary>
/// Drives the demo mode while the start page is shown (issue #33): publishes and retires demo hint cards in a fast cycle
/// and pulses, so the elephant and its visitors are read again.
/// </summary>
public interface IDemoHintCycler
{
    /// <summary>Raised on every pulse of the demo mode and once after it was switched off; may be raised on any thread.</summary>
    event EventHandler? Pulse;

    /// <summary>Starts the cycle; idempotent.</summary>
    void Start();

    /// <summary>Stops the cycle; idempotent.</summary>
    void Stop();
}
