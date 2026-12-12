namespace Erinnerfant.ViewModels;

/// <summary>The steps of one "Erinnerungs-Quiz" visit (issue #49).</summary>
public enum RecallQuizStage
{
    /// <summary>The prompts are being prepared.</summary>
    Loading,

    /// <summary>The short briefing is shown and read aloud.</summary>
    Briefing,

    /// <summary>A prompt waits for an option to be tapped.</summary>
    Asking,

    /// <summary>The prompt was answered; the friendly feedback and "Weiter" are shown.</summary>
    Answered,

    /// <summary>The round is over and its result shown.</summary>
    Finished
}
