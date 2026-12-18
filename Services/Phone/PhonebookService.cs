using System.Text.Json;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Phone;

/// <summary>
/// Default <see cref="IPhonebookService"/> over the platform's address book reader and writer. The entries read last are
/// kept, so the call screen can name a caller without reading the address book again.
/// </summary>
/// <remarks>
/// With a <see cref="IPhonebookCacheRepository"/> the entries are also kept in SQLite (issue #146): after an app start the
/// cached copy is returned at once, and the address book is checked for changes in the background, reading only the
/// contacts changed or deleted since the last check where the platform supports it. If the cached copy differs, the new
/// entries replace it and <see cref="Changed"/> is raised. Without the permission to read contacts the cache is emptied.
/// </remarks>
public sealed class PhonebookService : IPhonebookService, IDisposable
{
    /// <summary>Android keeps deleted contacts for 30 days; after 25 days the cache is read again completely.</summary>
    public static readonly TimeSpan MaxDeltaAge = TimeSpan.FromDays(25);

    /// <summary>Changes reported by the address book are collected for this long before it is checked.</summary>
    public static readonly TimeSpan ObserverDebounce = TimeSpan.FromMilliseconds(750);

    private readonly IDeviceContactReader _reader;
    private readonly IDeviceContactWriter _writer;
    private readonly IContactPermissionService _permissions;
    private readonly ILogger<PhonebookService> _logger;
    private readonly IPhonebookCacheRepository? _cache;
    private readonly IDeviceContactChangeReader? _changeReader;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _refreshGate = new();
    private volatile IReadOnlyList<PhonebookEntry>? _entries;
    private Task? _backgroundRefresh;
    private IDisposable? _observation;
    private CancellationTokenSource? _debounce;
    private bool _cacheLoaded;
    private bool _reloadFromDevice;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookService"/> class without the SQLite cache.
    /// </summary>
    public PhonebookService(
        IDeviceContactReader reader,
        IDeviceContactWriter writer,
        IContactPermissionService permissions,
        ILogger<PhonebookService> logger)
        : this(reader, writer, permissions, null, null, logger)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookService"/> class with the SQLite cache (issue #146).
    /// </summary>
    public PhonebookService(
        IDeviceContactReader reader,
        IDeviceContactWriter writer,
        IContactPermissionService permissions,
        IPhonebookCacheRepository? cache,
        IDeviceContactChangeReader? changeReader,
        ILogger<PhonebookService> logger)
    {
        _reader = reader;
        _writer = writer;
        _permissions = permissions;
        _cache = cache;
        _changeReader = changeReader;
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

    private bool UsesCache => _cache is not null && _changeReader is not null;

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
        if (!_reader.HasAccess)
        {
            await ClearWithoutAccessAsync().ConfigureAwait(false);
            return [];
        }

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
                await ClearCacheAsync().ConfigureAwait(false);
                _entries = null;
                return [];
            }

            if (UsesCache)
            {
                StartObserving();
                if (!refresh && !_cacheLoaded && !_reloadFromDevice)
                {
                    _cacheLoaded = true;
                    var stored = await LoadCacheAsync().ConfigureAwait(false);
                    if (stored is not null)
                    {
                        _entries = stored;
                        _logger.LogDebug("Phonebook taken from the cache with {Count} contacts", stored.Count);
                        StartBackgroundRefresh();
                        return stored;
                    }
                }

                _reloadFromDevice = false;
                _cacheLoaded = true;
                var fresh = await RefreshFromAddressBookAsync(cancellationToken).ConfigureAwait(false);
                return fresh;
            }

            var contacts = await _reader.ReadContactsAsync(includeEmails: false, cancellationToken).ConfigureAwait(false);
            var entries = BuildEntries(contacts);
            _entries = entries;
            _logger.LogDebug("Phonebook read with {Count} contacts", entries.Count);
            return entries;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Waits for the background check of the address book, if one is running; for tests.</summary>
    internal Task BackgroundRefresh => _backgroundRefresh ?? Task.CompletedTask;

    private static IReadOnlyList<PhonebookEntry> BuildEntries(IEnumerable<DeviceContact> contacts) =>
        contacts
            .Select(PhonebookEntry.FromDeviceContact)
            .Where(e => e.PhoneNumbers.Count > 0)
            .OrderBy(e => e.DisplayName.Length == 0 ? e.PhoneNumbers[0] : e.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList()
            .AsReadOnly();

    /// <summary>Reads the cached copy, or <c>null</c> if there is none or it cannot be read.</summary>
    private async Task<IReadOnlyList<PhonebookEntry>?> LoadCacheAsync()
    {
        try
        {
            var state = await _cache!.GetStateAsync().ConfigureAwait(false);
            if (state is not { IsComplete: true })
            {
                return null;
            }

            var rows = await _cache.GetAllAsync().ConfigureAwait(false);
            return await Task.Run(() => BuildEntries(rows.Select(ToDeviceContact))).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the phonebook cache failed");
            return null;
        }
    }

    /// <summary>
    /// Brings the cache up to date from the address book, by the changes since the last check if possible, otherwise by
    /// reading everything. Returns the current entries and raises <see cref="Changed"/> if they differ from the ones before.
    /// Must be called under <see cref="_gate"/>.
    /// </summary>
    private async Task<IReadOnlyList<PhonebookEntry>> RefreshFromAddressBookAsync(CancellationToken cancellationToken)
    {
        var before = _entries;
        IReadOnlyList<CachedDeviceContact> all;
        try
        {
            all = await ReadCurrentContactsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Reading the address book for the phonebook failed");
            throw;
        }

        var entries = await Task.Run(() => BuildEntries(all.Select(c => c.Contact)), cancellationToken).ConfigureAwait(false);
        _entries = entries;
        _logger.LogDebug("Phonebook up to date with {Count} contacts", entries.Count);
        if (before is not null && !HaveSameContent(before, entries))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return entries;
    }

    /// <summary>Returns all contacts of the address book, using the delta where possible, and updates the cache.</summary>
    private async Task<IReadOnlyList<CachedDeviceContact>> ReadCurrentContactsAsync(CancellationToken cancellationToken)
    {
        var state = await TryAsync(() => _cache!.GetStateAsync()).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var canDelta = _changeReader!.SupportsDelta
            && state is { IsComplete: true }
            && now - state.LastCheckedDeviceTime < (long)MaxDeltaAge.TotalMilliseconds
            && state.LastCheckedDeviceTime <= now;

        if (canDelta)
        {
            try
            {
                var changes = await _changeReader.ReadChangesAsync(state!.LastUpdatedTimestamp, state.LastCheckedDeviceTime, cancellationToken)
                    .ConfigureAwait(false);
                if (changes.Changed.Count > 0 || changes.DeletedContactIds.Count > 0)
                {
                    var newest = Math.Max(state.LastUpdatedTimestamp, changes.Changed.Select(c => c.LastUpdatedTimestamp).DefaultIfEmpty(0).Max());
                    await _cache!.ApplyChangesAsync(
                        changes.Changed.Select(ToRow).ToList(),
                        changes.DeletedContactIds,
                        new PhonebookCacheState
                        {
                            IsComplete = true,
                            LastUpdatedTimestamp = newest,
                            LastCheckedDeviceTime = changes.DeviceTime
                        }).ConfigureAwait(false);
                    _logger.LogInformation(
                        "Phonebook cache updated: {Changed} changed, {Deleted} deleted",
                        changes.Changed.Count,
                        changes.DeletedContactIds.Count);
                }
                else
                {
                    state.LastCheckedDeviceTime = changes.DeviceTime;
                    await _cache!.ApplyChangesAsync([], [], state).ConfigureAwait(false);
                }

                var rows = await _cache!.GetAllAsync().ConfigureAwait(false);
                return rows.Select(r => new CachedDeviceContact(ToDeviceContact(r), r.ContactId, 0)).ToList();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Reading the changes of the address book failed; reading all contacts instead");
            }
        }

        var (contacts, deviceTime) = await _changeReader!.ReadAllAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _cache!.ReplaceAllAsync(
                contacts.Select(ToRow).ToList(),
                new PhonebookCacheState
                {
                    IsComplete = true,
                    LastUpdatedTimestamp = contacts.Select(c => c.LastUpdatedTimestamp).DefaultIfEmpty(0).Max(),
                    LastCheckedDeviceTime = deviceTime
                }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Writing the phonebook cache failed");
        }

        return contacts;
    }

    private void StartBackgroundRefresh()
    {
        lock (_refreshGate)
        {
            if (_backgroundRefresh is { IsCompleted: false })
            {
                return;
            }

            _backgroundRefresh = Task.Run(RefreshInBackgroundAsync);
        }
    }

    private async Task RefreshInBackgroundAsync()
    {
        try
        {
            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!_reader.HasAccess)
                {
                    await ClearCacheAsync().ConfigureAwait(false);
                    if (_entries is not null)
                    {
                        _entries = null;
                        Changed?.Invoke(this, EventArgs.Empty);
                    }

                    return;
                }

                await RefreshFromAddressBookAsync(CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Updating the phonebook in the background failed");
        }
    }

    private async Task ClearWithoutAccessAsync()
    {
        var hadEntries = _entries is not null;
        _entries = null;
        if (UsesCache)
        {
            await ClearCacheAsync().ConfigureAwait(false);
        }

        if (hadEntries)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task ClearCacheAsync()
    {
        _cacheLoaded = false;
        try
        {
            if (await _cache!.GetStateAsync().ConfigureAwait(false) is not null)
            {
                await _cache.ClearAsync().ConfigureAwait(false);
                _logger.LogInformation("Phonebook cache cleared because the contacts permission is missing");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Clearing the phonebook cache failed");
        }
    }

    private void StartObserving()
    {
        if (_observation is not null)
        {
            return;
        }

        _observation = _changeReader!.ObserveChanges(OnAddressBookChanged);
    }

    private void OnAddressBookChanged()
    {
        CancellationTokenSource cts;
        lock (_refreshGate)
        {
            _debounce?.Cancel();
            _debounce = cts = new CancellationTokenSource();
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(ObserverDebounce, cts.Token).ConfigureAwait(false);
                StartBackgroundRefresh();
            }
            catch (OperationCanceledException)
            {
                // A newer change replaced this one.
            }
        });
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _observation?.Dispose();
        _observation = null;
        _debounce?.Cancel();
    }

    private static async Task<T?> TryAsync<T>(Func<Task<T?>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch
        {
            return default;
        }
    }

    private static PhonebookCacheEntry ToRow(CachedDeviceContact contact) => new()
    {
        LookupKey = contact.Contact.DeviceContactId,
        ContactId = contact.ContactId,
        DisplayName = contact.Contact.DisplayName,
        PhoneNumbersJson = JsonSerializer.Serialize(contact.Contact.PhoneNumbers),
        PhotoUri = contact.Contact.PhotoUri
    };

    private static DeviceContact ToDeviceContact(PhonebookCacheEntry row)
    {
        IReadOnlyList<string> numbers;
        try
        {
            numbers = JsonSerializer.Deserialize<List<string>>(row.PhoneNumbersJson) ?? [];
        }
        catch (JsonException)
        {
            numbers = [];
        }

        return new DeviceContact(row.LookupKey, row.DisplayName, numbers, null, row.PhotoUri);
    }

    private static bool HaveSameContent(IReadOnlyList<PhonebookEntry> left, IReadOnlyList<PhonebookEntry> right) =>
        left.Count == right.Count
        && left.Zip(right).All(pair =>
            pair.First.Id == pair.Second.Id
            && pair.First.DisplayName == pair.Second.DisplayName
            && pair.First.PhotoUri == pair.Second.PhotoUri
            && pair.First.PhoneNumbers.SequenceEqual(pair.Second.PhoneNumbers, StringComparer.Ordinal));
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

        // The next read goes to the address book, so the own change shows at once instead of the cached copy.
        _reloadFromDevice = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
