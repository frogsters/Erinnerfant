using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Photos;

/// <summary>
/// Requests <c>READ_MEDIA_IMAGES</c> (Android 13 and later) or <c>READ_EXTERNAL_STORAGE</c> through the MAUI permission API.
/// </summary>
public sealed class AndroidGalleryPermissionService : IGalleryPermissionService
{
    private readonly IDeviceGalleryPhotoReader _reader;
    private readonly ILogger<AndroidGalleryPermissionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidGalleryPermissionService"/> class.
    /// </summary>
    public AndroidGalleryPermissionService(IDeviceGalleryPhotoReader reader, ILogger<AndroidGalleryPermissionService> logger)
    {
        _reader = reader;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool HasAccess => _reader.HasAccess;

    /// <inheritdoc />
    public async Task<bool> RequestAccessAsync()
    {
        try
        {
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<GalleryReadPermission>);
            _logger.LogInformation("Gallery permission: {Status}", status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the gallery permission failed");
        }

        return _reader.HasAccess;
    }

    /// <summary>The gallery read permission of the running Android version.</summary>
    private sealed class GalleryReadPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            [(AndroidDeviceGalleryPhotoReader.ReadPermission, true)];
    }
}
