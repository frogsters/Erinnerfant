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
