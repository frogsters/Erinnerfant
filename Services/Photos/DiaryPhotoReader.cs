using Erinnerfant.Services.Diary;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// Default <see cref="IDiaryPhotoReader"/> over the own photos picked into the app; screenshots are already left out.
/// </summary>
public sealed class DiaryPhotoReader : IDiaryPhotoReader
{
    private readonly IPickedPhotoStore _picked;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DiaryPhotoReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryPhotoReader"/> class.
    /// </summary>
    public DiaryPhotoReader(IPickedPhotoStore picked, TimeProvider timeProvider, ILogger<DiaryPhotoReader> logger)
    {
        _picked = picked;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DiaryPhoto>> GetPhotosAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PhotoCandidate> candidates;
        try
        {
            candidates = await _picked.GetAllAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the picked photos for the diary failed");
            candidates = [];
        }

        var zone = _timeProvider.LocalTimeZone;
        return candidates
            .Select(c => new DiaryPhoto(c.Source, TimeZoneInfo.ConvertTime(c.AddedAt, zone).DateTime))
            .Where(p => p.Day >= firstDay && p.Day <= lastDay)
            .DistinctBy(p => p.Source, StringComparer.Ordinal)
            .OrderBy(p => p.LocalTime)
            .ToList();
    }
}
