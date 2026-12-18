using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Data;

/// <summary>
/// Local SQLite persistence for <see cref="PhotoViewRecord"/> (issue #141).
/// </summary>
public interface IPhotoViewRepository
{
    /// <summary>Gets the view record of <paramref name="photoId"/>, or <c>null</c> if never viewed.</summary>
    Task<PhotoViewRecord?> GetAsync(Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Gets all stored photo view records.</summary>
    Task<IReadOnlyList<PhotoViewRecord>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts or updates a view record.</summary>
    Task SaveAsync(PhotoViewRecord record, CancellationToken cancellationToken = default);

    /// <summary>Marks <paramref name="photoId"/> as excluded from (or re-included in) the picture riddle.</summary>
    Task SetExcludedFromRiddleAsync(Guid photoId, bool isExcluded, CancellationToken cancellationToken = default);

    /// <summary>Deletes the view record of <paramref name="photoId"/>.</summary>
    Task DeleteAsync(Guid photoId, CancellationToken cancellationToken = default);
}
