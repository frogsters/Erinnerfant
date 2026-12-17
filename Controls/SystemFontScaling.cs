namespace Erinnerfant.Controls;

/// <summary>
/// Switches the platform font scale (Android "Schriftgröße") off for all text in a page or a part of it, so the
/// caregiver pages stay in their fixed size whatever the device font size is (issue #109).
/// </summary>
/// <remarks>
/// MAUI only offers <c>FontAutoScalingEnabled</c> per text control. Setting <c>SystemFontScaling.IsEnabled="False"</c>
/// on a page applies it to every text control already in the page and to every one added later, including items of
/// bindable layouts and collection views. A part of such a page can opt back in with <c>IsEnabled="True"</c>, e.g. a
/// preview of the senior's text size. Only values set here are cleared again when scaling is switched back on.
/// </remarks>
public static class SystemFontScaling
{
    /// <summary>Identifies the attached property that switches the platform font scale for an element and its descendants.</summary>
    public static readonly BindableProperty IsEnabledProperty = BindableProperty.CreateAttached(
        "IsEnabled", typeof(bool), typeof(SystemFontScaling), true, propertyChanged: OnIsEnabledChanged);

    private static readonly BindableProperty IsObservedProperty = BindableProperty.CreateAttached(
        "IsObserved", typeof(bool), typeof(SystemFontScaling), false);

    private static readonly BindableProperty WasSwitchedOffProperty = BindableProperty.CreateAttached(
        "WasSwitchedOff", typeof(bool), typeof(SystemFontScaling), false);

    /// <summary>Gets a value indicating whether the platform font scale applies to <paramref name="element"/>.</summary>
    public static bool GetIsEnabled(BindableObject element) => (bool)element.GetValue(IsEnabledProperty);

    /// <summary>Switches the platform font scale for <paramref name="element"/> and its descendants.</summary>
    public static void SetIsEnabled(BindableObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not Element element)
        {
            return;
        }

        if (!(bool)element.GetValue(IsObservedProperty))
        {
            element.SetValue(IsObservedProperty, true);
            element.DescendantAdded += OnDescendantAdded;
        }

        Apply(element);
        foreach (var descendant in element.GetVisualTreeDescendants().OfType<Element>())
        {
            Apply(descendant);
        }
    }

    private static void OnDescendantAdded(object? sender, ElementEventArgs e) => Apply(e.Element);

    private static void Apply(Element element)
    {
        if (GetFontAutoScalingProperty(element) is not { } property)
        {
            return;
        }

        var enabled = IsEnabledFor(element);
        Apply(element, property, enabled);
        if (element is Label { FormattedText: { } text })
        {
            foreach (var span in text.Spans)
            {
                Apply(span, Span.FontAutoScalingEnabledProperty, enabled);
            }
        }
    }

    private static void Apply(BindableObject target, BindableProperty property, bool enabled)
    {
        var switchedOff = (bool)target.GetValue(WasSwitchedOffProperty);
        if (!enabled && !switchedOff && (bool)target.GetValue(property))
        {
            target.SetValue(property, false);
            target.SetValue(WasSwitchedOffProperty, true);
        }
        else if (enabled && switchedOff)
        {
            target.ClearValue(property);
            target.ClearValue(WasSwitchedOffProperty);
        }
    }

    /// <summary>The nearest element that sets <see cref="IsEnabledProperty"/> decides; scaling stays on without one.</summary>
    private static bool IsEnabledFor(Element element)
    {
        for (var current = element; current is not null; current = current.Parent)
        {
            if (current.IsSet(IsEnabledProperty))
            {
                return GetIsEnabled(current);
            }
        }

        return true;
    }

    private static BindableProperty? GetFontAutoScalingProperty(Element element) => element switch
    {
        Label => Label.FontAutoScalingEnabledProperty,
        Button => Button.FontAutoScalingEnabledProperty,
        Entry => Entry.FontAutoScalingEnabledProperty,
        Editor => Editor.FontAutoScalingEnabledProperty,
        SearchBar => SearchBar.FontAutoScalingEnabledProperty,
        Picker => Picker.FontAutoScalingEnabledProperty,
        DatePicker => DatePicker.FontAutoScalingEnabledProperty,
        TimePicker => TimePicker.FontAutoScalingEnabledProperty,
        RadioButton => RadioButton.FontAutoScalingEnabledProperty,
        _ => null
    };
}
