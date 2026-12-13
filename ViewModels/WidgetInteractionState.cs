using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The unified interaction pattern of every interactive widget and tile (issues #24 and #25): a tap runs the main
/// action, a long press opens the secondary actions, offered also by a small fixed three-dot button, and widgets
/// with horizontal navigation show semi-transparent edge arrows only while they are being used. The
/// <see cref="Mode"/> (issue #76) decides whether the three-dot button is shown and whether a long press opens the
/// actions or counts as a tap.
/// </summary>
/// <remarks>
/// Free of MAUI types, so the rules are unit-tested. Timer callbacks are passed to the dispatcher given to the
/// constructor, so all properties change on the UI thread.
/// </remarks>
public sealed partial class WidgetInteractionState : ObservableObject, IDisposable
{
    /// <summary>How long a finger has to rest on the widget for the secondary actions.</summary>
    public static readonly TimeSpan DefaultLongPressDuration = TimeSpan.FromMilliseconds(500);

    /// <summary>How long the edge arrows stay after the last interaction.</summary>
    public static readonly TimeSpan DefaultArrowsHideDelay = TimeSpan.FromSeconds(3);

    /// <summary>Finger movement in device-independent units that turns a press into a swipe instead of a long press.</summary>
    public const double MoveTolerance = 12;

    private readonly TimeProvider _timeProvider;
    private readonly Action<Action> _dispatch;
    private readonly TimeSpan _longPressDuration;
    private readonly TimeSpan _arrowsHideDelay;
    private ITimer? _longPressTimer;
    private ITimer? _hideTimer;
    private (double X, double Y)? _pressedAt;
    private bool _longPressFired;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AreArrowsVisible), nameof(IsPreviousArrowVisible), nameof(IsNextArrowVisible))]
    private bool supportsNavigation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverlayButtonVisible))]
    private bool hasSecondaryActions;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverlayButtonVisible), nameof(LongPressActsAsTap))]
    private InteractionMode mode = InteractionMode.Both;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AreArrowsVisible), nameof(IsPreviousArrowVisible), nameof(IsNextArrowVisible))]
    private bool isInteracting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPreviousArrowVisible))]
    private bool canGoPrevious = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNextArrowVisible))]
    private bool canGoNext = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="WidgetInteractionState"/> class.
    /// </summary>
    /// <param name="timeProvider">Clock of the long press and of hiding the arrows.</param>
    /// <param name="dispatch">Runs timer callbacks on the UI thread; inline if <c>null</c>.</param>
    /// <param name="longPressDuration">Overrides <see cref="DefaultLongPressDuration"/>.</param>
    /// <param name="arrowsHideDelay">Overrides <see cref="DefaultArrowsHideDelay"/>.</param>
    public WidgetInteractionState(
        TimeProvider timeProvider,
        Action<Action>? dispatch = null,
        TimeSpan? longPressDuration = null,
        TimeSpan? arrowsHideDelay = null)
    {
        _timeProvider = timeProvider;
        _dispatch = dispatch ?? (action => action());
        _longPressDuration = longPressDuration ?? DefaultLongPressDuration;
        _arrowsHideDelay = arrowsHideDelay ?? DefaultArrowsHideDelay;
    }

    /// <summary>Raised when a finger rested long enough on a widget with secondary actions.</summary>
    public event EventHandler? LongPressed;

    /// <summary>Gets a value indicating whether the edge arrows are shown: only while the widget is being used.</summary>
    public bool AreArrowsVisible => SupportsNavigation && IsInteracting;

    /// <summary>Gets a value indicating whether the left arrow is shown.</summary>
    public bool IsPreviousArrowVisible => AreArrowsVisible && CanGoPrevious;

    /// <summary>Gets a value indicating whether the right arrow is shown, e.g. not on today.</summary>
    public bool IsNextArrowVisible => AreArrowsVisible && CanGoNext;

    /// <summary>
    /// Gets a value indicating whether the three-dot button is shown: whenever secondary actions exist and the mode shows
    /// the button, independent of interaction and swipes, at its fixed place bottom right.
    /// </summary>
    public bool IsOverlayButtonVisible => HasSecondaryActions && InteractionModePolicy.ShowsMoreButton(Mode);

    /// <summary>Gets a value indicating whether a long press runs the main action instead of opening the secondary actions.</summary>
    public bool LongPressActsAsTap => !InteractionModePolicy.OpensMenuOnLongPress(Mode);

    /// <summary>
    /// Gets what a long press runs: the <paramref name="primary"/> target if the mode counts it as a tap, otherwise the
    /// <paramref name="secondary"/> one.
    /// </summary>
    public T? LongPressTarget<T>(T? primary, T? secondary)
        where T : class => LongPressActsAsTap ? primary : secondary;

    /// <summary>A finger touched the widget at the given position.</summary>
    public void Press(double x, double y)
    {
        _longPressFired = false;
        _pressedAt = (x, y);
        Activate();
        CancelLongPress();
        if (HasSecondaryActions)
        {
            _longPressTimer = _timeProvider.CreateTimer(_ => _dispatch(OnLongPressDue), null, _longPressDuration, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>The finger moved; a noticeable movement is a swipe, never a long press.</summary>
    public void Move(double x, double y)
    {
        if (_pressedAt is { } start && Math.Max(Math.Abs(x - start.X), Math.Abs(y - start.Y)) > MoveTolerance)
        {
            CancelLongPress();
            _pressedAt = null;
        }
    }

    /// <summary>The finger left the widget.</summary>
    public void Release()
    {
        CancelLongPress();
        _pressedAt = null;
    }

    /// <summary>A swipe or an arrow navigated; keeps the arrows shown for a while.</summary>
    public void Navigated()
    {
        CancelLongPress();
        _pressedAt = null;
        Activate();
    }

    /// <summary>
    /// Gets a value indicating whether a tap runs the main action; not the tap ending a long press. A tap also ends
    /// a pending long press, in case the platform reports no pointer release.
    /// </summary>
    public bool TryTakeTap()
    {
        CancelLongPress();
        _pressedAt = null;
        if (_longPressFired)
        {
            _longPressFired = false;
            return false;
        }

        Activate();
        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CancelLongPress();
        _hideTimer?.Dispose();
        _hideTimer = null;
    }

    private void Activate()
    {
        IsInteracting = true;
        _hideTimer?.Dispose();
        _hideTimer = _timeProvider.CreateTimer(_ => _dispatch(() => IsInteracting = false), null, _arrowsHideDelay, Timeout.InfiniteTimeSpan);
    }

    private void OnLongPressDue()
    {
        if (_pressedAt is null || !HasSecondaryActions)
        {
            return;
        }

        _pressedAt = null;
        _longPressFired = true;
        LongPressed?.Invoke(this, EventArgs.Empty);
    }

    private void CancelLongPress()
    {
        _longPressTimer?.Dispose();
        _longPressTimer = null;
    }
}
