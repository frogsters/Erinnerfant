using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Navigation;

/// <summary>The start page that shows the app drawer and moves it with the finger (issue #156).</summary>
public interface IDrawerDragHost
{
    /// <summary>Gets a value indicating whether the drawer is open.</summary>
    bool IsDrawerOpen { get; }

    /// <summary>Gets a value indicating whether the drawer may be moved now: apps are offered and no overlay or action sheet is open.</summary>
    bool CanMoveDrawer { get; }

    /// <summary>Gets the width of the drawer in device-independent units.</summary>
    double DrawerWidth { get; }

    /// <summary>Gets a value indicating whether the drawer slides instead of jumping when animations are switched off.</summary>
    bool AnimationsEnabled { get; }

    /// <summary>The drawer starts following the finger.</summary>
    void BeginDrawerDrag();

    /// <summary>The finger moved; <paramref name="progress"/> runs from 0 (closed) to 1 (open).</summary>
    void MoveDrawer(double progress);

    /// <summary>The finger was lifted or the touch cancelled; the drawer slides to <paramref name="open"/>.</summary>
    void EndDrawerDrag(bool open);
}

/// <summary>
/// Turns the touches of the window into the drag of the app drawer (issue #156). The platform feeds every touch and asks
/// whether the views may still receive it: once the drawer follows the finger, the rest of the touch stays with the
/// drawer, so no tap, long press or scrolling follows. Without a registered host nothing is intercepted.
/// </summary>
public interface IDrawerDragInput
{
    /// <summary>Gets a value indicating whether a start page follows the drag.</summary>
    bool HasHost { get; }

    /// <summary>
    /// Feeds one touch event before the views receive it. Returns <c>true</c> when the drawer took the touch and the views
    /// must not receive this event; <paramref name="dragStarted"/> is <c>true</c> on the event that starts the drag, so the
    /// platform can cancel the touch for the views beneath.
    /// </summary>
    bool Feed(TouchPhase phase, double x, double y, long timestampMilliseconds, out bool dragStarted);

    /// <summary>Registers the start page while it is shown.</summary>
    void Attach(IDrawerDragHost host);

    /// <summary>Unregisters the start page when it is left.</summary>
    void Detach(IDrawerDragHost host);
}

/// <inheritdoc cref="IDrawerDragInput"/>
public sealed class DrawerDragController : IDrawerDragInput
{
    private readonly DrawerSwipeDrag _drag = new();
    private readonly ILogger<DrawerDragController> _logger;
    private IDrawerDragHost? _host;
    private bool _intercepting;

    /// <summary>Initializes a new instance of the <see cref="DrawerDragController"/> class.</summary>
    public DrawerDragController(ILogger<DrawerDragController> logger) => _logger = logger;

    /// <inheritdoc />
    public bool HasHost => _host is not null;

    /// <inheritdoc />
    public void Attach(IDrawerDragHost host) => _host = host;

    /// <inheritdoc />
    public void Detach(IDrawerDragHost host)
    {
        if (ReferenceEquals(_host, host))
        {
            _host = null;
            _intercepting = false;
            _drag.Cancel();
        }
    }

    /// <inheritdoc />
    public bool Feed(TouchPhase phase, double x, double y, long timestampMilliseconds, out bool dragStarted)
    {
        dragStarted = false;
        if (_host is not { } host)
        {
            return false;
        }

        try
        {
            switch (phase)
            {
                case TouchPhase.Down:
                    _intercepting = false;
                    _drag.Press(x, y, x, timestampMilliseconds, host.IsDrawerOpen, host.CanMoveDrawer, host.DrawerWidth);
                    return false;

                case TouchPhase.Move:
                    if (_intercepting)
                    {
                        _drag.Move(x, y, timestampMilliseconds);
                        host.MoveDrawer(_drag.Progress);
                        return true;
                    }

                    if (_drag.Move(x, y, timestampMilliseconds) == DrawerDragState.Dragging)
                    {
                        _intercepting = true;
                        dragStarted = true;
                        host.BeginDrawerDrag();
                        host.MoveDrawer(_drag.Progress);
                        return true;
                    }

                    return false;

                case TouchPhase.Up:
                    if (!_intercepting)
                    {
                        _drag.Cancel();
                        return false;
                    }

                    _intercepting = false;
                    var startedOpen = _drag.StartedOpen;
                    var open = _drag.Release(x, timestampMilliseconds) ?? startedOpen;
                    host.EndDrawerDrag(open);
                    return true;

                case TouchPhase.Cancel:
                    var wasIntercepting = _intercepting;
                    _intercepting = false;
                    if (wasIntercepting)
                    {
                        var returnOpen = _drag.StartedOpen;
                        _drag.Cancel();
                        host.EndDrawerDrag(returnOpen);
                    }
                    else
                    {
                        _drag.Cancel();
                    }

                    return wasIntercepting;

                default:
                    return _intercepting;
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _logger.LogError(ex, "Following the touch for the app drawer failed");
            _intercepting = false;
            _drag.Cancel();
            return false;
        }
    }
}
