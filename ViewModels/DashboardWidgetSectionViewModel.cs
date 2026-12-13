using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Common part of the widget sections of the start page (contacts, places, open lists): availability and the
/// list or grid layout chosen in the settings.
/// </summary>
public abstract partial class DashboardWidgetSectionViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IUiDispatcher _dispatcher;
    private readonly GridColumnProfile _columnProfile;
    private bool _isActive;
    private int _gridColumns;

    [ObservableProperty]
    private bool isAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGrid), nameof(IsList))]
    private DashboardWidgetLayout layout = DashboardWidgetLayout.Grid;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardWidgetSectionViewModel"/> class.
    /// </summary>
    protected DashboardWidgetSectionViewModel(ILogger logger, ISettingsService settings, IUiDispatcher dispatcher, GridColumnProfile columnProfile)
        : base(logger)
    {
        _settings = settings;
        _dispatcher = dispatcher;
        _columnProfile = columnProfile;
        _gridColumns = columnProfile.GetColumns(settings.Current.TextScale);
    }

    /// <summary>Gets the most columns of the grid layout for the current text size (issue #41).</summary>
    public int GridColumnCount => _gridColumns;

    /// <summary>Reads the text size again and follows later changes until <see cref="Deactivate"/>.</summary>
    public virtual void Activate()
    {
        RefreshColumns();
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _settings.Changed += OnSettingsChanged;
    }

    /// <summary>Stops following changes of the text size.</summary>
    public virtual void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _settings.Changed -= OnSettingsChanged;
    }

    /// <summary>Arranges the rows of the grid layout again after <see cref="GridColumnCount"/> changed.</summary>
    protected abstract void ArrangeRows();

    /// <summary>Gets a value indicating whether the widgets are shown two side by side.</summary>
    public bool IsGrid => Layout == DashboardWidgetLayout.Grid;

    /// <summary>Gets a value indicating whether the widgets are shown one per row.</summary>
    public bool IsList => !IsGrid;

    /// <summary>
    /// Arranges <paramref name="items"/> in rows of up to <see cref="GridColumnCount"/> widgets that share the full width:
    /// a row never has more columns than widgets, so a single widget, or a short last row, fills the whole width
    /// instead of leaving an empty half (issue #66). Rows that still hold the same widgets in the same columns are kept,
    /// so their tiles are not rebuilt (issue #54).
    /// </summary>
    protected void FillWidgetRows<TItem, TRow>(ObservableCollection<TRow> rows, IEnumerable<TItem> items, Func<TItem[], int, TRow> createRow)
        where TItem : class
        where TRow : DashboardColumnRow<TItem>
    {
        var desired = new List<TRow>();
        foreach (var chunk in items.Chunk(Math.Max(1, _gridColumns)))
        {
            desired.Add(rows.FirstOrDefault(r => r.Holds(chunk, chunk.Length)) ?? createRow(chunk, chunk.Length));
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

    private void OnSettingsChanged(object? sender, AppSettings e) => _dispatcher.Post(RefreshColumns);

    private void RefreshColumns()
    {
        var columns = _columnProfile.GetColumns(_settings.Current.TextScale);
        if (columns == _gridColumns)
        {
            return;
        }

        _gridColumns = columns;
        ArrangeRows();
    }
}
