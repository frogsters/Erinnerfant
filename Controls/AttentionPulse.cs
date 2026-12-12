namespace Erinnerfant.Controls;

/// <summary>
/// A calm, slow breathing of a card that waits for the senior (issue #37), e.g. the open game. Bind
/// <see cref="IsActiveProperty"/> only to values already gated on the animation setting, the simple view and high contrast.
/// </summary>
public static class AttentionPulse
{
    /// <summary>Whether the element breathes gently.</summary>
    public static readonly BindableProperty IsActiveProperty = BindableProperty.CreateAttached(
        "IsActive",
        typeof(bool),
        typeof(AttentionPulse),
        false,
        propertyChanged: OnIsActiveChanged);

    private const string AnimationName = "AttentionPulse";
    private const uint CycleMilliseconds = 2600;
    private const double PeakScale = 1.02;

    /// <summary>Gets whether <paramref name="element"/> breathes.</summary>
    public static bool GetIsActive(BindableObject element) => (bool)element.GetValue(IsActiveProperty);

    /// <summary>Sets whether <paramref name="element"/> breathes.</summary>
    public static void SetIsActive(BindableObject element, bool value) => element.SetValue(IsActiveProperty, value);

    private static void OnIsActiveChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement element)
        {
            return;
        }

        element.AbortAnimation(AnimationName);
        element.Scale = 1;
        if (newValue is not true)
        {
            return;
        }

        var animation = new Animation
        {
            { 0, 0.5, new Animation(v => element.Scale = v, 1, PeakScale, Easing.SinInOut) },
            { 0.5, 1, new Animation(v => element.Scale = v, PeakScale, 1, Easing.SinInOut) }
        };
        animation.Commit(element, AnimationName, length: CycleMilliseconds, finished: (_, _) => element.Scale = 1, repeat: () => GetIsActive(element));
    }
}
