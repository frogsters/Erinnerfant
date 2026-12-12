namespace Erinnerfant.Services.Proactive;

/// <summary>A small activity a gentle impulse invites to (issue #37).</summary>
public enum EngagementActivity
{
    /// <summary>Continue the game left in the middle.</summary>
    ContinueGame,

    /// <summary>Look at a list with open entries.</summary>
    OpenList,

    /// <summary>Play a short memory game.</summary>
    PlayGame,

    /// <summary>Call someone dear.</summary>
    CallSomeone,

    /// <summary>Take a short walk.</summary>
    Walk
}

/// <summary>The daily check-in windows (issue #37).</summary>
public enum CheckInSlot
{
    /// <summary>Late morning.</summary>
    Morning,

    /// <summary>Afternoon.</summary>
    Afternoon,

    /// <summary>Early evening.</summary>
    EarlyEvening
}

/// <summary>One daily window in which a check-in may be delivered.</summary>
/// <param name="Slot">The slot.</param>
/// <param name="Start">The first local time of the window.</param>
/// <param name="End">The first local time after the window.</param>
public sealed record CheckInWindow(CheckInSlot Slot, TimeOnly Start, TimeOnly End)
{
    /// <summary>Gets a value indicating whether <paramref name="localTime"/> lies in the window.</summary>
    public bool Contains(TimeOnly localTime) => localTime >= Start && localTime < End;
}

/// <summary>What is waiting for the senior right now, read for the impulses.</summary>
/// <param name="GamesAvailable">Whether the games feature is on.</param>
/// <param name="HasOpenGame">Whether a game was left in the middle.</param>
/// <param name="OpenListTitle">The title of the newest list with open entries, or <c>null</c>.</param>
public sealed record EngagementSnapshot(bool GamesAvailable, bool HasOpenGame, string? OpenListTitle)
{
    /// <summary>Gets a snapshot with nothing waiting.</summary>
    public static EngagementSnapshot Empty { get; } = new(false, false, null);
}

/// <summary>An invitation to a small activity, e.g. in the elephant header or a check-in.</summary>
/// <param name="Activity">The activity.</param>
/// <param name="Text">The friendly German suggestion.</param>
/// <param name="Route">The top-level route that starts the activity, or <c>null</c> when there is nothing to open.</param>
public sealed record EngagementInvitation(EngagementActivity Activity, string Text, string? Route);

/// <summary>The greeting of the start page after a longer pause.</summary>
/// <param name="Invitation">The suggested activity.</param>
/// <param name="Speak">Whether the suggestion is also read aloud after the chime.</param>
/// <param name="SpokenText">The text read aloud.</param>
public sealed record AppOpenGreetingCue(EngagementInvitation Invitation, bool Speak, string SpokenText);
