namespace Erinnerfant.Controls;

/// <summary>
/// The context menu of a start page item (issue #29), placed in the layout directly beneath the item so it opens right
/// where the senior tapped instead of as a sheet at the bottom. It appears with a short, gentle reveal.
/// </summary>
public sealed class AnchoredMenuPanel : Border
{
    /// <summary>Identifies the <see cref="IsOpen"/> property.</summary>
    public static readonly BindableProperty IsOpenProperty =
        BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(AnchoredMenuPanel), false, propertyChanged: OnIsOpenChanged);

    /// <summary>Identifies the <see cref="IsAnimated"/> property.</summary>
    public static readonly BindableProperty IsAnimatedProperty =
        BindableProperty.Create(nameof(IsAnimated), typeof(bool), typeof(AnchoredMenuPanel), true);

    private const uint RevealMilliseconds = 180;
    private const double RevealOffset = -8;

    /// <summary>
    /// Initializes a new instance of the <see cref="AnchoredMenuPanel"/> class.
    /// </summary>
    public AnchoredMenuPanel()
    {
        IsVisible = false;
    }

    /// <summary>Gets or sets a value indicating whether the menu is shown.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether opening is animated; off when the device removes animations.</summary>
    public bool IsAnimated
    {
        get => (bool)GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    private static async void OnIsOpenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var panel = (AnchoredMenuPanel)bindable;
        panel.AbortAnimation("FadeTo");
        panel.AbortAnimation("TranslateTo");

        if (newValue is not true)
        {
            panel.IsVisible = false;
            return;
        }

        panel.IsVisible = true;
        if (!panel.IsAnimated)
        {
            panel.Opacity = 1;
            panel.TranslationY = 0;
            return;
        }

        panel.Opacity = 0;
        panel.TranslationY = RevealOffset;
        await Task.WhenAll(
            panel.FadeToAsync(1, RevealMilliseconds, Easing.CubicOut),
            panel.TranslateToAsync(0, 0, RevealMilliseconds, Easing.CubicOut));
    }
}
