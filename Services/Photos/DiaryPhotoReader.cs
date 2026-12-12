using Erinnerfant.Services.Diary;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// Default <see cref="IDiaryPhotoReader"/> over the picked photos and the device gallery; screenshots are already left
/// out by both.
/// </summary>
public sealed class DiaryPhotoReader : IDiaryPhotoReader
{
    /// <summary>Most gallery photos read per request; a week of everyday photos fits easily.</summary>
    public const int MaxGalleryPhotos = 400;

    private readonly IPickedPhotoStore _picked;
    private readonly IDeviceGalleryPhotoReader _gallery;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DiaryPhotoReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryPhotoReader"/> class.
    /// </summary>
    public DiaryPhotoReader(IPickedPhotoStore picked, IDeviceGalleryPhotoReader gallery, TimeProvider timeProvider, ILogger<DiaryPhotoReader> logger)
    {
        _picked = picked;
        _gallery = gallery;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DiaryPhoto>> GetPhotosAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default)
    {
        var candidates = new List<PhotoCandidate>();
        candidates.AddRange(await ReadSafeAsync(() => _picked.GetAllAsync(cancellationToken), "picked").ConfigureAwait(false));
        if (_gallery.HasAccess)
        {
            candidates.AddRange(await ReadSafeAsync(() => _gallery.ReadNewestAsync(MaxGalleryPhotos, cancellationToken), "gallery").ConfigureAwait(false));
        }

        var zone = _timeProvider.LocalTimeZone;
        return candidates
            .Select(c => new DiaryPhoto(c.Source, TimeZoneInfo.ConvertTime(c.AddedAt, zone).DateTime))
            .Where(p => p.Day >= firstDay && p.Day <= lastDay)
            .DistinctBy(p => p.Source, StringComparer.Ordinal)
            .OrderBy(p => p.LocalTime)
            .ToList();
    }

    private async Task<IReadOnlyList<PhotoCandidate>> ReadSafeAsync(Func<Task<IReadOnlyList<PhotoCandidate>>> read, string origin)
    {
        try
        {
            return await read().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the {Origin} photos for the diary failed", origin);
            return [];
        }
    }
}
