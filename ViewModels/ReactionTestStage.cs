namespace Erinnerfant.ViewModels;

/// <summary>
/// The steps of one "Blitzschnell" visit.
/// </summary>
public enum ReactionTestStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing is shown and read aloud.</summary>
    Briefing,

    /// <summary>The player waits for the red field; yellow flashes may appear.</summary>
    Waiting,

    /// <summary>The red field is shown and waits for a tap.</summary>
    Responding,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
