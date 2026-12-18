using Android.Content;
using Android.Views;
using Erinnerfant.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace Erinnerfant.Platforms.Android.Controls;

/// <summary>
/// Android handler of <see cref="TaskSwipeHost"/> (issue #152). Its platform view sees every touch in
/// <see cref="TaskSwipeLayout.DispatchTouchEvent"/> before the children do, so the swipe works wherever on the card the
/// finger starts. Once the card is dragged, the children get a cancel so no tap or long press follows, and the scrolling
/// page is told not to intercept the rest of the touch.
/// </summary>
public sealed class TaskSwipeHostHandler : ContentViewHandler
{
    /// <inheritdoc />
    protected override ContentViewGroup CreatePlatformView()
    {
        var layout = new TaskSwipeLayout(Context)
        {
            CrossPlatformLayout = VirtualView
        };
        layout.SetClipChildren(false);
        return layout;
    }
}

/// <summary>Platform view of <see cref="TaskSwipeHost"/> that follows the touches dispatched through it.</summary>
internal sealed class TaskSwipeLayout : ContentViewGroup
{
    private bool _dragging;
    private bool _childrenCancelled;

    public TaskSwipeLayout(Context context)
        : base(context)
    {
    }

    private TaskSwipeHost? Host => CrossPlatformLayout as TaskSwipeHost;

    private float Density
    {
        get
        {
            var density = Resources?.DisplayMetrics?.Density ?? 1f;
            return density > 0 ? density : 1f;
        }
    }

    /// <inheritdoc />
    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        if (e is null || Host is not { } host)
        {
            return base.DispatchTouchEvent(e);
        }

        var density = Density;
        var x = e.GetX() / density;
        var y = e.GetY() / density;

        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                _dragging = false;
                _childrenCancelled = false;
                host.TouchDown(x, y, e.RawX / density);
                return base.DispatchTouchEvent(e);

            case MotionEventActions.Move:
                if (!_dragging)
                {
                    _dragging = host.TouchMove(x, y);
                    if (_dragging)
                    {
                        Parent?.RequestDisallowInterceptTouchEvent(true);
                        CancelChildren(e);
                        return true;
                    }

                    return base.DispatchTouchEvent(e);
                }

                host.TouchMove(x, y);
                return true;

            case MotionEventActions.Up:
                if (_dragging)
                {
                    _dragging = false;
                    host.TouchUp(x, y);
                    Parent?.RequestDisallowInterceptTouchEvent(false);
                    return true;
                }

                host.TouchCancel();
                return base.DispatchTouchEvent(e);

            case MotionEventActions.Cancel:
                var wasDragging = _dragging;
                _dragging = false;
                host.TouchCancel();
                Parent?.RequestDisallowInterceptTouchEvent(false);
                return wasDragging || base.DispatchTouchEvent(e);

            case MotionEventActions.PointerDown:
                if (_dragging)
                {
                    return true;
                }

                host.TouchCancel();
                return base.DispatchTouchEvent(e);

            default:
                return _dragging || base.DispatchTouchEvent(e);
        }
    }

    private void CancelChildren(MotionEvent e)
    {
        if (_childrenCancelled)
        {
            return;
        }

        _childrenCancelled = true;
        var cancel = MotionEvent.Obtain(e);
        if (cancel is null)
        {
            return;
        }

        cancel.Action = MotionEventActions.Cancel;
        base.DispatchTouchEvent(cancel);
        cancel.Recycle();
    }
}
