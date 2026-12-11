namespace Erinnerfant.Models;

/// <summary>Lifecycle state of a <see cref="Place"/>.</summary>
/// <remarks>Stored as an integer: new members are appended only.</remarks>
public enum PlaceStatus
{
    /// <summary>A confirmed place shown in the list of places.</summary>
    Active = 0,

    /// <summary>An automatically detected place waiting for the admin to keep or delete it.</summary>
    Suggested = 1,

    /// <summary>
    /// An automatically detected place the admin deleted. The row is kept, hidden, so the location is
    /// never suggested again.
    /// </summary>
    Dismissed = 2
}
