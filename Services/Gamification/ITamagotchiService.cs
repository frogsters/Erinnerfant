namespace Erinnerfant.Services.Gamification;

/// <summary>
/// Feeds the elephant of the start page (issue #31) from social and everyday activity: conversations with known
/// contacts, recognized places, diary entries and time spent playing. Cognitive results never count.
/// </summary>
public interface ITamagotchiService
{
    /// <summary>Gets the elephant's status for the rolling window ending now.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<TamagotchiStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}
