namespace Erinnerfant.Models.Quiz;

/// <summary>
/// What ended a game early; stored as a number, so existing values must never change. Leaving a game to the start page
/// is no abort: the game is kept and can be continued.
/// </summary>
public enum GameAbortTrigger
{
    /// <summary>The user actively ended the game.</summary>
    EndedByUser = 0,

    /// <summary>Another player took over in the middle of the game.</summary>
    ProfileSwitched = 1
}
