using Erinnerfant.Models;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// Central write gateway to the local knowledge database (issue #139). Owning modules call it after saving or
/// deleting their source objects; failures are logged and never block the primary write.
/// </summary>
public interface IKnowledgeWriter
{
    /// <summary>Writes or removes the knowledge entry for a diary <see cref="Event"/> (12-month expiry).</summary>
    Task WriteEventAsync(Event evt, string? personName = null, CancellationToken cancellationToken = default);

    /// <summary>Writes or removes the knowledge entry for a <see cref="CallRecord"/> (12-month expiry).</summary>
    Task WriteCallAsync(CallRecord call, string? personName = null, CancellationToken cancellationToken = default);

    /// <summary>Writes the knowledge entry for a household <see cref="Person"/> (no expiry).</summary>
    Task WritePersonAsync(Person person, CancellationToken cancellationToken = default);

    /// <summary>Writes or removes the knowledge entry for a <see cref="PlaceVisit"/> (no expiry).</summary>
    Task WritePlaceVisitAsync(PlaceVisit visit, string? placeName, CancellationToken cancellationToken = default);

    /// <summary>Writes or removes the knowledge entry for a curated <see cref="GalleryPhoto"/> (no expiry).</summary>
    Task WriteGalleryPhotoAsync(
        PhotoGallery gallery,
        GalleryPhoto photo,
        IReadOnlyList<string>? personNames = null,
        IReadOnlyList<string>? placeNames = null,
        CancellationToken cancellationToken = default);

    /// <summary>Writes the knowledge entry for a <see cref="ProfileAnswerRecord"/> (no expiry).</summary>
    Task WriteProfileAnswerAsync(ProfileAnswerRecord record, string? questionText = null, CancellationToken cancellationToken = default);

    /// <summary>Removes the knowledge entry of a specific source object.</summary>
    Task RemoveAsync(KnowledgeSourceKind source, Guid sourceEntityId, CancellationToken cancellationToken = default);

    /// <summary>Removes all knowledge entries of an entire source module.</summary>
    Task RemoveSourceAsync(KnowledgeSourceKind source, CancellationToken cancellationToken = default);
}
