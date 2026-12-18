using Erinnerfant.Data;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Services.Knowledge;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Galleries;

/// <summary>
/// Default <see cref="IPhotoGalleryService"/> backed by SQLite and app-local file storage (issue #128).
/// </summary>
public sealed class PhotoGalleryService : IPhotoGalleryService
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif"
    };

    private readonly IPhotoGalleryRepository _repository;
    private readonly IGalleryPhotoTagRepository? _tags;
    private readonly IKnowledgeWriter? _knowledge;
    private readonly IPhotoViewRepository? _photoViews;
    private readonly GalleryStorageOptions _storage;
    private readonly TimeProvider _time;
    private readonly ILogger<PhotoGalleryService> _logger;
    private readonly SemaphoreSlim _fileGate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoGalleryService"/> class.
    /// </summary>
    public PhotoGalleryService(
        IPhotoGalleryRepository repository,
        GalleryStorageOptions storage,
        TimeProvider time,
        ILogger<PhotoGalleryService> logger,
        IGalleryPhotoTagRepository? tags = null,
        IKnowledgeWriter? knowledge = null,
        IPhotoViewRepository? photoViews = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _repository = repository;
        _storage = storage;
        _time = time;
        _logger = logger;
        _tags = tags;
        _knowledge = knowledge;
        _photoViews = photoViews;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public async Task<IReadOnlyList<GallerySummary>> GetGalleriesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var galleries = await _repository.GetGalleriesAsync().ConfigureAwait(false);
        var photosByGallery = (await _repository.GetAllPhotosAsync().ConfigureAwait(false))
            .ToLookup(p => p.GalleryId);

        var summaries = new List<GallerySummary>(galleries.Count);
        foreach (var gallery in galleries)
        {
            var availablePhotos = photosByGallery[gallery.Id]
                .Select(p => (Photo: p, Path: ResolvePath(p.FileName)))
                .Where(x => File.Exists(x.Path))
                .ToList();

            string? coverPath = null;
            if (gallery.CoverPhotoId.HasValue)
            {
                coverPath = availablePhotos
                    .FirstOrDefault(x => x.Photo.Id == gallery.CoverPhotoId.Value)
                    .Path;
            }

            coverPath ??= availablePhotos.FirstOrDefault().Path;
            summaries.Add(new GallerySummary(gallery, availablePhotos.Count, coverPath));
        }

        return summaries;
    }

    /// <inheritdoc />
    public async Task<PhotoGallery?> GetGalleryAsync(Guid galleryId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _repository.GetGalleryAsync(galleryId).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GalleryPhotoItem>> GetPhotosAsync(Guid galleryId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var gallery = await _repository.GetGalleryAsync(galleryId).ConfigureAwait(false);
        if (gallery is null)
        {
            return [];
        }

        var photos = await _repository.GetPhotosAsync(galleryId).ConfigureAwait(false);
        return photos
            .Select(p => new GalleryPhotoItem(p, ResolvePath(p.FileName), gallery.Title))
            .Where(item => File.Exists(item.FilePath))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<PhotoGallery> CreateGalleryAsync(string title, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var trimmed = NormalizeTitle(title);
        var existing = await _repository.GetGalleriesAsync().ConfigureAwait(false);
        var nextOrder = existing.Count == 0 ? 0 : existing.Max(g => g.SortOrder) + 1;

        var gallery = new PhotoGallery
        {
            Id = Guid.NewGuid(),
            Title = trimmed,
            SortOrder = nextOrder,
            IsEnabledForGames = false,
            ShowInDashboardWidget = true,
            CreatedAtUtc = _time.GetUtcNow().UtcDateTime
        };

        await _repository.SaveGalleryAsync(gallery).ConfigureAwait(false);
        _logger.LogInformation("Created curated gallery '{Title}' ({GalleryId})", gallery.Title, gallery.Id);
        RaiseChanged();
        return gallery;
    }

    /// <inheritdoc />
    public async Task UpdateGalleryAsync(PhotoGallery gallery, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gallery);
        cancellationToken.ThrowIfCancellationRequested();
        gallery.Title = NormalizeTitle(gallery.Title);
        await _repository.SaveGalleryAsync(gallery).ConfigureAwait(false);
        await SyncGalleryKnowledgeAsync(gallery, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Updated curated gallery '{Title}' ({GalleryId}): games={Games}, widget={Widget}",
            gallery.Title,
            gallery.Id,
            gallery.IsEnabledForGames,
            gallery.ShowInDashboardWidget);
        RaiseChanged();
    }

    /// <inheritdoc />
    public async Task MoveGalleryAsync(Guid galleryId, int offset, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (offset == 0)
        {
            return;
        }

        var galleries = await _repository.GetGalleriesAsync().ConfigureAwait(false);
        var currentIndex = galleries.FindIndex(g => g.Id == galleryId);
        if (currentIndex < 0)
        {
            return;
        }

        var targetIndex = Math.Clamp(currentIndex + offset, 0, galleries.Count - 1);
        if (targetIndex == currentIndex)
        {
            return;
        }

        var item = galleries[currentIndex];
        galleries.RemoveAt(currentIndex);
        galleries.Insert(targetIndex, item);

        for (var i = 0; i < galleries.Count; i++)
        {
            galleries[i].SortOrder = i;
        }

        await _repository.SaveGalleriesAsync(galleries).ConfigureAwait(false);
        RaiseChanged();
    }

    /// <inheritdoc />
    public async Task DeleteGalleryAsync(Guid galleryId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var photos = await _repository.GetPhotosAsync(galleryId).ConfigureAwait(false);
        await _repository.DeleteGalleryAsync(galleryId).ConfigureAwait(false);
        foreach (var photo in photos)
        {
            if (_tags is not null)
            {
                await _tags.DeleteTagsForPhotoAsync(photo.Id, cancellationToken).ConfigureAwait(false);
            }

            if (_knowledge is not null)
            {
                await _knowledge.RemoveAsync(KnowledgeSourceKind.Galleries, photo.Id, cancellationToken).ConfigureAwait(false);
            }

            if (_photoViews is not null)
            {
                await _photoViews.DeleteAsync(photo.Id, cancellationToken).ConfigureAwait(false);
            }
        }

        await _fileGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (var photo in photos)
            {
                DeleteFileQuietly(ResolvePath(photo.FileName));
            }
        }
        finally
        {
            _fileGate.Release();
        }

        _logger.LogInformation("Deleted curated gallery {GalleryId} with {Count} photos", galleryId, photos.Count);
        RaiseChanged();
    }

    /// <inheritdoc />
    public async Task<GalleryPhotoImportResult> AddPhotosAsync(
        Guid galleryId,
        IReadOnlyList<PickedPhotoFile> files,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        cancellationToken.ThrowIfCancellationRequested();

        var gallery = await _repository.GetGalleryAsync(galleryId).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Gallery {galleryId} does not exist.");

        var existing = await _repository.GetPhotosAsync(galleryId).ConfigureAwait(false);
        var nextOrder = existing.Count == 0 ? 0 : existing.Max(p => p.SortOrder) + 1;

        var addedPhotos = new List<GalleryPhoto>();
        var addedItems = new List<GalleryPhotoItem>();
        var failed = 0;

        await _fileGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(_storage.Directory);
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var extension = Path.GetExtension(file.FileName);
                if (string.IsNullOrEmpty(extension) || !SupportedExtensions.Contains(extension))
                {
                    failed++;
                    continue;
                }

                var photoId = Guid.NewGuid();
                var fileName = $"{photoId:N}{extension.ToLowerInvariant()}";
                var targetPath = ResolvePath(fileName);
                if (!await CopyFileAsync(file, targetPath, cancellationToken).ConfigureAwait(false))
                {
                    failed++;
                    continue;
                }

                var photo = new GalleryPhoto
                {
                    Id = photoId,
                    GalleryId = galleryId,
                    FileName = fileName,
                    Caption = string.Empty,
                    SortOrder = nextOrder++,
                    AddedAtUtc = _time.GetUtcNow().UtcDateTime
                };
                addedPhotos.Add(photo);
                addedItems.Add(new GalleryPhotoItem(photo, targetPath, gallery.Title));
            }
        }
        finally
        {
            _fileGate.Release();
        }

        if (addedPhotos.Count > 0)
        {
            await _repository.SavePhotosAsync(addedPhotos).ConfigureAwait(false);
            if (!gallery.CoverPhotoId.HasValue)
            {
                gallery.CoverPhotoId = addedPhotos[0].Id;
                await _repository.SaveGalleryAsync(gallery).ConfigureAwait(false);
            }

            foreach (var photo in addedPhotos)
            {
                await SyncPhotoKnowledgeAsync(gallery, photo, cancellationToken).ConfigureAwait(false);
            }

            RaiseChanged();
        }

        _logger.LogInformation("Gallery {GalleryId} import: {Added} added, {Failed} failed", galleryId, addedPhotos.Count, failed);
        return new GalleryPhotoImportResult(addedItems, failed);
    }

    /// <inheritdoc />
    public async Task UpdatePhotoCaptionAsync(Guid photoId, string? caption, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var photo = await _repository.GetPhotoAsync(photoId).ConfigureAwait(false);
        if (photo is null)
        {
            return;
        }

        photo.Caption = (caption ?? string.Empty).Trim();
        await _repository.SavePhotoAsync(photo).ConfigureAwait(false);
        var gallery = await _repository.GetGalleryAsync(photo.GalleryId).ConfigureAwait(false);
        if (gallery is not null)
        {
            await SyncPhotoKnowledgeAsync(gallery, photo, cancellationToken).ConfigureAwait(false);
        }

        RaiseChanged();
    }

    /// <inheritdoc />
    public async Task SetCoverPhotoAsync(Guid galleryId, Guid photoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var gallery = await _repository.GetGalleryAsync(galleryId).ConfigureAwait(false);
        if (gallery is null)
        {
            return;
        }

        var photo = await _repository.GetPhotoAsync(photoId).ConfigureAwait(false);
        if (photo is null || photo.GalleryId != galleryId)
        {
            return;
        }

        gallery.CoverPhotoId = photoId;
        await _repository.SaveGalleryAsync(gallery).ConfigureAwait(false);
        RaiseChanged();
    }

    /// <inheritdoc />
    public async Task MovePhotoAsync(Guid galleryId, Guid photoId, int offset, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (offset == 0)
        {
            return;
        }

        var photos = await _repository.GetPhotosAsync(galleryId).ConfigureAwait(false);
        var currentIndex = photos.FindIndex(p => p.Id == photoId);
        if (currentIndex < 0)
        {
            return;
        }

        var targetIndex = Math.Clamp(currentIndex + offset, 0, photos.Count - 1);
        if (targetIndex == currentIndex)
        {
            return;
        }

        var item = photos[currentIndex];
        photos.RemoveAt(currentIndex);
        photos.Insert(targetIndex, item);

        for (var i = 0; i < photos.Count; i++)
        {
            photos[i].SortOrder = i;
        }

        await _repository.SavePhotosAsync(photos).ConfigureAwait(false);
        RaiseChanged();
    }

    /// <inheritdoc />
    public async Task DeletePhotoAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var photo = await _repository.GetPhotoAsync(photoId).ConfigureAwait(false);
        if (photo is null)
        {
            return;
        }

        await _repository.DeletePhotoAsync(photoId).ConfigureAwait(false);
        if (_tags is not null)
        {
            await _tags.DeleteTagsForPhotoAsync(photoId, cancellationToken).ConfigureAwait(false);
        }

        if (_knowledge is not null)
        {
            await _knowledge.RemoveAsync(KnowledgeSourceKind.Galleries, photoId, cancellationToken).ConfigureAwait(false);
        }

        if (_photoViews is not null)
        {
            await _photoViews.DeleteAsync(photoId, cancellationToken).ConfigureAwait(false);
        }

        await _fileGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            DeleteFileQuietly(ResolvePath(photo.FileName));
        }
        finally
        {
            _fileGate.Release();
        }

        var gallery = await _repository.GetGalleryAsync(photo.GalleryId).ConfigureAwait(false);
        if (gallery is not null && gallery.CoverPhotoId == photoId)
        {
            var remaining = await _repository.GetPhotosAsync(gallery.Id).ConfigureAwait(false);
            gallery.CoverPhotoId = remaining.FirstOrDefault()?.Id;
            await _repository.SaveGalleryAsync(gallery).ConfigureAwait(false);
        }

        RaiseChanged();
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<GalleryPhotoItem>> GetGamePhotosAsync(CancellationToken cancellationToken = default) =>
        GetFilteredPhotosAsync(g => g.IsEnabledForGames, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<GalleryPhotoItem>> GetDashboardWidgetPhotosAsync(CancellationToken cancellationToken = default) =>
        GetFilteredPhotosAsync(g => g.ShowInDashboardWidget, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<GalleryPhotoTag>> GetPhotoTagsAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        if (_tags is null)
        {
            return [];
        }

        return await _tags.GetTagsForPhotoAsync(photoId, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GalleryPhotoTag>> GetAllPhotoTagsAsync(CancellationToken cancellationToken = default)
    {
        if (_tags is null)
        {
            return [];
        }

        return await _tags.GetAllTagsAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<GalleryPhotoTag?> AddPhotoTagAsync(
        Guid photoId,
        GalleryPhotoTagKind kind,
        string label,
        Guid? referenceId = null,
        CancellationToken cancellationToken = default)
    {
        if (_tags is null || string.IsNullOrWhiteSpace(label))
        {
            return null;
        }

        var photo = await _repository.GetPhotoAsync(photoId).ConfigureAwait(false);
        if (photo is null)
        {
            return null;
        }

        var tag = await _tags.AddTagAsync(new GalleryPhotoTag
        {
            Id = Guid.NewGuid(),
            PhotoId = photoId,
            Kind = kind,
            ReferenceId = referenceId,
            Label = label.Trim(),
            CreatedAtUtc = _time.GetUtcNow().UtcDateTime
        }, cancellationToken).ConfigureAwait(false);

        var gallery = await _repository.GetGalleryAsync(photo.GalleryId).ConfigureAwait(false);
        if (gallery is not null)
        {
            await SyncPhotoKnowledgeAsync(gallery, photo, cancellationToken).ConfigureAwait(false);
        }

        RaiseChanged();
        return tag;
    }

    /// <inheritdoc />
    public async Task RemovePhotoTagAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        if (_tags is null)
        {
            return;
        }

        var existing = await _tags.GetTagAsync(tagId, cancellationToken).ConfigureAwait(false);
        await _tags.DeleteTagAsync(tagId, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            var photo = await _repository.GetPhotoAsync(existing.PhotoId).ConfigureAwait(false);
            var gallery = photo is null ? null : await _repository.GetGalleryAsync(photo.GalleryId).ConfigureAwait(false);
            if (photo is not null && gallery is not null)
            {
                await SyncPhotoKnowledgeAsync(gallery, photo, cancellationToken).ConfigureAwait(false);
            }
        }

        RaiseChanged();
    }

    private async Task SyncGalleryKnowledgeAsync(PhotoGallery gallery, CancellationToken cancellationToken)
    {
        if (_knowledge is null)
        {
            return;
        }

        var photos = await _repository.GetPhotosAsync(gallery.Id).ConfigureAwait(false);
        foreach (var photo in photos)
        {
            await SyncPhotoKnowledgeAsync(gallery, photo, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task SyncPhotoKnowledgeAsync(PhotoGallery gallery, GalleryPhoto photo, CancellationToken cancellationToken)
    {
        if (_knowledge is null)
        {
            return;
        }

        var tags = _tags is null
            ? []
            : await _tags.GetTagsForPhotoAsync(photo.Id, cancellationToken).ConfigureAwait(false);
        var personNames = tags.Where(t => t.Kind == GalleryPhotoTagKind.Person).Select(t => t.Label).ToList();
        var placeNames = tags.Where(t => t.Kind == GalleryPhotoTagKind.Place).Select(t => t.Label).ToList();
        await _knowledge.WriteGalleryPhotoAsync(gallery, photo, personNames, placeNames, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<GalleryPhotoItem>> GetFilteredPhotosAsync(
        Func<PhotoGallery, bool> predicate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var galleries = (await _repository.GetGalleriesAsync().ConfigureAwait(false))
            .Where(predicate)
            .ToDictionary(g => g.Id, g => g);

        if (galleries.Count == 0)
        {
            return [];
        }

        var allPhotos = await _repository.GetAllPhotosAsync().ConfigureAwait(false);
        var result = new List<GalleryPhotoItem>();
        foreach (var photo in allPhotos)
        {
            if (!galleries.TryGetValue(photo.GalleryId, out var gallery))
            {
                continue;
            }

            var path = ResolvePath(photo.FileName);
            if (!File.Exists(path))
            {
                continue;
            }

            result.Add(new GalleryPhotoItem(photo, path, gallery.Title));
        }

        return result;
    }

    private string ResolvePath(string fileName) => Path.Combine(_storage.Directory, fileName);

    private static string NormalizeTitle(string title)
    {
        var trimmed = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new ArgumentException("Gallery title must not be empty.", nameof(title));
        }

        return trimmed;
    }

    private async Task<bool> CopyFileAsync(PickedPhotoFile file, string targetPath, CancellationToken cancellationToken)
    {
        try
        {
            await using (var source = await file.OpenAsync(cancellationToken).ConfigureAwait(false))
            await using (var copy = File.Create(targetPath))
            {
                await source.CopyToAsync(copy, cancellationToken).ConfigureAwait(false);
            }

            File.SetLastWriteTimeUtc(targetPath, _time.GetUtcNow().UtcDateTime);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Copying a picked gallery photo to {TargetPath} failed", targetPath);
            DeleteFileQuietly(targetPath);
            return false;
        }
    }

    private void DeleteFileQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Deleting gallery photo file {Path} failed", path);
        }
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
