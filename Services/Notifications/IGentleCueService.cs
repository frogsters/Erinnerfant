namespace Erinnerfant.Services.Notifications;

/// <summary>
/// The combined soft cue of issue #37: a soft chime with a gentle vibration, each following its setting, so impulses are
/// noticed in a quiet room or with reduced hearing.
/// </summary>
public interface IGentleCueService
{
    /// <summary>Plays the cue; never throws.</summary>
    /// <param name="withSound">Whether the soft chime sounds; the vibration follows only the haptics setting.</param>
    /// <param name="cancellationToken">Cancels waiting for the chime.</param>
    /// <returns>Whether anything was played or felt.</returns>
    Task<bool> PlayAsync(bool withSound, CancellationToken cancellationToken = default);
}
