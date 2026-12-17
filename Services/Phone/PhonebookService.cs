using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Phone;

/// <summary>
/// Default <see cref="IPhonebookService"/> over the platform's address book reader and writer. The entries read last are
/// kept, so the call screen can name a caller without reading the address book again.
/// </summary>
public sealed class PhonebookService : IPhonebookService
{
    private readonly IDeviceContactReader _reader;
    private readonly IDeviceContactWriter _writer;
    private readonly IContactPermissionService _permissions;
    private readonly ILogger<PhonebookService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile IReadOnlyList<PhonebookEntry>? _entries;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookService"/> class.
    /// </summary>
    public PhonebookService(
        IDeviceContactReader reader,
        IDeviceContactWriter writer,
        IContactPermissionService permissions,
        ILogger<PhonebookService> logger)
    {
        _reader = reader;
        _writer = writer;
        _permissions = permissions;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsSupported => _reader.IsSupported;

    /// <inheritdoc />
    public bool CanEdit => _reader.IsSupported && _writer.IsSupported;

    /// <inheritdoc />
    public bool HasReadAccess => _reader.HasAccess;

    /// <inheritdoc />
    public async Task<bool> RequestReadAccessAsync()
    {
        try
        {
            return await _permissions.RequestAccessAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the permission to read contacts failed");
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PhonebookEntry>> GetEntriesAsync(bool refresh = false, CancellationToken cancellationToken = default)
    {
        if (!refresh && _entries is { } cached)
        {
            return cached;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!refresh && _entries is { } loaded)
            {
                return loaded;
            }

            if (!_reader.HasAccess)
            {
                _entries = null;
                return [];
            }

            var contacts = await _reader.ReadContactsAsync(cancellationToken).ConfigureAwait(false);
            var entries = contacts
                .Select(PhonebookEntry.FromDeviceContact)
                .Where(e => e.PhoneNumbers.Count > 0)
                .OrderBy(e => e.DisplayName.Length == 0 ? e.PhoneNumbers[0] : e.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList()
                .AsReadOnly();
            _entries = entries;
            _logger.LogDebug("Phonebook read with {Count} contacts", entries.Count);
            return entries;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public PhonebookEntry? FindByNumber(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber) || _entries is not { } entries)
        {
            return null;
        }

        return entries.FirstOrDefault(e => e.PhoneNumbers.Any(n => PhoneNumberMatcher.AreSame(n, phoneNumber)));
    }

    /// <inheritdoc />
    public async Task<PhonebookContactDetails?> GetDetailsAsync(string contactId)
    {
        if (string.IsNullOrEmpty(contactId) || !_reader.HasAccess)
        {
            return null;
        }

        try
        {
            return await _writer.ReadDetailsAsync(contactId).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading contact {ContactId} for the editor failed", contactId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<PhonebookSaveResult> SaveAsync(string? contactId, PhonebookContactDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var error = PhonebookValidation.Validate(draft);
        if (error != PhonebookDraftError.None)
        {
            return new PhonebookSaveResult(PhonebookChangeStatus.Invalid, error);
        }

        if (!await EnsureWriteAccessAsync().ConfigureAwait(false))
        {
            return new PhonebookSaveResult(PhonebookChangeStatus.PermissionDenied);
        }

        try
        {
            if (contactId is null)
            {
                var numbers = draft.Numbers
                    .Select(n => PhonebookValidation.NormalizeNumber(n.Number))
                    .Where(n => n.Length > 0)
                    .ToList();
                var created = await _writer.CreateAsync(PhonebookValidation.NormalizeName(draft.DisplayName), numbers).ConfigureAwait(false);
                _logger.LogInformation("Phonebook contact added with {Count} numbers", numbers.Count);
                OnChanged();
                return new PhonebookSaveResult(PhonebookChangeStatus.Done, ContactId: created);
            }

            var stored = await _writer.ReadDetailsAsync(contactId).ConfigureAwait(false);
            if (stored is null)
            {
                _logger.LogWarning("Phonebook contact {ContactId} no longer exists", contactId);
                OnChanged();
                return new PhonebookSaveResult(PhonebookChangeStatus.NotFound);
            }

            var plan = PhonebookEditPlan.Create(stored, draft);
            if (!plan.IsEmpty)
            {
                await _writer.ApplyAsync(contactId, plan).ConfigureAwait(false);
                _logger.LogInformation(
                    "Phonebook contact {ContactId} changed: name {NameChanged}, {Updated} numbers changed, {Removed} removed, {Added} added",
                    contactId,
                    plan.NewDisplayName is not null,
                    plan.Updated.Count,
                    plan.Removed.Count,
                    plan.Added.Count);
                OnChanged();
            }

            return new PhonebookSaveResult(PhonebookChangeStatus.Done, ContactId: contactId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saving the phonebook contact failed");
            return new PhonebookSaveResult(PhonebookChangeStatus.Failed);
        }
    }

    /// <inheritdoc />
    public async Task<PhonebookChangeStatus> DeleteAsync(string contactId)
    {
        ArgumentException.ThrowIfNullOrEmpty(contactId);
        if (!await EnsureWriteAccessAsync().ConfigureAwait(false))
        {
            return PhonebookChangeStatus.PermissionDenied;
        }

        try
        {
            var deleted = await _writer.DeleteAsync(contactId).ConfigureAwait(false);
            _logger.LogInformation("Phonebook contact {ContactId} deleted: {Deleted}", contactId, deleted);
            OnChanged();
            return deleted ? PhonebookChangeStatus.Done : PhonebookChangeStatus.NotFound;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Deleting phonebook contact {ContactId} failed", contactId);
            return PhonebookChangeStatus.Failed;
        }
    }

    private async Task<bool> EnsureWriteAccessAsync()
    {
        if (!CanEdit)
        {
            return false;
        }

        if (_writer.HasWriteAccess)
        {
            return true;
        }

        try
        {
            return await _permissions.RequestWriteAccessAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the permission to change contacts failed");
            return false;
        }
    }

    private void OnChanged()
    {
        _entries = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
