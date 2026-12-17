using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IContactRepository"/>.
/// </summary>
public sealed class ContactRepository : IContactRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactRepository"/> class.
    /// </summary>
    public ContactRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SocialContact>> GetContactsAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var contacts = await db.Table<SocialContact>().ToListAsync().ConfigureAwait(false);
        return contacts.OrderBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public async Task<SocialContact?> GetContactAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<SocialContact>().Where(c => c.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<SocialContact?> GetContactByDeviceIdAsync(string deviceContactId)
    {
        ArgumentException.ThrowIfNullOrEmpty(deviceContactId);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<SocialContact>().Where(c => c.DeviceContactId == deviceContactId).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactPhoneNumber>> GetPhoneNumbersAsync(Guid contactId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ContactPhoneNumber>().Where(p => p.ContactId == contactId).ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ContactPhoneNumber>().ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactPhoneNumber>> FindPhoneNumbersAsync(IEnumerable<string> matchKeys)
    {
        ArgumentNullException.ThrowIfNull(matchKeys);
        // A List, not an array: C# 14 would bind array.Contains to a span overload sqlite-net cannot translate.
        var keys = matchKeys.Distinct(StringComparer.Ordinal).ToList();
        if (keys.Count == 0)
        {
            return Array.Empty<ContactPhoneNumber>();
        }

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ContactPhoneNumber>().Where(p => keys.Contains(p.MatchKey)).ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveContactAsync(SocialContact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(contact).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ApplySyncAsync(IReadOnlyCollection<SocialContactDetails> upserts, IReadOnlyCollection<SocialContact> others)
    {
        ArgumentNullException.ThrowIfNull(upserts);
        ArgumentNullException.ThrowIfNull(others);
        if (upserts.Count == 0 && others.Count == 0)
        {
            return;
        }

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var (contact, phoneNumbers) in upserts)
            {
                connection.InsertOrReplace(contact);
                connection.Execute($"DELETE FROM {nameof(ContactPhoneNumber)} WHERE {nameof(ContactPhoneNumber.ContactId)} = ?", contact.Id);
                connection.InsertAll(phoneNumbers, runInTransaction: false);
            }

            foreach (var contact in others)
            {
                connection.InsertOrReplace(contact);
            }
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> UpdateLastCalledAsync(Guid contactId, DateTime calledAtUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var updated = await db.ExecuteAsync(
            $"UPDATE {nameof(SocialContact)} SET {nameof(SocialContact.LastCalledAtUtc)} = ? " +
            $"WHERE {nameof(SocialContact.Id)} = ? AND ({nameof(SocialContact.LastCalledAtUtc)} IS NULL OR {nameof(SocialContact.LastCalledAtUtc)} < ?)",
            calledAtUtc, contactId, calledAtUtc).ConfigureAwait(false);
        return updated > 0;
    }

    /// <inheritdoc />
    public async Task DeleteContactAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            connection.Execute($"DELETE FROM {nameof(ContactPhoneNumber)} WHERE {nameof(ContactPhoneNumber.ContactId)} = ?", id);
            connection.Delete<SocialContact>(id);
        }).ConfigureAwait(false);
    }
}
