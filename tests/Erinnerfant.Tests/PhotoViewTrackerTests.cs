using Erinnerfant.Data;
using Erinnerfant.Services.Galleries;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class PhotoViewTrackerTests
{
    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => Current;
    }

    [Fact]
    public async Task RecordGalleryView_Enforces3SecondMinimumAnd10MinuteDebounce()
    {
        await using var db = new TestDatabase();
        var repo = new PhotoViewRepository(db.Provider);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
        var tracker = new PhotoViewTracker(repo, clock, NullLogger<PhotoViewTracker>.Instance);
        var photoId = Guid.NewGuid();

        // Under 3 seconds does not count.
        Assert.False(await tracker.RecordGalleryViewAsync(photoId, TimeSpan.FromSeconds(2.9)));
        Assert.Null(await repo.GetAsync(photoId));

        // 3 seconds counts as view #1.
        Assert.True(await tracker.RecordGalleryViewAsync(photoId, TimeSpan.FromSeconds(3)));
        var rec = await repo.GetAsync(photoId);
        Assert.NotNull(rec);
        Assert.Equal(1, rec.ViewCount);

        // Within 10 minutes is debounced.
        clock.Current = clock.Current.AddMinutes(5);
        Assert.False(await tracker.RecordGalleryViewAsync(photoId, TimeSpan.FromSeconds(5)));
        Assert.Equal(1, (await repo.GetAsync(photoId))!.ViewCount);

        // After 10 minutes counts as view #2, then view #3.
        clock.Current = clock.Current.AddMinutes(6);
        Assert.True(await tracker.RecordGalleryViewAsync(photoId, TimeSpan.FromSeconds(3)));
        clock.Current = clock.Current.AddMinutes(11);
        Assert.True(await tracker.RecordGalleryViewAsync(photoId, TimeSpan.FromSeconds(4)));

        var final = await repo.GetAsync(photoId);
        Assert.Equal(3, final!.ViewCount);
        Assert.False(final.IsExcludedFromRiddle);

        // Exclude and re-include.
        await tracker.ExcludeFromRiddleAsync(photoId);
        Assert.True((await repo.GetAsync(photoId))!.IsExcludedFromRiddle);
        await tracker.IncludeInRiddleAsync(photoId);
        Assert.False((await repo.GetAsync(photoId))!.IsExcludedFromRiddle);
    }
}
