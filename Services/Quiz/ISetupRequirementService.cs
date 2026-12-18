namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Decides whether the start page sends the user to setup (issues #85, #94, #129): when a value the app needs is missing,
/// or once after an update for an installation that was already set up, and at most once per app run.
/// </summary>
public interface ISetupRequirementService
{
    /// <summary>
    /// Gets the setup offer for this start: <see cref="SetupOffer.FirstSetup"/> when the primary person or one of the
    /// required values (name, date of birth) is missing, <see cref="SetupOffer.Reonboarding"/> for the one-time re-run after
    /// an update, otherwise <see cref="SetupOffer.None"/>. An offer is returned at most once per app run.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<SetupOffer> GetOfferAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a value indicating whether any setup offer is to be shown now.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<bool> ShouldOfferSetupAsync(CancellationToken cancellationToken = default);
}
