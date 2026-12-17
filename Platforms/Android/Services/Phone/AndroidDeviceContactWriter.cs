using Android;
using Android.Content;
using Android.Content.PM;
using Android.Database;
using Android.Provider;
using AndroidX.Core.Content;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// <see cref="IDeviceContactWriter"/> over <see cref="ContactsContract"/> (issue #97); requires <c>WRITE_CONTACTS</c>.
/// </summary>
/// <remarks>
/// A contact is addressed by its lookup key, like in <c>AndroidDeviceContactReader</c>. Changes touch only the rows of the
/// name and of the phone numbers involved, so the photo, e-mail addresses and the type of a kept number stay as they are.
/// New contacts are stored on the device without an account, because the phonebook does not know which account the user
/// prefers.
/// </remarks>
public sealed class AndroidDeviceContactWriter : IDeviceContactWriter
{
    // Column names and item types of ContactsContract; plain strings keep the code independent of binding names.
    private const string IdColumn = "_id";
    private const string DisplayNameColumn = "display_name";
    private const string ContactIdColumn = "contact_id";
    private const string RawContactIdColumn = "raw_contact_id";
    private const string MimeTypeColumn = "mimetype";
    private const string DataColumn = "data1";
    private const string TypeColumn = "data2";
    private const string AccountTypeColumn = "account_type";
    private const string AccountNameColumn = "account_name";
    private const string DeletedColumn = "deleted";
    private const string PhoneItemType = "vnd.android.cursor.item/phone_v2";
    private const string NameItemType = "vnd.android.cursor.item/name";
    private const int MobileType = 2;

    private readonly ILogger<AndroidDeviceContactWriter> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceContactWriter"/> class.
    /// </summary>
    public AndroidDeviceContactWriter(ILogger<AndroidDeviceContactWriter> logger)
    {
        _logger = logger;
    }

    private static ContentResolver Resolver =>
        AndroidApplication.Context.ContentResolver ?? throw new InvalidOperationException("No content resolver available.");

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public bool HasWriteAccess =>
        ContextCompat.CheckSelfPermission(AndroidApplication.Context, Manifest.Permission.WriteContacts) == Permission.Granted;

    /// <inheritdoc />
    public Task<PhonebookContactDetails?> ReadDetailsAsync(string contactId, CancellationToken cancellationToken = default) =>
        Task.Run(() => ReadDetails(contactId, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<string> CreateAsync(string displayName, IReadOnlyList<string> numbers, CancellationToken cancellationToken = default) =>
        Task.Run(() => Create(displayName, numbers, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task ApplyAsync(string contactId, PhonebookEditPlan plan, CancellationToken cancellationToken = default) =>
        Task.Run(() => Apply(contactId, plan, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string contactId, CancellationToken cancellationToken = default) =>
        Task.Run(
            () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var deleted = Resolver.Delete(LookupUri(contactId), null, null);
                return deleted > 0;
            },
            cancellationToken);

    private static AndroidUri LookupUri(string contactId) =>
        AndroidUri.WithAppendedPath(ContactsContract.Contacts.ContentLookupUri, contactId)
            ?? throw new InvalidOperationException("The lookup URI could not be built.");

    private static (long Id, string DisplayName)? FindContact(string contactId)
    {
        using var cursor = Resolver.Query(LookupUri(contactId), [IdColumn, DisplayNameColumn], null, null, null);
        if (cursor is null || !cursor.MoveToFirst())
        {
            return null;
        }

        return (cursor.GetLong(0), GetString(cursor, 1) ?? string.Empty);
    }

    private PhonebookContactDetails? ReadDetails(string contactId, CancellationToken cancellationToken)
    {
        if (FindContact(contactId) is not { } contact)
        {
            return null;
        }

        var numbers = new List<PhonebookNumber>();
        using (var cursor = Resolver.Query(
            ContactsContract.Data.ContentUri!,
            [IdColumn, DataColumn],
            $"{ContactIdColumn} = ? AND {MimeTypeColumn} = ?",
            [contact.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), PhoneItemType],
            null))
        {
            while (cursor is not null && cursor.MoveToNext())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (GetString(cursor, 1) is { Length: > 0 } number)
                {
                    numbers.Add(new PhonebookNumber(cursor.GetLong(0), number));
                }
            }
        }

        return new PhonebookContactDetails(contactId, contact.DisplayName, numbers);
    }

    private string Create(string displayName, IReadOnlyList<string> numbers, CancellationToken cancellationToken)
    {
        var operations = new List<ContentProviderOperation>
        {
            ContentProviderOperation.NewInsert(ContactsContract.RawContacts.ContentUri)!
                .WithValue(AccountTypeColumn, null)!
                .WithValue(AccountNameColumn, null)!
                .Build()!,
            ContentProviderOperation.NewInsert(ContactsContract.Data.ContentUri)!
                .WithValueBackReference(RawContactIdColumn, 0)!
                .WithValue(MimeTypeColumn, new Java.Lang.String(NameItemType))!
                .WithValue(DataColumn, new Java.Lang.String(displayName))!
                .Build()!
        };
        operations.AddRange(numbers.Select(number => ContentProviderOperation.NewInsert(ContactsContract.Data.ContentUri)!
            .WithValueBackReference(RawContactIdColumn, 0)!
            .WithValue(MimeTypeColumn, new Java.Lang.String(PhoneItemType))!
            .WithValue(DataColumn, new Java.Lang.String(number))!
            .WithValue(TypeColumn, Java.Lang.Integer.ValueOf(MobileType))!
            .Build()!));

        cancellationToken.ThrowIfCancellationRequested();
        var results = Resolver.ApplyBatch(ContactsContract.Authority!, operations);
        var rawContactUri = results.FirstOrDefault()?.Uri
            ?? throw new InvalidOperationException("The address book returned no new contact.");

        var lookupUri = ContactsContract.RawContacts.GetContactLookupUri(Resolver, rawContactUri);
        var segments = lookupUri?.PathSegments;

        // content://com.android.contacts/contacts/lookup/<lookup key>/<id>
        if (segments is null || segments.Count < 3)
        {
            throw new InvalidOperationException("The lookup key of the new contact could not be read.");
        }

        _logger.LogDebug("Contact created on the device");
        return segments[2];
    }

    private void Apply(string contactId, PhonebookEditPlan plan, CancellationToken cancellationToken)
    {
        if (plan.IsEmpty)
        {
            return;
        }

        var contact = FindContact(contactId) ?? throw new InvalidOperationException("The contact no longer exists.");
        var contactKey = contact.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var operations = new List<ContentProviderOperation>();

        if (plan.NewDisplayName is { } name)
        {
            var nameRows = ReadRowIds($"{ContactIdColumn} = ? AND {MimeTypeColumn} = ?", [contactKey, NameItemType]);
            if (nameRows.Count == 0)
            {
                operations.Add(ContentProviderOperation.NewInsert(ContactsContract.Data.ContentUri)!
                    .WithValue(RawContactIdColumn, Java.Lang.Long.ValueOf(FindRawContactId(contactKey)))!
                    .WithValue(MimeTypeColumn, new Java.Lang.String(NameItemType))!
                    .WithValue(DataColumn, new Java.Lang.String(name))!
                    .Build()!);
            }

            // Only the display name is written; the address book splits it into first and last name itself.
            operations.AddRange(nameRows.Select(row => Update(row, name)));
        }

        operations.AddRange(plan.Updated.Select(number => Update(number.DataId, number.Number)));
        operations.AddRange(plan.Removed.Select(dataId => ContentProviderOperation.NewDelete(ContactsContract.Data.ContentUri)!
            .WithSelection($"{IdColumn} = ?", [dataId.ToString(System.Globalization.CultureInfo.InvariantCulture)])!
            .Build()!));
        if (plan.Added.Count > 0)
        {
            var rawContactId = FindRawContactId(contactKey);
            operations.AddRange(plan.Added.Select(number => ContentProviderOperation.NewInsert(ContactsContract.Data.ContentUri)!
                .WithValue(RawContactIdColumn, Java.Lang.Long.ValueOf(rawContactId))!
                .WithValue(MimeTypeColumn, new Java.Lang.String(PhoneItemType))!
                .WithValue(DataColumn, new Java.Lang.String(number))!
                .WithValue(TypeColumn, Java.Lang.Integer.ValueOf(MobileType))!
                .Build()!));
        }

        cancellationToken.ThrowIfCancellationRequested();
        Resolver.ApplyBatch(ContactsContract.Authority!, operations);
    }

    private static ContentProviderOperation Update(long dataId, string value) =>
        ContentProviderOperation.NewUpdate(ContactsContract.Data.ContentUri)!
            .WithSelection($"{IdColumn} = ?", [dataId.ToString(System.Globalization.CultureInfo.InvariantCulture)])!
            .WithValue(DataColumn, new Java.Lang.String(value))!
            .Build()!;

    private static List<long> ReadRowIds(string selection, string[] arguments)
    {
        var rows = new List<long>();
        using var cursor = Resolver.Query(ContactsContract.Data.ContentUri!, [IdColumn], selection, arguments, null);
        while (cursor is not null && cursor.MoveToNext())
        {
            rows.Add(cursor.GetLong(0));
        }

        return rows;
    }

    /// <summary>Gets the first raw contact of a contact, which receives new rows.</summary>
    private static long FindRawContactId(string contactKey)
    {
        using var cursor = Resolver.Query(
            ContactsContract.RawContacts.ContentUri!,
            [IdColumn],
            $"{ContactIdColumn} = ? AND {DeletedColumn} = 0",
            [contactKey],
            $"{IdColumn} ASC");
        if (cursor is null || !cursor.MoveToFirst())
        {
            throw new InvalidOperationException("The contact has no editable entry.");
        }

        return cursor.GetLong(0);
    }

    private static string? GetString(ICursor cursor, int column) =>
        cursor.IsNull(column) ? null : cursor.GetString(column);
}
