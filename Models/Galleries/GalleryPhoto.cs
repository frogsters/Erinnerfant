using SQLite;

namespace Erinnerfant.Models.Galleries;

/// <summary>
/// One photo inside a curated <see cref="PhotoGallery"/> with an optional personal description (issue #128).
/// </summary>
public class GalleryPhoto
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the identifier of the gallery this photo belongs to.</summary>
    [Indexed]
    public Guid GalleryId { get; set; }

    /// <summary>Gets or sets the file name of the durable local copy inside the gallery storage directory.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Gets or sets the optional personal description shown and optionally read aloud with the photo.</summary>
    public string Caption { get; set; } = string.Empty;

    /// <summary>Gets or sets the zero-based display order within the gallery.</summary>
    public int SortOrder { get; set; }

    /// <summary>Gets or sets when the photo was added to the gallery, in UTC.</summary>
    public DateTime AddedAtUtc { get; set; }
}
