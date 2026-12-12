namespace Erinnerfant.ViewModels;

/// <summary>
/// The steps of one "Startampel" visit.
/// </summary>
public enum StroopStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing is shown and read aloud.</summary>
    Briefing,

    /// <summary>The starting lights go on one by one before the next color word.</summary>
    CountingDown,

    /// <summary>The color word is shown and waits for the ink color to be tapped.</summary>
    Responding,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
