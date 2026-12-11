using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// The visible location tracking indicator: state, power mode and its icon.
/// </summary>
public partial class TrackingStatusBanner : ContentView
{
    /// <summary>Identifies the <see cref="Indicator"/> property.</summary>
    public static readonly BindableProperty IndicatorProperty =
        BindableProperty.Create(nameof(Indicator), typeof(TrackingIndicatorViewModel), typeof(TrackingStatusBanner));

    /// <summary>
    /// Initializes a new instance of the <see cref="TrackingStatusBanner"/> class.
    /// </summary>
    public TrackingStatusBanner()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the indicator shown.</summary>
    public TrackingIndicatorViewModel? Indicator
    {
        get => (TrackingIndicatorViewModel?)GetValue(IndicatorProperty);
        set => SetValue(IndicatorProperty, value);
    }
}
