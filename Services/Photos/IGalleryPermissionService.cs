namespace Erinnerfant.Services.Photos;

/// <summary>
/// Asks for the optional runtime permission to read the device gallery: <c>READ_MEDIA_IMAGES</c> from Android 13,
/// <c>READ_EXTERNAL_STORAGE</c> before. Picking photos with the system photo picker never needs it.
/// </summary>
public interface IGalleryPermissionService
{
    /// <summary>Gets a value indicating whether the gallery may be read right now.</summary>
    bool HasAccess { get; }

    /// <summary>Requests read access to the gallery. Never throws; a refusal is reported through the return value.</summary>
    /// <returns><c>true</c> if the gallery may be read afterwards.</returns>
    Task<bool> RequestAccessAsync();
}
