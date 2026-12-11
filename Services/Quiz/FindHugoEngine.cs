using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IFindHugoEngine"/>. The people come from <see cref="IUserPhotoPoolService.GetContactPhotosAsync"/>:
/// real contact photos of any size first, filled up with the bundled comic portraits; a real contact is searched
/// whenever one is on the board.
/// </summary>
public sealed class FindHugoEngine : IFindHugoEngine
{
    private readonly IUserPhotoPoolService _photos;
    private readonly IRandomProvider _random;
    private readonly ILogger<FindHugoEngine> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FindHugoEngine"/> class.
    /// </summary>
    public FindHugoEngine(IUserPhotoPoolService photos, IRandomProvider random, ILogger<FindHugoEngine> logger)
    {
        _photos = photos;
        _random = random;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<FindHugoRound> CreateRoundAsync(int level, CancellationToken cancellationToken = default)
    {
        var parameters = FindHugoLevelCatalog.Get(level);
        var seed = (int)(_random.NextDouble() * int.MaxValue);
        var pool = await _photos.GetContactPhotosAsync(new ContactPhotoRequest(parameters.PeopleCount), cancellationToken).ConfigureAwait(false);
        var people = pool
            .Where(p => !string.IsNullOrWhiteSpace(p.DisplayName) && !string.IsNullOrWhiteSpace(p.Source))
            .DistinctBy(p => p.DisplayName!.Trim(), StringComparer.CurrentCultureIgnoreCase)
            .Take(parameters.PeopleCount)
            .ToList();
        if (people.Count < 2)
        {
            // The pool never throws, but a board needs two people at least: the comic figures always are there.
            _logger.LogWarning("The photo pool offered {Count} people, the comic portraits are used instead", people.Count);
            people = BundledPhotos.ComicPortraits
                .Take(parameters.PeopleCount)
                .Select(p => new PoolPhoto(p.Source, PoolPhotoKind.ComicPortrait, p.DisplayName))
                .ToList();
        }

        var realContacts = people.Count(p => p.Kind == PoolPhotoKind.ContactPhoto);
        var board = FindHugoBoard.Create(parameters, people.Count, realContacts, seed);
        return new FindHugoRound(parameters, seed, people, board);
    }

    /// <inheritdoc />
    public FindHugoRound Restore(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.QuizType != QuizType.FindHugo
            || session.DifficultyLevel < 1
            || session.DifficultyLevel > FindHugoLevelCatalog.MaxLevel)
        {
            throw new FormatException("The kept game is no \"Finde Hugo\" game of a known level.");
        }

        var parameters = FindHugoLevelCatalog.Get(session.DifficultyLevel);
        var (people, boardState) = FindHugoRound.ReadState(session.BoardState);
        if (people.Count < 2)
        {
            throw new FormatException("The kept game has too few people.");
        }

        var board = FindHugoBoard.Restore(parameters, people.Count, boardState);
        return new FindHugoRound(parameters, session.Seed, people, board);
    }
}
