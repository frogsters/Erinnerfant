using Erinnerfant.Models;
using Erinnerfant.Services.Calls;

namespace Erinnerfant.Tests;

/// <summary>Call history with settable entries and access.</summary>
internal sealed class FakeCallHistory : ICallHistory
{
    public bool IsSupported { get; set; } = true;

    public bool HasAccess { get; set; } = true;

    public List<CallLogEntry> Entries { get; } = new();

    public int? LastMaxCount { get; private set; }

    public Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        LastMaxCount = maxCount;
        return Task.FromResult<IReadOnlyList<CallLogEntry>>(
            Entries.OrderByDescending(e => e.TimestampUtc).Take(maxCount).ToList());
    }
}

/// <summary>Records shown and cancelled notifications.</summary>
internal sealed class FakeCallNotificationService : ICallNotificationService
{
    public bool CanNotify { get; set; } = true;

    public bool ThrowOnShow { get; set; }

    public List<(CallRecord Call, string CallerName)> Shown { get; } = new();

    public List<Guid> Cancelled { get; } = new();

    public Task ShowCallNoteRequestAsync(CallRecord call, string callerName)
    {
        if (ThrowOnShow)
        {
            throw new InvalidOperationException("Notification failed.");
        }

        Shown.Add((call, callerName));
        return Task.CompletedTask;
    }

    public void Cancel(Guid callRecordId) => Cancelled.Add(callRecordId);
}

/// <summary>Call tracking state in memory.</summary>
internal sealed class FakeCallTrackingStore : ICallTrackingStore
{
    public CallSession? Session { get; set; }

    public List<CallLogEntry> History { get; } = new();

    public CallSession? LoadSession() => Session is null ? null : Session with { };

    public void SaveSession(CallSession? session) => Session = session is null ? null : session with { };

    public IReadOnlyList<CallLogEntry> LoadHistory() => History.ToList();

    public void SaveHistory(IReadOnlyList<CallLogEntry> calls)
    {
        History.Clear();
        History.AddRange(calls);
    }
}

/// <summary>Call detection access with settable state.</summary>
internal sealed class FakeCallDetectionAccess : ICallDetectionAccess
{
    public bool IsSupported { get; set; } = true;

    public bool CanTrackCallState { get; set; } = true;

    public bool IsCallScreeningRoleHeld { get; set; }

    public bool GrantRoleOnRequest { get; set; } = true;

    public int RoleRequests { get; private set; }

    public Task<bool> RequestCallStateAccessAsync() => Task.FromResult(CanTrackCallState);

    public Task<bool> RequestCallScreeningRoleAsync()
    {
        RoleRequests++;
        IsCallScreeningRoleHeld |= GrantRoleOnRequest;
        return Task.FromResult(IsCallScreeningRoleHeld);
    }
}
