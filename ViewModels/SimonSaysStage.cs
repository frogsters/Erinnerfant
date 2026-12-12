namespace Erinnerfant.ViewModels;

/// <summary>
/// The steps of one "Klangfolge" visit.
/// </summary>
public enum SimonSaysStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing is shown and read aloud.</summary>
    Briefing,

    /// <summary>The app plays the sequence, lighting up each pad with its tone.</summary>
    Listening,

    /// <summary>The player taps the sequence back.</summary>
    Repeating,

    /// <summary>The calm feedback on the last sequence is shown before the next one or the replay.</summary>
    Feedback,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
