using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// A started game kept on the device, so leaving it for the start page does not lose it: the start page offers to
/// continue it (issue #27). Only one game per quiz type is kept; it is removed when finished or actively ended.
/// </summary>
public class GameSession
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the game.</summary>
    [Indexed]
    public QuizType QuizType { get; set; }

    /// <summary>Gets or sets who plays the game.</summary>
    public PlayerKind Player { get; set; }

    /// <summary>Gets or sets the difficulty level.</summary>
    public int DifficultyLevel { get; set; }

    /// <summary>Gets or sets the seed the round was shuffled with.</summary>
    public int Seed { get; set; }

    /// <summary>Gets or sets the path or URI of the puzzle photo.</summary>
    public string? PhotoSource { get; set; }

    /// <summary>Gets or sets the kind of the puzzle photo, see <see cref="PuzzlePhotoKind"/>.</summary>
    public PuzzlePhotoKind PhotoKind { get; set; }

    /// <summary>Gets or sets the optional personal description of a curated gallery photo (issue #128).</summary>
    public string? PhotoCaption { get; set; }

    /// <summary>Gets or sets the game-specific state, e.g. the piece positions of the puzzle board.</summary>
    public string BoardState { get; set; } = string.Empty;

    /// <summary>Gets or sets the number of moves so far.</summary>
    public int Moves { get; set; }

    /// <summary>Gets or sets the playing time so far, in seconds; time away from the game does not count.</summary>
    public double ElapsedSeconds { get; set; }

    /// <summary>Gets or sets when the game was started, in UTC.</summary>
    public DateTime StartedAtUtc { get; set; }

    /// <summary>Gets or sets when the game was last saved, in UTC.</summary>
    [Indexed]
    public DateTime UpdatedAtUtc { get; set; }
}
