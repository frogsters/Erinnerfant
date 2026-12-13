using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// The swipes of the whole window (issue #78): the platform feeds its touches in, subscribers such as the start page get the
/// recognized swipes. Handlers run guarded, so a failing navigation is logged and never breaks the touch handling.
/// </summary>
public sealed class HorizontalSwipeService : IHorizontalSwipeSource, IHorizontalSwipeInput
{
    private readonly HorizontalSwipeDetector _detector;
    private readonly ILogger<HorizontalSwipeService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HorizontalSwipeService"/> class.
    /// </summary>
    public HorizontalSwipeService(ILogger<HorizontalSwipeService> logger, HorizontalSwipeDetector? detector = null)
    {
        _logger = logger;
        _detector = detector ?? new HorizontalSwipeDetector();
    }

    /// <inheritdoc />
    public event EventHandler<HorizontalSwipeDirection>? Swiped;

    /// <inheritdoc />
    public void Feed(TouchPhase phase, double x, double y, long timestampMilliseconds)
    {
        if (_detector.Feed(phase, x, y, timestampMilliseconds) is { } direction)
        {
            Raise(direction);
        }
    }

    private void Raise(HorizontalSwipeDirection direction)
    {
        foreach (var handler in Swiped?.GetInvocationList().Cast<EventHandler<HorizontalSwipeDirection>>() ?? [])
        {
            try
            {
                handler(this, direction);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                _logger.LogError(ex, "Handling the swipe {Direction} failed", direction);
            }
        }
    }
}
