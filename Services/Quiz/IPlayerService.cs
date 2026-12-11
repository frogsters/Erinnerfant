namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Knows who plays right now (issue #26): the main user or a guest, chosen on the "Wer spielt?" screen before every game
/// and again when the player changes in the middle of a session.
/// </summary>
public interface IPlayerService
{
    /// <summary>Raised after another player was chosen.</summary>
    event EventHandler? PlayerChanged;

    /// <summary>Gets the player chosen last, or <c>null</c> before the first choice.</summary>
    ActivePlayer? Current { get; }

    /// <summary>Gets the two tiles of the "Wer spielt?" screen: the main user with name and photo, and the guest.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<PlayerChoices> GetChoicesAsync(CancellationToken cancellationToken = default);

    /// <summary>Makes <paramref name="player"/> the active player.</summary>
    void Select(ActivePlayer player);
}

/// <summary>
/// The tiles of the "Wer spielt?" screen.
/// </summary>
/// <param name="MainUser">The main user, whose games are scored.</param>
/// <param name="Guest">A guest, whose games are never scored.</param>
public sealed record PlayerChoices(ActivePlayer MainUser, ActivePlayer Guest);
