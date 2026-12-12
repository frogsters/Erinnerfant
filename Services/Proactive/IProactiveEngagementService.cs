namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Gentle impulses of issue #37: reads what is waiting, decides the start page greeting and the invitation of the
/// elephant header. The check-ins themselves are delivered by <see cref="CheckInCardProducer"/>.
/// </summary>
public interface IProactiveEngagementService
{
    /// <summary>Reads what is waiting for the senior right now; never throws.</summary>
    Task<EngagementSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Claims the greeting of the start page if it is due after a longer pause, outside the quiet hours and the cooldown;
    /// records the visit either way.
    /// </summary>
    /// <returns>The greeting, or <c>null</c> when the start page stays silent.</returns>
    Task<AppOpenGreetingCue?> TryClaimGreetingAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the invitation shown in the elephant header: something left open or a waiting check-in; or <c>null</c>.</summary>
    Task<EngagementInvitation?> GetInvitationAsync(CancellationToken cancellationToken = default);

    /// <summary>Records that the start page was just shown or left, so a quick tab switch never counts as a pause.</summary>
    void MarkSeen();
}
