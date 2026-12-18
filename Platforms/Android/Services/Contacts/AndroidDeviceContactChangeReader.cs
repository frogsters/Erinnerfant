using Android.Database;
using Android.OS;
using Android.Provider;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Contacts;

/// <summary>
/// Reads the Android address book for the phonebook cache (issue #146), either completely or only the contacts changed
/// since a <c>CONTACT_LAST_UPDATED_TIMESTAMP</c> plus the contacts deleted since a time, from
/// <see cref="ContactsContract.DeletedContacts"/>. Requires <c>READ_CONTACTS</c>.
/// </summary>
public sealed class AndroidDeviceContactChangeReader : IDeviceContactChangeReader
{
    // Column names of ContactsContract; plain strings keep the projections independent of binding names.
    private const string IdColumn = "_id";
    private const string LookupKeyColumn = "lookup";
    private const string DisplayNameColumn = "display_name";
    private const string PhotoUriColumn = "photo_uri";
    private const string PhotoThumbUriColumn = "photo_thumb_uri";
    private const string LastUpdatedColumn = "contact_last_updated_timestamp";
    private const string ContactIdColumn = "contact_id";
    private const string DataColumn = "data1";
    private const string DeletedContactIdColumn = "contact_id";
    private const string DeletedTimestampColumn = "contact_deleted_timestamp";

    /// <summary>Most ids in one <c>IN</c> list, well below SQLite's limit of bound variables.</summary>
    private const int MaxIdsPerQuery = 400;

    private static readonly string[] ContactProjection =
        [IdColumn, LookupKeyColumn, DisplayNameColumn, PhotoThumbUriColumn, PhotoUriColumn, LastUpdatedColumn];

    private readonly IDeviceContactReader _reader;
    private readonly ILogger<AndroidDeviceContactChangeReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceContactChangeReader"/> class.
    /// </summary>
    public AndroidDeviceContactChangeReader(IDeviceContactReader reader, ILogger<AndroidDeviceContactChangeReader> logger)
    {
        _reader = reader;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool SupportsDelta => true;

    /// <inheritdoc />
    public Task<(IReadOnlyList<CachedDeviceContact> Contacts, long DeviceTime)> ReadAllAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var deviceTime = Now();
            if (!_reader.HasAccess)
            {
                return ((IReadOnlyList<CachedDeviceContact>)[], deviceTime);
            }

            var resolver = Resolver();
            var phones = ReadPhones(resolver, null, cancellationToken);
            return (ReadContacts(resolver, phones, null, cancellationToken), deviceTime);
        }, cancellationToken);

    /// <inheritdoc />
    public Task<DeviceContactChanges> ReadChangesAsync(long sinceUpdatedTimestamp, long sinceDeletedTime, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var deviceTime = Now();
            if (!_reader.HasAccess)
            {
                return new DeviceContactChanges([], [], deviceTime);
            }

            var resolver = Resolver();
            var changedIds = new List<long>();
            using (var cursor = resolver.Query(
                ContactsContract.Contacts.ContentUri!,
                [IdColumn],
                $"{LastUpdatedColumn} > ?",
                [sinceUpdatedTimestamp.ToString(System.Globalization.CultureInfo.InvariantCulture)],
                null))
            {
                while (cursor is not null && cursor.MoveToNext())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    changedIds.Add(cursor.GetLong(0));
                }
            }

            var changed = new List<CachedDeviceContact>();
            foreach (var chunk in changedIds.Chunk(MaxIdsPerQuery))
            {
                var phones = ReadPhones(resolver, chunk, cancellationToken);
                changed.AddRange(ReadContacts(resolver, phones, chunk, cancellationToken));
            }

            var deleted = new List<long>();
            using (var cursor = resolver.Query(
                ContactsContract.DeletedContacts.ContentUri!,
                [DeletedContactIdColumn],
                $"{DeletedTimestampColumn} > ?",
                [sinceDeletedTime.ToString(System.Globalization.CultureInfo.InvariantCulture)],
                null))
            {
                while (cursor is not null && cursor.MoveToNext())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    deleted.Add(cursor.GetLong(0));
                }
            }

            _logger.LogDebug("Address book changes: {Changed} changed, {Deleted} deleted", changed.Count, deleted.Count);
            return new DeviceContactChanges(changed, deleted, deviceTime);
        }, cancellationToken);

    /// <inheritdoc />
    public IDisposable? ObserveChanges(Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        try
        {
            var resolver = AndroidApplication.Context.ContentResolver;
            if (resolver is null)
            {
                return null;
            }

            var observer = new ChangeObserver(onChanged);
            resolver.RegisterContentObserver(ContactsContract.Contacts.ContentUri!, true, observer);
            return new Observation(resolver, observer);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Watching the address book for changes failed");
            return null;
        }
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static global::Android.Content.ContentResolver Resolver() =>
        AndroidApplication.Context.ContentResolver ?? throw new InvalidOperationException("No content resolver available.");

    private static string? IdFilter(IReadOnlyList<long>? ids, string column) =>
        ids is null ? null : $"{column} IN ({string.Join(',', ids)})";

    /// <summary>Reads phone numbers grouped by contact id, for all contacts or only <paramref name="ids"/>.</summary>
    private static Dictionary<long, List<string>> ReadPhones(
        global::Android.Content.ContentResolver resolver,
        IReadOnlyList<long>? ids,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<long, List<string>>();
        using var cursor = resolver.Query(
            ContactsContract.CommonDataKinds.Phone.ContentUri!,
            [ContactIdColumn, DataColumn],
            IdFilter(ids, ContactIdColumn),
            null,
            null);
        while (cursor is not null && cursor.MoveToNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (cursor.IsNull(1))
            {
                continue;
            }

            var contactId = cursor.GetLong(0);
            if (!result.TryGetValue(contactId, out var values))
            {
                values = [];
                result[contactId] = values;
            }

            values.Add(cursor.GetString(1)!);
        }

        return result;
    }

    private static List<CachedDeviceContact> ReadContacts(
        global::Android.Content.ContentResolver resolver,
        Dictionary<long, List<string>> phones,
        IReadOnlyList<long>? ids,
        CancellationToken cancellationToken)
    {
        var contacts = new List<CachedDeviceContact>();
        using var cursor = resolver.Query(ContactsContract.Contacts.ContentUri!, ContactProjection, IdFilter(ids, IdColumn), null, null);
        while (cursor is not null && cursor.MoveToNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lookupKey = GetString(cursor, 1);
            if (lookupKey is null)
            {
                continue;
            }

            var id = cursor.GetLong(0);
            contacts.Add(new CachedDeviceContact(
                new DeviceContact(
                    lookupKey,
                    GetString(cursor, 2) ?? string.Empty,
                    phones.TryGetValue(id, out var numbers) ? numbers : [],
                    null,
                    GetString(cursor, 3) ?? GetString(cursor, 4)),
                id,
                cursor.IsNull(5) ? 0 : cursor.GetLong(5)));
        }

        return contacts;
    }

    private static string? GetString(ICursor cursor, int column) =>
        cursor.IsNull(column) ? null : cursor.GetString(column);

    private sealed class ChangeObserver : ContentObserver
    {
        private readonly Action _onChanged;

        public ChangeObserver(Action onChanged)
            : base(new Handler(Looper.MainLooper!))
        {
            _onChanged = onChanged;
        }

        public override void OnChange(bool selfChange) => _onChanged();
    }

    private sealed class Observation : IDisposable
    {
        private readonly global::Android.Content.ContentResolver _resolver;
        private ChangeObserver? _observer;

        public Observation(global::Android.Content.ContentResolver resolver, ChangeObserver observer)
        {
            _resolver = resolver;
            _observer = observer;
        }

        public void Dispose()
        {
            if (_observer is { } observer)
            {
                _observer = null;
                _resolver.UnregisterContentObserver(observer);
            }
        }
    }
}
