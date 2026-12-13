namespace Erinnerfant.Services.Metrics;

/// <summary>
/// Which unit the left and the right axis of the diagram show (issue #94): the left axis has the unit of the curve selected
/// first, the right axis the next different unit. A third unit does not fit, so its figures cannot be selected.
/// </summary>
/// <param name="Left">The unit of the left axis.</param>
/// <param name="Right">The unit of the right axis, or <c>null</c> when all selected curves share one unit.</param>
public sealed record MetricAxisPlan(MetricUnit Left, MetricUnit? Right)
{
    /// <summary>The most units shown at once, one per axis.</summary>
    public const int MaximumUnits = 2;

    /// <summary>Plans the axes for the selected figures in the order they were selected.</summary>
    /// <param name="selectionOrder">The selected figures, the first selected first; at least one.</param>
    public static MetricAxisPlan Create(IEnumerable<MetricKind> selectionOrder)
    {
        ArgumentNullException.ThrowIfNull(selectionOrder);
        var units = selectionOrder.Select(MetricUnits.Of).Distinct().Take(MaximumUnits).ToList();
        return new MetricAxisPlan(units.Count > 0 ? units[0] : MetricUnit.Percent, units.Count > 1 ? units[1] : null);
    }

    /// <summary>Gets a value indicating whether <paramref name="candidate"/> may be selected next to the already selected figures.</summary>
    /// <param name="selected">The selected figures.</param>
    /// <param name="candidate">The figure to select.</param>
    public static bool CanSelect(IEnumerable<MetricKind> selected, MetricKind candidate)
    {
        ArgumentNullException.ThrowIfNull(selected);
        var units = selected.Select(MetricUnits.Of).Distinct().ToList();
        return units.Contains(MetricUnits.Of(candidate)) || units.Count < MaximumUnits;
    }

    /// <summary>Gets a value indicating whether the curve of <paramref name="kind"/> belongs to the right axis.</summary>
    public bool UsesRightAxis(MetricKind kind) => Right is { } right && MetricUnits.Of(kind) == right;
}
