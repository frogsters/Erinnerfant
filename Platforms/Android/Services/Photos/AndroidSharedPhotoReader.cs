using Android.Content;
using Android.Provider;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Photos;

/// <summary>
/// Reads the images of an Android share intent (ACTION_SEND, ACTION_SEND_MULTIPLE) as picked photos (issue #105).
/// The sending app grants temporary read access to its content URIs, so no storage permission is needed. The images
/// are copied into the cache right away, because that grant ends when the receiving task ends.
/// </summary>
public sealed class AndroidSharedPhotoReader
{
    /// <summary>The most shared photos taken from one intent.</summary>
    public const int MaxSharedPhotos = 50;

    private const string CacheFolderName = "shared-photos";

    private readonly ILogger<AndroidSharedPhotoReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidSharedPhotoReader"/> class.
    /// </summary>
    public AndroidSharedPhotoReader(ILogger<AndroidSharedPhotoReader> logger)
    {
        _logger = logger;
    }

    /// <summary>Gets whether <paramref name="intent"/> shares images with the app.</summary>
    public static bool IsShareIntent(Intent? intent) =>
        intent?.Action is Intent.ActionSend or Intent.ActionSendMultiple
        && intent.Type?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Copies the shared images of <paramref name="intent"/> into the cache; unreadable ones are left out.</summary>
    public async Task<IReadOnlyList<PickedPhotoFile>> ReadAsync(Intent intent)
    {
        var resolver = global::Android.App.Application.Context.ContentResolver;
        if (resolver is null)
        {
            return [];
        }

        var files = new List<PickedPhotoFile>();
        foreach (var uri in GetUris(intent).Take(MaxSharedPhotos))
        {
            try
            {
                var mimeType = resolver.GetType(uri) ?? intent.Type;
                var fileName = ReadDisplayName(resolver, uri) ?? "shared";
                if (!Path.HasExtension(fileName))
                {
                    fileName += ExtensionFor(mimeType);
                }

                var copy = await CopyToCacheAsync(resolver, uri, Path.GetExtension(fileName)).ConfigureAwait(false);
                files.Add(new PickedPhotoFile(fileName, _ => Task.FromResult<Stream>(File.OpenRead(copy))));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reading a shared photo failed");
            }
        }

        return files;
    }

    private static List<AndroidUri> GetUris(Intent intent)
    {
        var uris = new List<AndroidUri>();
        if (intent.Action == Intent.ActionSend)
        {
            var single = OperatingSystem.IsAndroidVersionAtLeast(33)
                ? intent.GetParcelableExtra(Intent.ExtraStream, Java.Lang.Class.FromType(typeof(AndroidUri)))
                : intent.GetParcelableExtra(Intent.ExtraStream);
            Add(uris, single);
            return uris;
        }

        var list = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? intent.GetParcelableArrayListExtra(Intent.ExtraStream, Java.Lang.Class.FromType(typeof(AndroidUri)))
            : intent.GetParcelableArrayListExtra(Intent.ExtraStream);
        if (list is not null)
        {
            foreach (var item in list)
            {
                Add(uris, item);
            }
        }

        return uris;
    }

    private static void Add(List<AndroidUri> uris, object? item)
    {
        if (item is AndroidUri uri)
        {
            uris.Add(uri);
        }
        else if (item is Java.Lang.Object obj && Java.Lang.Object.GetObject<AndroidUri>(obj.Handle, global::Android.Runtime.JniHandleOwnership.DoNotTransfer) is { } cast)
        {
            uris.Add(cast);
        }
    }

    private string? ReadDisplayName(ContentResolver resolver, AndroidUri uri)
    {
        if (uri.Scheme != ContentResolver.SchemeContent)
        {
            return uri.LastPathSegment;
        }

        try
        {
            using var cursor = resolver.Query(uri, [IOpenableColumns.DisplayName], null, null, null);
            if (cursor is not null && cursor.MoveToFirst())
            {
                var index = cursor.GetColumnIndex(IOpenableColumns.DisplayName);
                return index >= 0 ? cursor.GetString(index) : null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Reading the name of a shared photo failed");
        }

        return null;
    }

    private static string ExtensionFor(string? mimeType) => mimeType?.ToLowerInvariant() switch
    {
        "image/png" => ".png",
        "image/webp" => ".webp",
        "image/heic" => ".heic",
        "image/heif" => ".heif",
        _ => ".jpg",
    };

    private static async Task<string> CopyToCacheAsync(ContentResolver resolver, AndroidUri uri, string extension)
    {
        var folder = Path.Combine(FileSystem.CacheDirectory, CacheFolderName);
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, Guid.NewGuid().ToString("N") + extension.ToLowerInvariant());
        await Task.Run(async () =>
        {
            await using var source = resolver.OpenInputStream(uri) ?? throw new IOException("The shared photo could not be opened.");
            await using var copy = File.Create(target);
            await source.CopyToAsync(copy).ConfigureAwait(false);
        }).ConfigureAwait(false);
        return target;
    }
}
