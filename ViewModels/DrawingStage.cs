namespace Erinnerfant.ViewModels;

/// <summary>
/// The steps of one "Malstunde" visit.
/// </summary>
public enum DrawingStage
{
    /// <summary>The page is being prepared.</summary>
    Loading,

    /// <summary>"Wer spielt?" is shown.</summary>
    ChoosingPlayer,

    /// <summary>The level briefing is shown and read aloud.</summary>
    Briefing,

    /// <summary>On memory levels the template is shown for a while before drawing.</summary>
    Memorizing,

    /// <summary>The player traces the template on the drawing area.</summary>
    Drawing,

    /// <summary>The drawing is handed in and its result shown.</summary>
    Finished
}
