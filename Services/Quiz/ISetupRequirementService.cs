namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Decides whether the start page sends the user to setup (issues #85, #94): only when a value the app needs is missing,
/// and at most once per app run.
/// </summary>
public interface ISetupRequirementService
{
    /// <summary>
    /// Gets a value indicating whether setup is to be offered now: the primary person or one of the required values (name,
    /// date of birth) is missing and setup was not offered yet in this run. A complete profile never needs setup.
    /// </summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<bool> ShouldOfferSetupAsync(CancellationToken cancellationToken = default);
}
