namespace Erinnerfant.ViewModels;

/// <summary>Steps of a help request on the start page.</summary>
public enum EmergencyHelpState
{
    /// <summary>The help button is shown.</summary>
    Idle,

    /// <summary>The undo window runs; the request can still be cancelled.</summary>
    Countdown,

    /// <summary>The position is determined and the request is sent.</summary>
    Sending,

    /// <summary>The request went out; the confirmation is shown.</summary>
    Done
}
