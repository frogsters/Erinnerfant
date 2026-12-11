namespace Erinnerfant.ViewModels;

/// <summary>
/// The steps of one "Finde Hugo" visit.
/// </summary>
public enum FindHugoStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing is shown.</summary>
    Briefing,

    /// <summary>The cards lie face up to be memorized.</summary>
    Memorizing,

    /// <summary>The cards lie face down and the person is searched.</summary>
    Searching,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
