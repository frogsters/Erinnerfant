using SQLite;

namespace Erinnerfant.Models.Galleries;

/// <summary>
/// A curated memory gallery maintained by caregivers (issue #128), e.g. for people, places, life stages or events.
/// </summary>
public class PhotoGallery
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the display title of the gallery.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the zero-based display order.</summary>
    public int SortOrder { get; set; }

    /// <summary>Gets or sets a value indicating whether photos of this gallery may be used in games such as the picture puzzle.</summary>
    public bool IsEnabledForGames { get; set; }

    /// <summary>Gets or sets a value indicating whether photos of this gallery may appear in the start page photo widget.</summary>
    public bool ShowInDashboardWidget { get; set; } = true;

    /// <summary>Gets or sets the optional identifier of the chosen cover photo.</summary>
    public Guid? CoverPhotoId { get; set; }

    /// <summary>Gets or sets when the gallery was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }
}
