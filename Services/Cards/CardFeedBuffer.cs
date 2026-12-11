using Erinnerfant.Models;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Scroll buffering of the card feed (issue #24): while the user scrolls, newly arriving cards are not inserted live,
/// so nothing jumps under the finger. The latest card list is held back and shown at once after
/// <see cref="DefaultQuietDelay"/> without scrolling.
/// </summary>
/// <remarks>
/// Free of MAUI types, so the rules are unit-tested. Timer callbacks are passed to the dispatcher given to the
/// constructor, so events are raised on the UI thread.
/// </remarks>
public sealed class CardFeedBuffer : IDisposable
{
    /// <summary>How long scrolling has to rest before held-back cards are shown.</summary>
    public static readonly TimeSpan DefaultQuietDelay = TimeSpan.FromSeconds(1.5);

    private readonly TimeProvider _timeProvider;
    private readonly Action<Action> _dispatch;
    private readonly TimeSpan _quietDelay;
    private ITimer? _quietTimer;
    private IReadOnlyList<ProactiveCard>? _pending;
    private bool _isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="CardFeedBuffer"/> class.
    /// </summary>
    /// <param name="timeProvider">Clock of the scroll inactivity.</param>
    /// <param name="dispatch">Runs timer callbacks on the UI thread; inline if <c>null</c>.</param>
    /// <param name="quietDelay">Overrides <see cref="DefaultQuietDelay"/>.</param>
    public CardFeedBuffer(TimeProvider timeProvider, Action<Action>? dispatch = null, TimeSpan? quietDelay = null)
    {
        _timeProvider = timeProvider;
        _dispatch = dispatch ?? (action => action());
        _quietDelay = quietDelay ?? DefaultQuietDelay;
    }

    /// <summary>Raised with the card list to show: right away, or once scrolling stopped.</summary>
    public event EventHandler<IReadOnlyList<ProactiveCard>>? Flushed;

    /// <summary>Raised when scrolling starts (<c>true</c>) or stopped (<c>false</c>).</summary>
    public event EventHandler<bool>? ScrollingChanged;

    /// <summary>Gets a value indicating whether the user is scrolling.</summary>
    public bool IsScrolling { get; private set; }

    /// <summary>Gets a value indicating whether a card list is held back until scrolling stops.</summary>
    public bool HasPending => _pending is not null;

    /// <summary>Offers the current card list: shown right away, or held back while scrolling; the latest list wins.</summary>
    public void Submit(IReadOnlyList<ProactiveCard> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);
        if (IsScrolling)
        {
            _pending = cards;
            return;
        }

        Flushed?.Invoke(this, cards);
    }

    /// <summary>The user scrolled; restarts the inactivity countdown.</summary>
    public void NotifyScrolled()
    {
        if (_isDisposed)
        {
            return;
        }

        if (!IsScrolling)
        {
            IsScrolling = true;
            ScrollingChanged?.Invoke(this, true);
        }

        _quietTimer?.Dispose();
        _quietTimer = _timeProvider.CreateTimer(_ => _dispatch(OnQuiet), null, _quietDelay, Timeout.InfiniteTimeSpan);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        _quietTimer?.Dispose();
        _quietTimer = null;
        _pending = null;
    }

    private void OnQuiet()
    {
        if (_isDisposed || !IsScrolling)
        {
            return;
        }

        IsScrolling = false;
        _quietTimer?.Dispose();
        _quietTimer = null;

        var pending = _pending;
        _pending = null;
        if (pending is not null)
        {
            Flushed?.Invoke(this, pending);
        }

        ScrollingChanged?.Invoke(this, false);
    }
}
