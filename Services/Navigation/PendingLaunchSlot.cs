namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Thread-safe slot for the one request a notification tap hands to the UI, which opens it once the shell is shown and
/// unlocked: the id of a call or a card. A newer request replaces an older one, and a request is taken only once.
/// </summary>
public sealed class PendingLaunchSlot
{
    private readonly object _gate = new();
    private Guid? _pending;

    /// <summary>Gets a value indicating whether a request is waiting to be opened.</summary>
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

    /// <summary>Stores the request, replacing a waiting one.</summary>
    /// <param name="id">The id of the call or card to open; not empty.</param>
    public void Set(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A request id is required.", nameof(id));
        }

        lock (_gate)
        {
            _pending = id;
        }
    }

    /// <summary>Takes the waiting request, so it is opened only once.</summary>
    /// <param name="id">The id of the request, or <see cref="Guid.Empty"/> without one.</param>
    /// <returns><c>true</c> if a request was waiting.</returns>
    public bool TryTake(out Guid id)
    {
        lock (_gate)
        {
            id = _pending ?? Guid.Empty;
            _pending = null;
            return id != Guid.Empty;
        }
    }
}
