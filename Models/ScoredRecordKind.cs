namespace Erinnerfant.Models;

/// <summary>
/// Kinds of stored records the admin can exclude from scoring and proactive evaluation (soft exclude, issues #22 and
/// #26); each kind names the table of its record.
/// </summary>
public enum ScoredRecordKind
{
    /// <summary>A logged <see cref="Event"/>, e.g. a diary entry or a call note.</summary>
    Event,

    /// <summary>A <see cref="CallRecord"/>.</summary>
    Call,

    /// <summary>A <see cref="PlaceVisit"/>; for a trip with the vehicle, its <see cref="DriveTrip"/> follows the visit.</summary>
    PlaceVisit,

    /// <summary>A <see cref="DriveTrip"/>.</summary>
    DriveTrip
}
