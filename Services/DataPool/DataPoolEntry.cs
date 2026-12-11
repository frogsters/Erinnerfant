using Erinnerfant.Models;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// One read-only entry of the data pool: something that happened at a point in time, e.g. a logged event,
/// an appointment, a place visit or a call. The diary shows entries, quizzes will ask about them.
/// </summary>
public sealed record DataPoolEntry
{
    /// <summary>Gets the source the entry comes from.</summary>
    public required DataPoolSourceKind Kind { get; init; }

    /// <summary>Gets the id of the entity in its source, e.g. the <see cref="Event"/> or <see cref="CallRecord"/>.</summary>
    public required Guid SourceEntityId { get; init; }

    /// <summary>Gets the start in UTC; midnight of the local day for entries without <see cref="HasTimeOfDay"/>.</summary>
    public required DateTime TimestampUtc { get; init; }

    /// <summary>Gets the start in the user's time zone; midnight for entries without <see cref="HasTimeOfDay"/>.</summary>
    public required DateTime LocalTime { get; init; }

    /// <summary>Gets a value indicating whether the time of day is known; events of older app versions only know their day.</summary>
    public bool HasTimeOfDay { get; init; } = true;

    /// <summary>Gets the main text: the event or appointment title, the place name or the name of the caller.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the optional additional text: the location of an appointment or the note on a call.</summary>
    public string? Detail { get; init; }

    /// <summary>Gets how long it took, e.g. a stay, trip or conversation; <c>null</c> if unknown or momentary.</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>Gets the <see cref="SocialContact"/> the entry is about, or <c>null</c>.</summary>
    public Guid? RelatedContactId { get; init; }

    /// <summary>Gets the <see cref="Place"/> the entry is about, or <c>null</c>.</summary>
    public Guid? RelatedPlaceId { get; init; }

    /// <summary>Gets the <see cref="CallRecord"/> the entry is about, e.g. of a call note, or <c>null</c>.</summary>
    public Guid? RelatedCallId { get; init; }

    /// <summary>Gets how an event was captured; <c>null</c> for other kinds.</summary>
    public EventSource? EventSource { get; init; }

    /// <summary>Gets the direction of a call; <c>null</c> for other kinds.</summary>
    public CallDirection? CallDirection { get; init; }

    /// <summary>Gets the symbol of a visited place; <c>null</c> for other kinds.</summary>
    public PlaceIcon? PlaceIcon { get; init; }

    /// <summary>Gets a value indicating whether a place entry is a trip with the vehicle instead of a stay.</summary>
    public bool IsVehicleTrip { get; init; }

    /// <summary>
    /// Gets a value indicating whether the admin excluded the underlying record from scoring and proactive evaluation
    /// (soft exclude); the entry stays in the pool, e.g. for the diary and audit.
    /// </summary>
    public bool IsExcludedFromScoring { get; init; }

    /// <summary>
    /// Gets the kind of stored record behind the entry, which the admin can exclude from scoring, or <c>null</c> for
    /// entries without such a record, e.g. appointments of the device calendar.
    /// </summary>
    public ScoredRecordKind? RecordKind => Kind switch
    {
        DataPoolSourceKind.Event => ScoredRecordKind.Event,
        DataPoolSourceKind.Call => ScoredRecordKind.Call,
        DataPoolSourceKind.Place => ScoredRecordKind.PlaceVisit,
        _ => null
    };

    /// <summary>Gets the local calendar day of the entry.</summary>
    public DateOnly Day => DateOnly.FromDateTime(LocalTime);
}
