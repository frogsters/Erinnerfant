using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services.Contacts;

/// <summary>
/// Requests <c>READ_CONTACTS</c> through the MAUI permission API.
/// </summary>
public sealed class AndroidContactPermissionService : IContactPermissionService
{
    private readonly IDeviceContactReader _reader;
    private readonly ILogger<AndroidContactPermissionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidContactPermissionService"/> class.
    /// </summary>
    public AndroidContactPermissionService(IDeviceContactReader reader, ILogger<AndroidContactPermissionService> logger)
    {
        _reader = reader;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> RequestAccessAsync()
    {
        try
        {
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.ContactsRead>);
            _logger.LogInformation("Contacts permission: {Status}", status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the contacts permission failed");
        }

        return _reader.HasAccess;
    }
}
