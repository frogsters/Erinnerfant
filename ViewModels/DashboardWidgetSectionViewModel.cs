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

    /// <summary>Arranges <paramref name="items"/> in rows of <see cref="GridColumns"/> for the grid layout.</summary>
    protected static void FillRows<TItem, TRow>(ObservableCollection<TRow> rows, IEnumerable<TItem> items, Func<TItem, TItem?, TRow> createRow)
        where TItem : class
    {
        rows.Clear();
        foreach (var pair in items.Chunk(GridColumns))
        {
            rows.Add(createRow(pair[0], pair.Length > 1 ? pair[1] : null));
        }
    }
}
