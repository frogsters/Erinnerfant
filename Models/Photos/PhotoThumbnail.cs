using SQLite;

namespace Erinnerfant.Models.Photos;

/// <summary>
/// A downscaled preview of an own photo, generated once in the background so diary tiles scroll instantly.
/// </summary>
public class PhotoThumbnail
{
    /// <summary>Gets or sets the file path or content URI of the original photo.</summary>
    [PrimaryKey]
    public string Source { get; set; } = string.Empty;

    /// <summary>Gets or sets the path of the generated JPEG file in the app cache.</summary>
    public string ThumbnailPath { get; set; } = string.Empty;

    /// <summary>Gets or sets when the preview was generated, in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }
}
