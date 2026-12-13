namespace Erinnerfant.Services.Notifications;

/// <summary>Outcome of playing the start tone.</summary>
public enum AppTonePlayResult
{
    /// <summary>The tone sounded.</summary>
    Played,

    /// <summary>The device is muted, on vibration or in do-not-disturb mode, so the tone stayed silent.</summary>
    Silenced,

    /// <summary>The platform has no start tone.</summary>
    Unsupported,

    /// <summary>The tone could not be played.</summary>
    Failed
}

/// <summary>
/// Plays the fixed start tone of all app messages, the elephant trumpet (issue #33), unless the device is muted or in
/// do-not-disturb mode.
/// </summary>
public interface IAppTonePlayer
{
    /// <summary>Plays the start tone once.</summary>
    Task<AppTonePlayResult> PlayStartToneAsync(CancellationToken cancellationToken = default);

    /// <summary>Plays the soft chime of the gentle impulses once (issue #37), much calmer than the trumpet.</summary>
    Task<AppTonePlayResult> PlaySoftChimeAsync(CancellationToken cancellationToken = default);

    /// <summary>Plays the slow, descending trumpet of the sad elephant once (issue #73).</summary>
    Task<AppTonePlayResult> PlaySadToneAsync(CancellationToken cancellationToken = default);
}
