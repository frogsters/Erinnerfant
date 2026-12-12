namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// What the Today card of the start page (issue #53) knows about the current day; it decides which invitation and
/// which button the card shows.
/// </summary>
public enum TodayCardState
{
    /// <summary>Nothing is recorded today, neither an appointment, a call, a place nor a note.</summary>
    Empty,

    /// <summary>Today has entries such as appointments or calls, but no personal note yet.</summary>
    NoNote,

    /// <summary>The user already wrote or spoke at least one personal note today.</summary>
    HasNote
}
