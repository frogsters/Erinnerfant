using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactSyncService"/> on top of the platform's <see cref="IDeviceContactReader"/>.
/// </summary>
/// <remarks>
/// Contacts are matched by <see cref="SocialContact.DeviceContactId"/>. A contact missing from the address
/// book is never deleted: it is marked inactive and keeps its group and importance, so it is reactivated
/// unchanged if it comes back. Only the admin deletes contacts for good. New, changed and returning
/// contacts get their last call from the calls already known.
/// </remarks>
public sealed class ContactSyncService : IContactSyncService
{
    private readonly IContactCacheService _cache;
    private readonly IDeviceContactReader _reader;
    private readonly IContactRepository _contacts;
    private readonly IContactCallTracker _contactCalls;
    private readonly IFeatureFlagService _features;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContactSyncService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactSyncService"/> class.
    /// </summary>
    public ContactSyncService(
        IDeviceContactReader reader,
        IContactRepository contacts,
        IContactCallTracker contactCalls,
        IFeatureFlagService features,
        TimeProvider timeProvider,
        IContactCacheService cache,
        ILogger<ContactSyncService> logger)
    {
        _reader = reader;
        _cache = cache;
        _contacts = contacts;
        _contactCalls = contactCalls;
        _features = features;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => _reader.IsSupported;

    /// <inheritdoc />
    public bool HasAccess => _reader.IsSupported && _reader.HasAccess;

    /// <inheritdoc />
    public async Task<ContactSyncResult> SyncAsync(CancellationToken cancellationToken = default)
    {
        await _features.InitializeAsync(cancellationToken);
        if (!_features.IsEnabled(FeatureNames.Contacts))
        {
            return new ContactSyncResult(ContactSyncStatus.FeatureDisabled);
        }

        if (!_reader.IsSupported)
        {
            return new ContactSyncResult(ContactSyncStatus.Unsupported);
        }

        if (!_reader.HasAccess)
        {
            _logger.LogDebug("Contact sync skipped: permission not granted");
            return new ContactSyncResult(ContactSyncStatus.NoAccess);
        }

        try
        {
            var deviceContacts = await _reader.ReadContactsAsync(cancellationToken);
            var result = await MergeAsync(deviceContacts);
            _logger.LogInformation(
                "Contacts synced: {Added} added, {Updated} updated, {Deactivated} deactivated, {Reactivated} reactivated",
                result.Added, result.Updated, result.Deactivated, result.Reactivated);
            if (result.Added + result.Updated + result.Reactivated > 0)
            {
                await _contactCalls.RefreshAsync(cancellationToken);
            }

            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Contact sync failed");
            throw;
        }
    }

    private async Task<ContactSyncResult> MergeAsync(IReadOnlyList<DeviceContact> deviceContacts)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var stored = (await _contacts.GetContactsAsync()).ToDictionary(c => c.DeviceContactId, StringComparer.Ordinal);
        var storedNumbers = (await _contacts.GetAllPhoneNumbersAsync()).ToLookup(n => n.ContactId);

        var upserts = new List<SocialContactDetails>();
        var deactivated = new List<SocialContact>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int added = 0, updated = 0, reactivated = 0;

        foreach (var device in deviceContacts)
        {
            var numbers = CleanNumbers(device.PhoneNumbers);
            var name = Clean(device.DisplayName) ?? numbers.FirstOrDefault();
            if (string.IsNullOrEmpty(device.DeviceContactId) || name is null || !seen.Add(device.DeviceContactId))
            {
                continue;
            }

            if (!stored.TryGetValue(device.DeviceContactId, out var contact))
            {
                contact = new SocialContact
                {
                    Id = Guid.NewGuid(),
                    DeviceContactId = device.DeviceContactId,
                    CreatedAtUtc = now
                };
                added++;
            }
            else if (!contact.IsActive)
            {
                reactivated++;
            }
            else if (contact.DisplayName == name
                && contact.Email == Clean(device.Email)
                && contact.PhotoUri == Clean(device.PhotoUri)
                && storedNumbers[contact.Id].Select(n => n.Number).Order(StringComparer.Ordinal).SequenceEqual(numbers.Order(StringComparer.Ordinal)))
            {
                continue;
            }
            else
            {
                updated++;
            }

            contact.DisplayName = name;
            contact.Email = Clean(device.Email);
            contact.PhotoUri = Clean(device.PhotoUri);
            contact.IsActive = true;
            contact.UpdatedAtUtc = now;
            upserts.Add(new SocialContactDetails(contact, numbers.Select(n => CreateNumber(contact.Id, n)).ToList()));
        }

        foreach (var contact in stored.Values.Where(c => c.IsActive && !seen.Contains(c.DeviceContactId)))
        {
            contact.IsActive = false;
            contact.UpdatedAtUtc = now;
            deactivated.Add(contact);
        }

        await _contacts.ApplySyncAsync(upserts, deactivated);
        _cache.Invalidate();
        return new ContactSyncResult(ContactSyncStatus.Completed, added, updated, deactivated.Count, reactivated);
    }

    private static List<string> CleanNumbers(IEnumerable<string>? numbers) =>
        (numbers ?? [])
            .Select(Clean)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();

    private static ContactPhoneNumber CreateNumber(Guid contactId, string number) => new()
    {
        Id = Guid.NewGuid(),
        ContactId = contactId,
        Number = number,
        MatchKey = PhoneNumberMatcher.GetMatchKey(number) ?? string.Empty
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
