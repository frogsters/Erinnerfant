using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactService"/> on top of the <see cref="IContactRepository"/>.
/// </summary>
public sealed class ContactService : IContactService
{
    private readonly IContactRepository _contacts;
    private readonly IContactCacheService _cache;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactService"/> class.
    /// </summary>
    public ContactService(IContactRepository contacts, IContactCacheService cache, TimeProvider timeProvider, ILogger<ContactService> logger)
    {
        _contacts = contacts;
        _cache = cache;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<SocialContact>> GetContactsAsync() => _contacts.GetContactsAsync();

    /// <inheritdoc />
    public Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync() => _contacts.GetAllPhoneNumbersAsync();

    /// <inheritdoc />
    public async Task<SocialContactDetails?> GetContactAsync(Guid id)
    {
        var contact = await _contacts.GetContactAsync(id);
        return contact is null ? null : new SocialContactDetails(contact, await _contacts.GetPhoneNumbersAsync(id));
    }

    /// <inheritdoc />
    public async Task<SocialContactDetails?> GetContactByDeviceIdAsync(string deviceContactId)
    {
        var contact = await _contacts.GetContactByDeviceIdAsync(deviceContactId);
        return contact is null ? null : new SocialContactDetails(contact, await _contacts.GetPhoneNumbersAsync(contact.Id));
    }

    /// <inheritdoc />
    public async Task<SocialContact?> SaveFromAddressBookAsync(
        string deviceContactId,
        string displayName,
        IReadOnlyList<string> phoneNumbers,
        ContactGroup? group)
    {
        ArgumentException.ThrowIfNullOrEmpty(deviceContactId);
        ArgumentNullException.ThrowIfNull(phoneNumbers);
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var contact = await _contacts.GetContactByDeviceIdAsync(deviceContactId);
        if (contact is null)
        {
            if (group is null)
            {
                return null;
            }

            contact = new SocialContact { Id = Guid.NewGuid(), DeviceContactId = deviceContactId, CreatedAtUtc = now };
        }

        contact.DisplayName = string.IsNullOrWhiteSpace(displayName) ? phoneNumbers.FirstOrDefault() ?? string.Empty : displayName;
        contact.Group = group ?? contact.Group;
        contact.IsActive = true;
        contact.UpdatedAtUtc = now;
        var numbers = phoneNumbers
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.Ordinal)
            .Select(n => ContactPhoneNumbers.Create(contact.Id, n))
            .ToList();
        await _contacts.ApplySyncAsync([new SocialContactDetails(contact, numbers)], []);
        _cache.Invalidate();
        _logger.LogInformation("Contact {ContactId} taken over from the address book in group {Group}", contact.Id, contact.Group?.ToString() ?? "none");
        return contact;
    }

    /// <inheritdoc />
    public Task SetGroupAsync(Guid id, ContactGroup? group) => UpdateAsync(id, contact =>
    {
        contact.Group = group;
        _logger.LogInformation("Contact {ContactId} assigned to group {Group}", id, group?.ToString() ?? "none");
    });

    /// <inheritdoc />
    public Task SetImportanceAsync(Guid id, ContactImportance importance) => UpdateAsync(id, contact =>
    {
        contact.Importance = importance;
        _logger.LogInformation("Importance of contact {ContactId} changed", id);
    });

    /// <inheritdoc />
    public async Task DeleteContactAsync(Guid id)
    {
        await _contacts.DeleteContactAsync(id);
        _cache.Invalidate();
        _logger.LogInformation("Contact {ContactId} deleted for good", id);
    }

    private async Task UpdateAsync(Guid id, Action<SocialContact> change)
    {
        var contact = await _contacts.GetContactAsync(id)
            ?? throw new KeyNotFoundException($"Contact {id} does not exist.");
        change(contact);
        contact.UpdatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _contacts.SaveContactAsync(contact);
        _cache.Invalidate();
    }
}
