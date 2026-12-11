namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Optional reason the main user chose when ending a game early (issue #26); stored as a number, so existing values must
/// never change. Without a reason the abort only counts.
/// </summary>
public enum AbortReason
{
    /// <summary>The game was too hard.</summary>
    TooHard = 1,

    /// <summary>The game took too long.</summary>
    TooLong = 2,

    /// <summary>The user did not feel like playing.</summary>
    NoMood = 3
}
