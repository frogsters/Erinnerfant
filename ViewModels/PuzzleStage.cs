namespace Erinnerfant.ViewModels;

/// <summary>
/// The steps of one picture puzzle visit.
/// </summary>
public enum PuzzleStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing is shown.</summary>
    Briefing,

    /// <summary>The board is played.</summary>
    Playing,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
