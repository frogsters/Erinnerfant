using Android.Content;
using Android.Content.PM;
using Android.Provider;
using AndroidX.Core.Content;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Photos;

/// <summary>
/// <see cref="IDeviceGalleryPhotoReader"/> reading the Android <c>MediaStore</c> sorted by <c>date_added</c>, newest
/// first, and leaving out screenshots while reading, so they never count against the limit.
/// </summary>
public sealed class AndroidDeviceGalleryPhotoReader : IDeviceGalleryPhotoReader
{
    private const string IdColumn = "_id";
    private const string DisplayNameColumn = "_display_name";
    private const string RelativePathColumn = "relative_path";
    private const string DateAddedColumn = "date_added";
    private const string WidthColumn = "width";
    private const string HeightColumn = "height";

    private readonly ILogger<AndroidDeviceGalleryPhotoReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceGalleryPhotoReader"/> class.
    /// </summary>
    public AndroidDeviceGalleryPhotoReader(ILogger<AndroidDeviceGalleryPhotoReader> logger)
    {
        _logger = logger;
    }

    /// <summary>Gets the runtime permission that allows reading the gallery on this Android version.</summary>
    internal static string ReadPermission =>
        OperatingSystem.IsAndroidVersionAtLeast(33) ? global::Android.Manifest.Permission.ReadMediaImages : global::Android.Manifest.Permission.ReadExternalStorage;

    /// <inheritdoc />
    public bool HasAccess =>
        ContextCompat.CheckSelfPermission(global::Android.App.Application.Context, ReadPermission) == Permission.Granted;

    /// <inheritdoc />
    public Task<IReadOnlyList<PhotoCandidate>> ReadNewestAsync(int? limit, CancellationToken cancellationToken = default) =>
        Task.Run(() => Read(limit, cancellationToken), cancellationToken);

    private IReadOnlyList<PhotoCandidate> Read(int? limit, CancellationToken cancellationToken)
    {
        var photos = new List<PhotoCandidate>();
        if (!HasAccess || limit is <= 0)
        {
            return photos;
        }

        try
        {
            var collection = MediaStore.Images.Media.ExternalContentUri;
            var resolver = global::Android.App.Application.Context.ContentResolver;
            if (collection is null || resolver is null)
            {
                return photos;
            }

            string[] projection = [IdColumn, DisplayNameColumn, RelativePathColumn, DateAddedColumn, WidthColumn, HeightColumn];
            using var cursor = resolver.Query(collection, projection, null, null, DateAddedColumn + " DESC");
            if (cursor is null)
            {
                return photos;
            }

            var id = cursor.GetColumnIndexOrThrow(IdColumn);
            var name = cursor.GetColumnIndexOrThrow(DisplayNameColumn);
            var folder = cursor.GetColumnIndexOrThrow(RelativePathColumn);
            var added = cursor.GetColumnIndexOrThrow(DateAddedColumn);
            var width = cursor.GetColumnIndexOrThrow(WidthColumn);
            var height = cursor.GetColumnIndexOrThrow(HeightColumn);
            while (cursor.MoveToNext() && (limit is not { } max || photos.Count < max))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var candidate = new PhotoCandidate(
                    ContentUris.WithAppendedId(collection, cursor.GetLong(id)).ToString()!,
                    cursor.GetString(name),
                    cursor.GetString(folder),
                    DateTimeOffset.FromUnixTimeSeconds(cursor.GetLong(added)),
                    cursor.GetInt(width),
                    cursor.GetInt(height));
                if (!ScreenshotFilter.IsScreenshot(candidate))
                {
                    photos.Add(candidate);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the device gallery failed");
        }

        return photos;
    }
}
