using Erinnerfant.Services.Navigation;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Thread-safe default <see cref="IPendingCallNoteCoordinator"/>.
/// </summary>
public sealed class PendingCallNoteCoordinator : IPendingCallNoteCoordinator
{
    private readonly PendingLaunchSlot _pending = new();

    /// <inheritdoc />
    public event EventHandler? CallNoteRequested;

    /// <inheritdoc />
    public bool HasPending => _pending.HasPending;

    /// <inheritdoc />
    public void Request(Guid callRecordId)
    {
        _pending.Set(callRecordId);
        CallNoteRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool TryTake(out Guid callRecordId) => _pending.TryTake(out callRecordId);
}
