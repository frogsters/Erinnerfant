using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One key figure chip of the admin chart (issue #84): several can be selected at once and are overlaid in one diagram,
/// each in its own color. A chip whose unit would be a third one next to the selected curves is disabled (issue #94).
/// </summary>
public sealed partial class MetricToggleViewModel : ObservableObject
{
    private readonly Action<MetricToggleViewModel> _toggle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isEnabled = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="MetricToggleViewModel"/> class.
    /// </summary>
    /// <param name="kind">The key figure.</param>
    /// <param name="title">The full name, read by screen readers.</param>
    /// <param name="shortTitle">The short name on the chip.</param>
    /// <param name="toggle">Asks the owner to switch the chip; the owner keeps at least one chip selected and ignores a disabled chip.</param>
    public MetricToggleViewModel(MetricKind kind, string title, string shortTitle, Action<MetricToggleViewModel> toggle)
    {
        Kind = kind;
        Title = title;
        ShortTitle = shortTitle;
        _toggle = toggle;
    }

    /// <summary>Gets the key figure.</summary>
    public MetricKind Kind { get; }

    /// <summary>Gets the full name.</summary>
    public string Title { get; }

    /// <summary>Gets the short name on the chip.</summary>
    public string ShortTitle { get; }

    /// <summary>Gets the resource key of the curve color.</summary>
    public string ColorKey => MetricColors.Key(Kind);

    /// <summary>Gets the text read by screen readers, with the selection state.</summary>
    public string AccessibleName => IsSelected
        ? string.Format(CultureInfo.CurrentCulture, "{0}, {1}", Title, AppResources.CommonSelectedHint)
        : IsEnabled ? Title : string.Format(CultureInfo.CurrentCulture, "{0}, {1}", Title, AppResources.MetricChipUnavailableHint);

    [RelayCommand]
    private void Toggle() => _toggle(this);
}

/// <summary>One line of the chart legend: color, name and summary of a selected key figure (issue #84).</summary>
/// <param name="ColorKey">Resource key of the curve color.</param>
/// <param name="Title">The full name.</param>
/// <param name="Summary">Sum or average of the period.</param>
public sealed record MetricLegendItem(string ColorKey, string Title, string Summary);
