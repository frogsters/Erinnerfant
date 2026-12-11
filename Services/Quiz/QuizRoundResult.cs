using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The result of one finished or timed-out round, handed from a game to the <see cref="IScoringEngine"/> (issue #26).
/// </summary>
/// <param name="QuizType">The game.</param>
/// <param name="Player">Who played; guest rounds are never stored.</param>
/// <param name="DifficultyLevel">The level of the round.</param>
/// <param name="Score">The calculated score of the round.</param>
/// <param name="Duration">The playing time without breaks.</param>
/// <param name="Moves">The moves or answers the round took.</param>
/// <param name="IsCompleted">Whether the round was finished rather than ended by its time limit.</param>
public sealed record QuizRoundResult(
    QuizType QuizType,
    PlayerKind Player,
    int DifficultyLevel,
    QuizRoundScore Score,
    TimeSpan Duration,
    int Moves,
    bool IsCompleted);

/// <summary>
/// What the <see cref="IScoringEngine"/> made of a round.
/// </summary>
/// <param name="ScoreValue">The score from 0 to 100, shown to every player.</param>
/// <param name="IsRecorded">Whether a score entry was written, i.e. the main user played.</param>
/// <param name="IsNewPersonalBest">Whether the round set a new personal best.</param>
/// <param name="PersonalBest">The main user's personal best after the round, or <c>null</c>.</param>
public sealed record QuizRoundOutcome(double ScoreValue, bool IsRecorded, bool IsNewPersonalBest, QuizHighScore? PersonalBest);

/// <summary>
/// A game the player ended early, handed to the <see cref="IScoringEngine"/> (issue #26).
/// </summary>
/// <param name="QuizType">The game.</param>
/// <param name="Player">Who played; only the main user's aborts are tracked.</param>
/// <param name="DifficultyLevel">The level of the ended game.</param>
/// <param name="Trigger">What ended the game.</param>
/// <param name="Reason">The reason the player chose, or <c>null</c> for a plain abort.</param>
public sealed record QuizAbort(QuizType QuizType, PlayerKind Player, int DifficultyLevel, GameAbortTrigger Trigger, AbortReason? Reason);
