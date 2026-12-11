namespace Erinnerfant.Models.Photos;

/// <summary>Origin of a photo of the central photo pool (issue #34).</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored values never change meaning.</remarks>
public enum PoolPhotoKind
{
    /// <summary>An own photo: picked into the app or read from the device gallery.</summary>
    OwnPhoto = 0,

    /// <summary>The photo of a contact of the address book; it may be small.</summary>
    ContactPhoto = 1,

    /// <summary>A bundled high-resolution placeholder scene filling in for missing own photos.</summary>
    PlaceholderPhoto = 2,

    /// <summary>A bundled comic portrait of a fictional character filling in for missing contact photos.</summary>
    ComicPortrait = 3
}
