#if ANDROID
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
using Microsoft.Extensions.Logging;
#endif

namespace Erinnerfant.Controls;

/// <summary>
/// Offers the actions menu of a start page tile to screen readers as a named accessibility action (issue #76), so
/// TalkBack reaches it in every interaction mode, even where the three-dot button is hidden or a long press is no
/// gesture a user of the screen reader can make. Without a platform view, or off Android, it does nothing.
/// </summary>
internal sealed class AccessibilityActionBinding : IDisposable
{
    private readonly VisualElement _element;
    private readonly string _label;
    private readonly Func<bool> _isAvailable;
    private readonly Func<bool> _perform;
#if ANDROID
    private Android.Views.View? _view;
    private int _actionId = -1;
#endif

    /// <summary>
    /// Initializes a new instance of the <see cref="AccessibilityActionBinding"/> class.
    /// </summary>
    /// <param name="element">The tile whose platform view carries the action.</param>
    /// <param name="label">The announced name of the action.</param>
    /// <param name="isAvailable">Whether the tile has actions to open right now.</param>
    /// <param name="perform">Opens the actions menu; returns whether it did.</param>
    public AccessibilityActionBinding(VisualElement element, string label, Func<bool> isAvailable, Func<bool> perform)
    {
        _element = element;
        _label = label;
        _isAvailable = isAvailable;
        _perform = perform;
        _element.HandlerChanging += OnHandlerChanging;
        _element.HandlerChanged += OnHandlerChanged;
        Refresh();
    }

    /// <summary>Adds or removes the action to match <c>isAvailable</c>; call when the tile's actions change.</summary>
    public void Refresh()
    {
#if ANDROID
        try
        {
            Remove();
            _view = _element.Handler?.PlatformView as Android.Views.View;
            if (_view is not null && _isAvailable())
            {
                _actionId = ViewCompat.AddAccessibilityAction(_view, _label, new PerformCommand(_perform));
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // An accessibility extra must never break the start page.
            Log(ex);
        }
#endif
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _element.HandlerChanging -= OnHandlerChanging;
        _element.HandlerChanged -= OnHandlerChanged;
#if ANDROID
        Remove();
#endif
    }

    private void OnHandlerChanging(object? sender, HandlerChangingEventArgs e)
    {
#if ANDROID
        Remove();
#endif
    }

    private void OnHandlerChanged(object? sender, EventArgs e) => Refresh();

#if ANDROID
    private void Remove()
    {
        if (_view is not null && _actionId != -1)
        {
            ViewCompat.RemoveAccessibilityAction(_view, _actionId);
        }

        _actionId = -1;
        _view = null;
    }

    private void Log(Exception ex) =>
        _element.Handler?.MauiContext?.Services.GetService<ILoggerFactory>()?
            .CreateLogger<AccessibilityActionBinding>()
            .LogWarning(ex, "Adding the accessibility action failed");

    private sealed class PerformCommand(Func<bool> perform) : Java.Lang.Object, IAccessibilityViewCommand
    {
        public bool Perform(Android.Views.View? view, AccessibilityViewCommandCommandArguments? arguments) => perform();
    }
#endif
}
