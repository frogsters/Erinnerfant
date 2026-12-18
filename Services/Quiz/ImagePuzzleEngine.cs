using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IImagePuzzleEngine"/>.
/// </summary>
public sealed class ImagePuzzleEngine : IImagePuzzleEngine
{
    private readonly IPuzzlePhotoSource _photos;
    private readonly IRandomProvider _random;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImagePuzzleEngine"/> class.
    /// </summary>
    public ImagePuzzleEngine(IPuzzlePhotoSource photos, IRandomProvider random)
    {
        _photos = photos;
        _random = random;
    }

    /// <inheritdoc />
    public async Task<ImagePuzzleRound> CreateRoundAsync(int level, CancellationToken cancellationToken = default)
    {
        var parameters = ImagePuzzleLevelCatalog.Get(level);
        var seed = (int)(_random.NextDouble() * int.MaxValue);
        var photo = await _photos.PickAsync(cancellationToken).ConfigureAwait(false);
        var board = ImagePuzzleBoard.CreateShuffled(parameters.GridSize, parameters.RotatesPieces, seed);
        return new ImagePuzzleRound(parameters, seed, photo, board);
    }

    /// <inheritdoc />
    public ImagePuzzleRound Restore(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.QuizType != QuizType.ImagePuzzle
            || session.DifficultyLevel < 1
            || session.DifficultyLevel > ImagePuzzleLevelCatalog.MaxLevel)
        {
            throw new FormatException("The kept game is no picture puzzle of a known level.");
        }

        var parameters = ImagePuzzleLevelCatalog.Get(session.DifficultyLevel);
        var board = ImagePuzzleBoard.Restore(parameters.GridSize, parameters.RotatesPieces, session.BoardState, session.Moves);

        // Games kept with a contact photo (before 1.11.1) continue with a built-in photo, as contact photos are too small.
        var photo = string.IsNullOrWhiteSpace(session.PhotoSource) || session.PhotoKind == PuzzlePhotoKind.ContactPhoto
            ? GameArt.PickBuiltInPhoto(session.Seed / (double)int.MaxValue)
            : new PuzzlePhoto(session.PhotoSource, session.PhotoKind, session.PhotoCaption);
        return new ImagePuzzleRound(parameters, session.Seed, photo, board);
    }
}
