using Android.Views;
using Erinnerfant.Services.Navigation;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Translates the touches of the Android window into the phases of <see cref="IHorizontalSwipeInput"/> (issue #78). It only
/// observes: the views still receive every touch, so scrolling and buttons keep working.
/// </summary>
internal static class AndroidTouchSwipeObserver
{
    /// <summary>Feeds <paramref name="e"/> to <paramref name="input"/> in device-independent units.</summary>
    public static void Observe(MotionEvent? e, IHorizontalSwipeInput? input, float density)
    {
        if (e is null || input is null || density <= 0)
        {
            return;
        }

        TouchPhase phase;
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                phase = TouchPhase.Down;
                break;
            case MotionEventActions.Move:
                phase = TouchPhase.Move;
                break;
            case MotionEventActions.Up:
                phase = TouchPhase.Up;
                break;
            case MotionEventActions.PointerDown:
            case MotionEventActions.Cancel:
                // A second finger (zoom, two-finger gestures) or a cancelled touch is never a swipe.
                phase = TouchPhase.Cancel;
                break;
            default:
                return;
        }

        input.Feed(phase, e.RawX / density, e.RawY / density, e.EventTime);
    }
}
