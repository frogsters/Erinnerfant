namespace Erinnerfant.Services.Phone;

/// <summary>
/// Hands a dialing request of another app or a <c>tel:</c> link over to the phone page, which shows the number on its dialpad
/// (issue #97).
/// </summary>
public interface IPendingDialCoordinator
{
    /// <summary>Raised when a request was made; may be raised on any thread.</summary>
    event EventHandler? DialRequested;

    /// <summary>Gets a value indicating whether a request is waiting to be shown.</summary>
    bool HasPending { get; }

    /// <summary>Requests to show the dialpad with <paramref name="number"/>; a newer request replaces an older one.</summary>
    /// <param name="number">The number to show; empty for an empty dialpad.</param>
    void Request(string number);

    /// <summary>Takes the waiting request, so it is shown only once.</summary>
    /// <returns><c>true</c> if a request was waiting.</returns>
    bool TryTake(out string number);
}

/// <summary>Thread-safe default <see cref="IPendingDialCoordinator"/>.</summary>
public sealed class PendingDialCoordinator : IPendingDialCoordinator
{
    private readonly object _gate = new();
    private string? _pending;

    /// <inheritdoc />
    public event EventHandler? DialRequested;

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
    public void Request(string number)
    {
        lock (_gate)
        {
            _pending = DialRequest.ToDialpadText(number);
        }

        DialRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool TryTake(out string number)
    {
        lock (_gate)
        {
            number = _pending ?? string.Empty;
            var had = _pending is not null;
            _pending = null;
            return had;
        }
    }
}
