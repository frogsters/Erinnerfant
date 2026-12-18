using SQLite;

namespace Erinnerfant.Models.Galleries;

/// <summary>
/// Tracks how often and when a curated gallery photo was consciously viewed in the gallery viewer;
/// feeds the picture riddle (issues #138, #141).
/// </summary>
public class PhotoViewRecord
{
    /// <summary>Gets or sets the identifier of the gallery photo.</summary>
    [PrimaryKey]
    public Guid PhotoId { get; set; }

    /// <summary>Gets or sets how many counted gallery views the photo has reached.</summary>
    public int ViewCount { get; set; }

    /// <summary>Gets or sets when the photo was first counted as viewed, in UTC.</summary>
    public DateTime? FirstViewedAtUtc { get; set; }

    /// <summary>Gets or sets when the photo was last counted as viewed, in UTC.</summary>
    public DateTime? LastViewedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user answered "Kenne ich nicht" in the picture riddle;
    /// excluded photos are never asked about again until a caregiver re-enables them.
    /// </summary>
    public bool IsExcludedFromRiddle { get; set; }
}
