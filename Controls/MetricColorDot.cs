namespace Erinnerfant.Controls;

/// <summary>
/// A small round color mark of a key figure (issue #84) for its chip and legend line. The color follows the theme resource
/// named by <see cref="ColorKey"/>, so it changes together with the curve.
/// </summary>
public sealed class MetricColorDot : BoxView
{
    /// <summary>Identifies the <see cref="ColorKey"/> property.</summary>
    public static readonly BindableProperty ColorKeyProperty =
        BindableProperty.Create(nameof(ColorKey), typeof(string), typeof(MetricColorDot), null, propertyChanged: OnColorKeyChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="MetricColorDot"/> class.
    /// </summary>
    public MetricColorDot()
    {
        WidthRequest = 12;
        HeightRequest = 12;
        CornerRadius = 6;
        VerticalOptions = LayoutOptions.Center;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>Gets or sets the resource key of the color.</summary>
    public string? ColorKey
    {
        get => (string?)GetValue(ColorKeyProperty);
        set => SetValue(ColorKeyProperty, value);
    }

    private static void OnColorKeyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (newValue is string key && !string.IsNullOrEmpty(key))
        {
            ((MetricColorDot)bindable).SetDynamicResource(ColorProperty, key);
        }
    }
}
