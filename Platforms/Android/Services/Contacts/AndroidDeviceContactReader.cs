using Android;
using Android.Content.PM;
using Android.Database;
using Android.Provider;
using AndroidX.Core.Content;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Contacts;

/// <summary>
/// Reads the Android address book through <see cref="ContactsContract"/>; requires <c>READ_CONTACTS</c>.
/// </summary>
/// <remarks>
/// The contact's lookup key serves as <see cref="DeviceContact.DeviceContactId"/>: unlike the row id it
/// survives the re-aggregation of contacts after an account sync.
/// </remarks>
public sealed class AndroidDeviceContactReader : IDeviceContactReader
{
    // Column names of ContactsContract; plain strings keep the projections independent of binding names.
    private const string IdColumn = "_id";
    private const string LookupKeyColumn = "lookup";
    private const string DisplayNameColumn = "display_name";
    private const string PhotoUriColumn = "photo_uri";
    private const string PhotoThumbUriColumn = "photo_thumb_uri";
    private const string ContactIdColumn = "contact_id";
    private const string DataColumn = "data1";
    private const string IsSuperPrimaryColumn = "is_super_primary";

    // The small thumbnail comes first: decoding the full-size photo for every tile is slow with many contacts (issue #146).
    private static readonly string[] ContactProjection = [IdColumn, LookupKeyColumn, DisplayNameColumn, PhotoUriColumn, PhotoThumbUriColumn];
    private static readonly string[] DataProjection = [ContactIdColumn, DataColumn, IsSuperPrimaryColumn];

    private readonly ILogger<AndroidDeviceContactReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceContactReader"/> class.
    /// </summary>
    public AndroidDeviceContactReader(ILogger<AndroidDeviceContactReader> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public bool HasAccess =>
        ContextCompat.CheckSelfPermission(AndroidApplication.Context, Manifest.Permission.ReadContacts) == Permission.Granted;

    /// <inheritdoc />
    public Task<IReadOnlyList<DeviceContact>> ReadContactsAsync(bool includeEmails = true, CancellationToken cancellationToken = default)
    {
        if (!HasAccess)
        {
            return Task.FromResult<IReadOnlyList<DeviceContact>>(Array.Empty<DeviceContact>());
        }

        return Task.Run(() => Query(includeEmails, cancellationToken), cancellationToken);
    }

    private IReadOnlyList<DeviceContact> Query(bool includeEmails, CancellationToken cancellationToken)
    {
        var resolver = AndroidApplication.Context.ContentResolver
            ?? throw new InvalidOperationException("No content resolver available.");

        var phones = ReadData(resolver, ContactsContract.CommonDataKinds.Phone.ContentUri!, cancellationToken);
        var emails = includeEmails
            ? ReadData(resolver, ContactsContract.CommonDataKinds.Email.ContentUri!, cancellationToken)
            : [];

        var contacts = new List<DeviceContact>();
        using var cursor = resolver.Query(ContactsContract.Contacts.ContentUri!, ContactProjection, null, null, null);
        while (cursor is not null && cursor.MoveToNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var id = cursor.GetLong(0);
            var lookupKey = GetString(cursor, 1);
            if (lookupKey is null)
            {
                continue;
            }

            contacts.Add(new DeviceContact(
                lookupKey,
                GetString(cursor, 2) ?? string.Empty,
                phones.TryGetValue(id, out var numbers) ? numbers.Select(n => n.Value).ToList() : [],
                emails.TryGetValue(id, out var addresses) ? addresses.OrderByDescending(a => a.IsPrimary).First().Value : null,
                GetString(cursor, 4) ?? GetString(cursor, 3)));
        }

        _logger.LogDebug("Read {Count} contacts from the address book", contacts.Count);
        return contacts;
    }

    /// <summary>Reads phone numbers or e-mail addresses grouped by contact id.</summary>
    private static Dictionary<long, List<(string Value, bool IsPrimary)>> ReadData(
        global::Android.Content.ContentResolver resolver,
        AndroidUri uri,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, List<(string Value, bool IsPrimary)>>();
        using var cursor = resolver.Query(uri, DataProjection, null, null, null);
        while (cursor is not null && cursor.MoveToNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (GetString(cursor, 1) is not { } value)
            {
                continue;
            }

            var contactId = cursor.GetLong(0);
            if (!result.TryGetValue(contactId, out var values))
            {
                values = [];
                result[contactId] = values;
            }

            values.Add((value, cursor.GetInt(2) != 0));
        }

        return result;
    }

    private static string? GetString(ICursor cursor, int column) =>
        cursor.IsNull(column) ? null : cursor.GetString(column);
}
