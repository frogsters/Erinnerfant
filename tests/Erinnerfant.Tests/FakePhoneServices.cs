using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;

namespace Erinnerfant.Tests;

/// <summary>Address book writer keeping the contacts in memory (issue #97).</summary>
internal sealed class FakeDeviceContactWriter : IDeviceContactWriter
{
    public bool IsSupported { get; set; } = true;

    public bool HasWriteAccess { get; set; } = true;

    public bool ThrowOnWrite { get; set; }

    public Dictionary<string, PhonebookContactDetails> Stored { get; } = new(StringComparer.Ordinal);

    public List<(string Name, IReadOnlyList<string> Numbers)> Created { get; } = new();

    public List<(string Id, PhonebookEditPlan Plan)> Applied { get; } = new();

    public List<string> Deleted { get; } = new();

    public Task<PhonebookContactDetails?> ReadDetailsAsync(string contactId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Stored.GetValueOrDefault(contactId));

    public Task<string> CreateAsync(string displayName, IReadOnlyList<string> numbers, CancellationToken cancellationToken = default)
    {
        ThrowIfWanted();
        Created.Add((displayName, numbers));
        var id = $"new-{Created.Count}";
        Stored[id] = new PhonebookContactDetails(id, displayName, numbers.Select((n, i) => new PhonebookNumber(1000 + i, n)).ToList());
        return Task.FromResult(id);
    }

    public Task ApplyAsync(string contactId, PhonebookEditPlan plan, CancellationToken cancellationToken = default)
    {
        ThrowIfWanted();
        Applied.Add((contactId, plan));
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(string contactId, CancellationToken cancellationToken = default)
    {
        ThrowIfWanted();
        Deleted.Add(contactId);
        return Task.FromResult(Stored.Remove(contactId));
    }

    private void ThrowIfWanted()
    {
        if (ThrowOnWrite)
        {
            throw new InvalidOperationException("Address book is read-only.");
        }
    }
}

/// <summary>Contact permissions with settable answers.</summary>
internal sealed class FakeContactPermissionService : IContactPermissionService
{
    private readonly FakeDeviceContactReader _reader;
    private readonly FakeDeviceContactWriter _writer;

    public FakeContactPermissionService(FakeDeviceContactReader reader, FakeDeviceContactWriter writer)
    {
        _reader = reader;
        _writer = writer;
    }

    public bool GrantRead { get; set; } = true;

    public bool GrantWrite { get; set; } = true;

    public int ReadRequests { get; private set; }

    public int WriteRequests { get; private set; }

    public Task<bool> RequestAccessAsync()
    {
        ReadRequests++;
        _reader.HasAccess |= GrantRead;
        return Task.FromResult(_reader.HasAccess);
    }

    public Task<bool> RequestWriteAccessAsync()
    {
        WriteRequests++;
        _writer.HasWriteAccess |= GrantWrite;
        return Task.FromResult(_writer.HasWriteAccess);
    }
}
