namespace Erinnerfant.ViewModels;

/// <summary>The steps of one "Durchgerüttelt" visit.</summary>
public enum DiceQuizStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing with the mode of the level is shown.</summary>
    Briefing,

    /// <summary>The items are shown or played to be remembered.</summary>
    Memorizing,

    /// <summary>The intermediate questions are asked.</summary>
    Questions,

    /// <summary>The core question asks for the remembered items.</summary>
    Recall,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
