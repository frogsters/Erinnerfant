using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Common part of the widget sections of the start page (contacts, places, open lists): availability and the
/// list or grid layout chosen in the settings.
/// </summary>
public abstract partial class DashboardWidgetSectionViewModel : ViewModelBase
{
    /// <summary>Number of widgets side by side in the grid layout.</summary>
    public const int GridColumns = 2;

    [ObservableProperty]
    private bool isAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGrid), nameof(IsList))]
    private DashboardWidgetLayout layout = DashboardWidgetLayout.Grid;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSectionViewModel"/> class.
    /// </summary>
    protected DashboardWidgetSectionViewModel(ILogger logger)
        : base(logger)
    {
    }

    /// <summary>Gets a value indicating whether the widgets are shown two side by side.</summary>
    public bool IsGrid => Layout == DashboardWidgetLayout.Grid;

    /// <summary>Gets a value indicating whether the widgets are shown one per row.</summary>
    public bool IsList => !IsGrid;

    /// <summary>
    /// Arranges <paramref name="items"/> in rows of <see cref="GridColumns"/> for the grid layout. Rows that still hold the
    /// same widgets are kept, so their tiles are not rebuilt (issue #54).
    /// </summary>
    protected static void FillRows<TItem, TRow>(ObservableCollection<TRow> rows, IEnumerable<TItem> items, Func<TItem, TItem?, TRow> createRow)
        where TItem : class
        where TRow : DashboardWidgetRow<TItem>
    {
        var desired = new List<TRow>();
        foreach (var pair in items.Chunk(GridColumns))
        {
            var left = pair[0];
            var right = pair.Length > 1 ? pair[1] : null;
            desired.Add(rows.FirstOrDefault(r => r.Holds(left, right)) ?? createRow(left, right));
        }

        DashboardCollectionReconciler.Reconcile(rows, desired);
    }

    /// <summary>
    /// Arranges <paramref name="items"/> in rows of <paramref name="columns"/> equal-width tiles. Rows that still hold the
    /// same tiles in the same columns are kept, so their tiles are not rebuilt (issue #54).
    /// </summary>
    protected static void FillColumnRows<TItem, TRow>(ObservableCollection<TRow> rows, IEnumerable<TItem> items, int columns, Func<TItem[], int, TRow> createRow)
        where TItem : class
        where TRow : DashboardColumnRow<TItem>
    {
        var desired = new List<TRow>();
        foreach (var chunk in items.Chunk(Math.Max(1, columns)))
        {
            desired.Add(rows.FirstOrDefault(r => r.Holds(chunk, columns)) ?? createRow(chunk, columns));
        }

        DashboardCollectionReconciler.Reconcile(rows, desired);
    }

}
