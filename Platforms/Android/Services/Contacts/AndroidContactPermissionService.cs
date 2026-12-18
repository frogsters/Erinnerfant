using Android;
using Android.Content.PM;
using AndroidX.Core.Content;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Contacts;

/// <summary>
/// Requests <c>READ_CONTACTS</c> and <c>WRITE_CONTACTS</c> through the MAUI permission API.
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
            ExternalSystemUi.Begin();
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.ContactsRead>);
            _logger.LogInformation("Contacts permission: {Status}", status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the contacts permission failed");
        }

        return _reader.HasAccess;
    }

    /// <inheritdoc />
    public async Task<bool> RequestWriteAccessAsync()
    {
        try
        {
            // Both belong to the contacts group, so Android asks only once.
            ExternalSystemUi.Begin();
            var read = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.ContactsRead>);
            var write = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.ContactsWrite>);
            _logger.LogInformation("Contacts permissions: read {Read}, write {Write}", read, write);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the permission to change contacts failed");
        }

        return _reader.HasAccess
            && ContextCompat.CheckSelfPermission(AndroidApplication.Context, Manifest.Permission.WriteContacts) == Permission.Granted;
    }
}
