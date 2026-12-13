using Erinnerfant.Services.Navigation;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Thread-safe default <see cref="IPendingCardLaunchCoordinator"/>.
/// </summary>
public sealed class PendingCardLaunchCoordinator : IPendingCardLaunchCoordinator
{
    private readonly PendingLaunchSlot _pending = new();

    /// <inheritdoc />
    public event EventHandler? CardLaunchRequested;

    /// <inheritdoc />
    public bool HasPending => _pending.HasPending;

    /// <inheritdoc />
    public void Request(Guid cardId)
    {
        _pending.Set(cardId);
        CardLaunchRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool TryTake(out Guid cardId) => _pending.TryTake(out cardId);
}
