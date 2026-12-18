using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One concrete picture puzzle created by the <see cref="IImagePuzzleEngine"/>: the fixed level parameters, the seed the
/// board was shuffled with, the photo and the board itself.
/// </summary>
/// <param name="Level">The level parameters.</param>
/// <param name="Seed">The seed of the shuffle.</param>
/// <param name="Photo">The photo cut into pieces.</param>
/// <param name="Board">The board with the current piece positions.</param>
public sealed record ImagePuzzleRound(ImagePuzzleLevel Level, int Seed, PuzzlePhoto Photo, ImagePuzzleBoard Board)
{
    /// <summary>Gets the quiz type of every picture puzzle round.</summary>
    public static QuizType QuizType => QuizType.ImagePuzzle;

    /// <summary>Creates the stored game of this round, so it can be continued later.</summary>
    /// <param name="id">The id of the kept game.</param>
    /// <param name="player">Who plays.</param>
    /// <param name="elapsed">The playing time so far.</param>
    /// <param name="startedAtUtc">When the round was started, in UTC.</param>
    /// <param name="savedAtUtc">The moment of saving, in UTC.</param>
    public GameSession ToSession(Guid id, PlayerKind player, TimeSpan elapsed, DateTime startedAtUtc, DateTime savedAtUtc) => new()
    {
        Id = id,
        QuizType = QuizType,
        Player = player,
        DifficultyLevel = Level.Level,
        Seed = Seed,
        PhotoSource = Photo.Source,
        PhotoKind = Photo.Kind,
        PhotoCaption = Photo.Caption,
        BoardState = Board.SaveState(),
        Moves = Board.Moves,
        ElapsedSeconds = Math.Max(0, elapsed.TotalSeconds),
        StartedAtUtc = startedAtUtc,
        UpdatedAtUtc = savedAtUtc
    };
}
