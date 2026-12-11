using Erinnerfant.Models;
using Erinnerfant.Services.Calls;

namespace Erinnerfant.Tests;

/// <summary>Call log with settable entries and access.</summary>
internal sealed class FakeCallLogReader : ICallLogReader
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

/// <summary>Records whether the background check is scheduled.</summary>
internal sealed class FakeCallMonitorScheduler : ICallMonitorScheduler
{
    public bool? IsScheduled { get; private set; }

    public void Schedule() => IsScheduled = true;

    public void Cancel() => IsScheduled = false;
}
