namespace Erinnerfant.Services.Calls;

/// <summary>
/// Thread-safe default <see cref="IPendingCallNoteCoordinator"/>.
/// </summary>
public sealed class PendingCallNoteCoordinator : IPendingCallNoteCoordinator
{
    private readonly object _gate = new();
    private Guid? _pending;

    /// <inheritdoc />
    public event EventHandler? CallNoteRequested;

    /// <inheritdoc />
    public bool HasPending
    {
        get
        {
            lock (_gate)
            {
                return _pending is not null;
            }
        }
    }

    /// <inheritdoc />
    public void Request(Guid callRecordId)
    {
        if (callRecordId == Guid.Empty)
        {
            throw new ArgumentException("A call record id is required.", nameof(callRecordId));
        }

        lock (_gate)
        {
            _pending = callRecordId;
        }

        CallNoteRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool TryTake(out Guid callRecordId)
    {
        lock (_gate)
        {
            callRecordId = _pending ?? Guid.Empty;
            _pending = null;
            return callRecordId != Guid.Empty;
        }
    }
}
