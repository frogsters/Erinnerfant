using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IPlayerService"/>: the main user is the primary person of the household with their photo.
/// </summary>
public sealed class PlayerService : IPlayerService
{
    private readonly IPersonRepository _people;
    private readonly ILogger<PlayerService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlayerService"/> class.
    /// </summary>
    public PlayerService(IPersonRepository people, ILogger<PlayerService> logger)
    {
        _people = people;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? PlayerChanged;

    /// <inheritdoc />
    public ActivePlayer? Current { get; private set; }

    /// <inheritdoc />
    public async Task<PlayerChoices> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        var guest = new ActivePlayer(PlayerKind.Guest, AppResources.PlayerGuestName, PhotoPath: null);
        try
        {
            var person = await _people.GetPrimaryPersonAsync().ConfigureAwait(false);
            var name = string.IsNullOrWhiteSpace(person?.Name) ? AppResources.PlayerMainUserFallbackName : person.Name.Trim();
            return new PlayerChoices(new ActivePlayer(PlayerKind.MainUser, name, person?.PhotoPath), guest);
        }
        catch (Exception ex)
        {
            // The choice must never block a game; the main user tile then shows the neutral name.
            _logger.LogError(ex, "Reading the primary person for the player choice failed");
            return new PlayerChoices(new ActivePlayer(PlayerKind.MainUser, AppResources.PlayerMainUserFallbackName, PhotoPath: null), guest);
        }
    }

    /// <inheritdoc />
    public void Select(ActivePlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (player == Current)
        {
            return;
        }

        Current = player;
        PlayerChanged?.Invoke(this, EventArgs.Empty);
    }
}
