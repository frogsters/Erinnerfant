using SQLite;

namespace Erinnerfant.Models.Galleries;

/// <summary>
/// One person or place tag assigned by a caregiver to a curated <see cref="GalleryPhoto"/> (issue #140).
/// </summary>
public class GalleryPhotoTag
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the identifier of the tagged <see cref="GalleryPhoto"/>.</summary>
    [Indexed]
    public Guid PhotoId { get; set; }

    /// <summary>Gets or sets whether this tag names a person or a place.</summary>
    [Indexed]
    public GalleryPhotoTagKind Kind { get; set; }

    /// <summary>Gets or sets the optional id of an existing <see cref="Person"/>, <see cref="SocialContact"/> or <see cref="Place"/>.</summary>
    public Guid? ReferenceId { get; set; }

    /// <summary>Gets or sets the display label shown in caregiver UI and picture riddle options.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Gets or sets when the tag was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }
}
