using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Default <see cref="IContactBookService"/>: the address book through the <see cref="IPhonebookService"/>, the Erinnerfant
/// contacts through the <see cref="IContactService"/>.
/// </summary>
public sealed class ContactBookService : IContactBookService
{
    private readonly IPhonebookService _phonebook;
    private readonly IContactService _contacts;
    private readonly IContactFavoritesService _favorites;
    private readonly IEmergencySettingsStore _emergency;
    private readonly ILogger<ContactBookService> _logger;
    private bool _ownChange;

    /// <summary>
    /// Initializes a new instance of the <see cref="ContactBookService"/> class.
    /// </summary>
    public ContactBookService(
        IPhonebookService phonebook,
        IContactService contacts,
        IContactFavoritesService favorites,
        IEmergencySettingsStore emergency,
        ILogger<ContactBookService> logger)
    {
        _phonebook = phonebook;
        _contacts = contacts;
        _favorites = favorites;
        _emergency = emergency;
        _logger = logger;

        // A background update of the cached phonebook (issue #146) changes what the contacts page shows.
        _phonebook.Changed += (_, _) =>
        {
            if (!_ownChange)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsAddressBookSupported => _phonebook.IsSupported;

    /// <inheritdoc />
    public bool CanEdit => _phonebook.CanEdit;

    /// <inheritdoc />
    public bool HasReadAccess => _phonebook.HasReadAccess;

    /// <inheritdoc />
    public Task<bool> RequestReadAccessAsync() => _phonebook.RequestReadAccessAsync();

    /// <inheritdoc />
    public async Task<ContactBookContents> GetStoredAsync(CancellationToken cancellationToken = default)
    {
        var stored = await _contacts.GetContactsAsync().ConfigureAwait(false);
        var numbers = await _contacts.GetAllPhoneNumbersAsync().ConfigureAwait(false);
        return await Task.Run(() => ContactBookBuilder.Build(stored, numbers, [], includeOthers: false), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ContactBookContents> GetAsync(bool includeOthers, bool refresh, CancellationToken cancellationToken = default)
    {
        var stored = await _contacts.GetContactsAsync().ConfigureAwait(false);
        var numbers = await _contacts.GetAllPhoneNumbersAsync().ConfigureAwait(false);
        var needsAddressBookForPhotos = !includeOthers
            && stored.Any(c => c.IsActive && c.Group is not null && string.IsNullOrWhiteSpace(c.PhotoUri));
        IReadOnlyList<PhonebookEntry> addressBook = (includeOthers || needsAddressBookForPhotos)
            && _phonebook.IsSupported && _phonebook.HasReadAccess
            ? await _phonebook.GetEntriesAsync(refresh, cancellationToken).ConfigureAwait(false)
            : [];

        // Building the page compares and sorts every contact, which stays off the UI thread (issue #146).
        return await Task.Run(() => ContactBookBuilder.Build(stored, numbers, addressBook, includeOthers), cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ContactBookContactDetails?> GetDetailsAsync(string deviceContactId)
    {
        var details = await _phonebook.GetDetailsAsync(deviceContactId);
        if (details is null)
        {
            return null;
        }

        try
        {
            var stored = await _contacts.GetContactByDeviceIdAsync(deviceContactId);
            return new ContactBookContactDetails(details, stored is { Contact.IsActive: true } ? stored.Contact.Group : null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the Erinnerfant contact of {ContactId} failed", deviceContactId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ContactBookSaveResult> SaveAsync(string? deviceContactId, ContactBookDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var addressBookDraft = new PhonebookContactDraft(draft.DisplayName, draft.Numbers);
        var error = PhonebookValidation.Validate(addressBookDraft);
        if (error != PhonebookDraftError.None)
        {
            return new ContactBookSaveResult(ContactBookChangeStatus.Invalid, error);
        }

        try
        {
            if (draft.Group is null && (deviceContactId is null || await IsAppContactAsync(deviceContactId)))
            {
                return new ContactBookSaveResult(ContactBookChangeStatus.GroupMissing);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the Erinnerfant contact before saving failed");
            return new ContactBookSaveResult(ContactBookChangeStatus.Failed);
        }

        // The address book comes first: without its id there is nothing to link the Erinnerfant contact to, and a refused
        // permission leaves everything as it was, with the entered values still in the editor.
        _ownChange = true;
        PhonebookSaveResult written;
        try
        {
            written = await _phonebook.SaveAsync(deviceContactId, addressBookDraft);
        }
        finally
        {
            _ownChange = false;
        }
        if (!written.Succeeded)
        {
            return new ContactBookSaveResult(Map(written.Status), written.Error);
        }

        var id = written.ContactId ?? deviceContactId!;
        try
        {
            var numbers = draft.Numbers
                .Select(n => PhonebookValidation.NormalizeNumber(n.Number))
                .Where(n => n.Length > 0)
                .ToList();
            await _contacts.SaveFromAddressBookAsync(id, PhonebookValidation.NormalizeName(draft.DisplayName), numbers, draft.Group);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Taking over address book contact {ContactId} into Erinnerfant failed", id);
            OnChanged();
            return new ContactBookSaveResult(ContactBookChangeStatus.Failed, DeviceContactId: id);
        }

        _logger.LogInformation("Contact {ContactId} saved on the contacts page, new: {IsNew}", id, deviceContactId is null);
        OnChanged();
        return new ContactBookSaveResult(ContactBookChangeStatus.Done, DeviceContactId: id);
    }

    /// <inheritdoc />
    public async Task<ContactBookChangeStatus> DeleteAsync(string deviceContactId)
    {
        ArgumentException.ThrowIfNullOrEmpty(deviceContactId);
        SocialContactDetails? stored;
        try
        {
            stored = await _contacts.GetContactByDeviceIdAsync(deviceContactId);
            var details = await _phonebook.GetDetailsAsync(deviceContactId);
            var numbers = (stored?.PhoneNumbers.Select(n => n.Number) ?? [])
                .Concat(details?.Numbers.Select(n => n.Number) ?? []);
            if (await IsEmergencyContactAsync(numbers))
            {
                _logger.LogInformation("Contact {ContactId} is the emergency contact and was not deleted", deviceContactId);
                return ContactBookChangeStatus.Protected;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checking contact {ContactId} before deleting failed", deviceContactId);
            return ContactBookChangeStatus.Failed;
        }

        _ownChange = true;
        PhonebookChangeStatus status;
        try
        {
            status = await _phonebook.DeleteAsync(deviceContactId);
        }
        finally
        {
            _ownChange = false;
        }
        if (status is not (PhonebookChangeStatus.Done or PhonebookChangeStatus.NotFound))
        {
            return Map(status);
        }

        if (stored is not null)
        {
            try
            {
                await _contacts.DeleteContactAsync(stored.Contact.Id);
                _favorites.SetFavorite(stored.Contact.Id, false);
            }
            catch (Exception ex)
            {
                // The address book entry is gone; the next sync marks the stored contact inactive.
                _logger.LogError(ex, "Deleting the Erinnerfant contact {ContactId} failed", stored.Contact.Id);
            }
        }

        _logger.LogInformation("Contact {ContactId} deleted on the contacts page", deviceContactId);
        OnChanged();
        return ContactBookChangeStatus.Done;
    }

    private async Task<bool> IsAppContactAsync(string deviceContactId) =>
        await _contacts.GetContactByDeviceIdAsync(deviceContactId) is { Contact: { IsActive: true, Group: not null } };

    private async Task<bool> IsEmergencyContactAsync(IEnumerable<string> numbers)
    {
        var emergencyNumber = (await _emergency.GetAsync()).EmergencyPhoneNumber;
        return !string.IsNullOrWhiteSpace(emergencyNumber) && numbers.Any(n => PhoneNumberMatcher.AreSame(n, emergencyNumber));
    }

    private static ContactBookChangeStatus Map(PhonebookChangeStatus status) => status switch
    {
        PhonebookChangeStatus.Done => ContactBookChangeStatus.Done,
        PhonebookChangeStatus.Invalid => ContactBookChangeStatus.Invalid,
        PhonebookChangeStatus.PermissionDenied => ContactBookChangeStatus.PermissionDenied,
        PhonebookChangeStatus.NotFound => ContactBookChangeStatus.NotFound,
        _ => ContactBookChangeStatus.Failed
    };

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
