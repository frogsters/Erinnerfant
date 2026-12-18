using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Tests;

/// <summary>Contact book with fixed contents that records saves and deletes.</summary>
internal sealed class FakeContactBookService : IContactBookService
{
    public event EventHandler? Changed;

    public ContactBookContents Contents { get; set; } = ContactBookContents.Empty;

    public Dictionary<string, ContactBookContactDetails> Details { get; } = new(StringComparer.Ordinal);

    public List<bool> Requested { get; } = new();

    public List<(string? Id, ContactBookDraft Draft)> Saved { get; } = new();

    public List<string> Deleted { get; } = new();

    public ContactBookSaveResult SaveResult { get; set; } = new(ContactBookChangeStatus.Done);

    public ContactBookChangeStatus DeleteResult { get; set; } = ContactBookChangeStatus.Done;

    public bool IsAddressBookSupported { get; set; } = true;

    public bool CanEdit { get; set; } = true;

    public bool HasReadAccess { get; set; } = true;

    public bool GrantRead { get; set; } = true;

    public Task<bool> RequestReadAccessAsync()
    {
        HasReadAccess = GrantRead;
        return Task.FromResult(GrantRead);
    }

    public Task<ContactBookContents> GetStoredAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Contents with { Others = [] });

    public Task<ContactBookContents> GetAsync(bool includeOthers, bool refresh, CancellationToken cancellationToken = default)
    {
        Requested.Add(includeOthers);
        return Task.FromResult(includeOthers ? Contents : Contents with { Others = [] });
    }

    public Task<ContactBookContactDetails?> GetDetailsAsync(string deviceContactId) =>
        Task.FromResult(Details.GetValueOrDefault(deviceContactId));

    public Task<ContactBookSaveResult> SaveAsync(string? deviceContactId, ContactBookDraft draft)
    {
        Saved.Add((deviceContactId, draft));
        return Task.FromResult(SaveResult);
    }

    public Task<ContactBookChangeStatus> DeleteAsync(string deviceContactId)
    {
        Deleted.Add(deviceContactId);
        return Task.FromResult(DeleteResult);
    }

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
