using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The key figure dashboard of the admin tier (issue #32): one curve per key figure over 7 days, 1 month, 3 months,
/// 1 year or 3 years, with the sum and average of the chosen period, the games' mean values relative to their level
/// references (issue #57). Since issue #83 it shows either the games section or the training section, and the
/// collected profile answers have their own page (<see cref="AdminProfileViewModel"/>).
/// </summary>
public partial class AdminDashboardViewModel : AdminViewModelBase
{
    private readonly IAdminMetricsService _metrics;
    private const int AllDimensions = -1;

    private readonly List<MetricKind> _selectionOrder = [MetricKind.Activity];
    private MetricRange _range = MetricRange.SevenDays;
    private MetricWindow _window = MetricWindow.Days30;
    private CognitiveDimension? _dimension;
    private string? _section;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRelativePerformance), nameof(IsRelativePerformanceEmpty))]
    private IReadOnlyList<AdminRelativePerformanceItemViewModel> relativePerformance = [];

    /// <summary>The comparison with the expected values of the age groups (issue #94); games section only.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AgeGroups), nameof(HasAgeData), nameof(IsAgeDataEmpty))]
    private AgeComparisonReport? ages;

    [ObservableProperty]
    private ChoiceGroupViewModel dimensionGroup = new(string.Empty, AllDimensions, [], _ => { });

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasData),
        nameof(IsEmpty),
        nameof(Points),
        nameof(ChartSeries),
        nameof(LeftAxis),
        nameof(RightAxis),
        nameof(AxisHint),
        nameof(Legend),
        nameof(TotalText),
        nameof(AverageText),
        nameof(ChartDescription))]
    private AdminMetricsReport? report;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminDashboardViewModel"/> class.
    /// </summary>
    public AdminDashboardViewModel(
        IAdminMetricsService metrics,
        IAdminSessionService adminSession,
        ILogger<AdminDashboardViewModel> logger)
        : base(adminSession, logger)
    {
        _metrics = metrics;
        RangeGroup = new(
            AppResources.AdminDashboardRangeTitle,
            _range,
            Enum.GetValues<MetricRange>().Select(r => new Choice(GetRangeTitle(r), r, ShortTitle: GetRangeShortTitle(r))),
            value =>
            {
                _range = (MetricRange)value;
                LoadCommand.Execute(null);
            });
        WindowGroup = new(
            AppResources.MetricWindowTitle,
            _window,
            [
                new Choice(AppResources.MetricWindow30, MetricWindow.Days30),
                new Choice(AppResources.MetricWindow90, MetricWindow.Days90),
                new Choice(AppResources.MetricWindow365, MetricWindow.Days365)
            ],
            value =>
            {
                _window = (MetricWindow)value;
                LoadCommand.Execute(null);
            });
        CreateMetrics(AdminMetricsSections.MetricsOf(null));
    }

    /// <summary>Gets the choice of the period.</summary>
    public ChoiceGroupViewModel RangeGroup { get; }

    /// <summary>Gets the choice of the window the score per dimension and the profile stability look back over (issue #94).</summary>
    public ChoiceGroupViewModel WindowGroup { get; }

    /// <summary>Gets a value indicating whether a selected key figure depends on <see cref="WindowGroup"/>.</summary>
    public bool ShowsWindowChoice => _selectionOrder.Any(k => k is MetricKind.CognitiveScore or MetricKind.ProfileStability);

    /// <summary>Gets a value indicating whether the score per dimension is selected and several dimensions were played.</summary>
    public bool ShowsDimensionChoice => _selectionOrder.Contains(MetricKind.CognitiveScore) && DimensionGroup.Options.Count > 2;

    /// <summary>Gets the title above the key figure chips.</summary>
    public string MetricTitle => AppResources.AdminDashboardMetricTitle;

    /// <summary>Gets the key figure chips of the section; several can be selected and are overlaid (issue #84).</summary>
    public ObservableCollection<MetricToggleViewModel> Metrics { get; } = new();

    /// <summary>Gets the selected key figures in the order they were selected; the first one defines the left axis.</summary>
    public IReadOnlyList<MetricKind> SelectedMetrics => _selectionOrder.ToList();

    /// <summary>Gets the curves of the selected key figures, each in its own color and against the axis of its unit (issue #94).</summary>
    public IReadOnlyList<MetricChartSeries> ChartSeries
    {
        get
        {
            if (Report is null)
            {
                return [];
            }

            var plan = MetricAxisPlan.Create(_selectionOrder);
            return _selectionOrder
                .Select(kind => new MetricChartSeries(MetricColors.Key(kind), SeriesOf(kind).Points.Select(p => p.ValueOrGap).ToList(), plan.UsesRightAxis(kind)))
                .ToList();
        }
    }

    /// <summary>Gets the left axis: the unit of the key figure selected first.</summary>
    public MetricChartAxis LeftAxis => ToAxis(MetricAxisPlan.Create(_selectionOrder).Left);

    /// <summary>Gets the right axis for the second unit, or <c>null</c> when all selected figures share one unit.</summary>
    public MetricChartAxis? RightAxis => MetricAxisPlan.Create(_selectionOrder).Right is { } unit ? ToAxis(unit) : null;

    /// <summary>Gets the text that names the unit of each axis.</summary>
    public string AxisHint => RightAxis is { } right
        ? string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardAxesFormat, LeftAxis.Unit, right.Unit)
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardAxisFormat, LeftAxis.Unit);

    /// <summary>Gets a value indicating whether a chip is disabled because its unit would be a third one.</summary>
    public bool HasDisabledMetrics => Metrics.Any(m => !m.IsEnabled);

    /// <summary>Gets the legend: color, name and summary of every selected key figure.</summary>
    public IReadOnlyList<MetricLegendItem> Legend => Report is null ? []
        : _selectionOrder.Select(kind => new MetricLegendItem(MetricColors.Key(kind), LegendTitle(kind), Summary(kind))).ToList();

    /// <summary>Gets a value indicating whether a key figure is a percentage or a score from 0 to 100.</summary>
    public static bool IsBounded(MetricKind kind) => MetricUnits.IsBounded(MetricUnits.Of(kind));

    /// <summary>Gets the German name of a unit.</summary>
    public static string GetUnitTitle(MetricUnit unit) => unit switch
    {
        MetricUnit.Points => AppResources.MetricUnitPoints,
        MetricUnit.Percent => AppResources.MetricUnitPercent,
        MetricUnit.Minutes => AppResources.MetricUnitMinutes,
        _ => AppResources.MetricUnitCount
    };

    /// <summary>Gets the German name of a cognitive dimension.</summary>
    public static string GetDimensionTitle(CognitiveDimension dimension) => dimension switch
    {
        CognitiveDimension.Reaction => AppResources.DimensionReaction,
        CognitiveDimension.ShortTermMemory => AppResources.DimensionShortTermMemory,
        CognitiveDimension.LongTermMemory => AppResources.DimensionLongTermMemory,
        CognitiveDimension.SpatialOrientation => AppResources.DimensionSpatialOrientation,
        CognitiveDimension.ExecutiveControl => AppResources.DimensionExecutiveControl,
        CognitiveDimension.AuditoryWorkingMemory => AppResources.DimensionAuditoryWorkingMemory,
        _ => AppResources.DimensionFineMotor
    };

    private static MetricChartAxis ToAxis(MetricUnit unit) =>
        new(GetUnitTitle(unit), MetricUnits.IsBounded(unit) ? 100 : null);

    /// <summary>Gets the curve of a key figure; the score follows the chosen dimension.</summary>
    private MetricSeries SeriesOf(MetricKind kind) =>
        kind == MetricKind.CognitiveScore && _dimension is { } dimension && Report!.Dimensions.TryGetValue(dimension, out var series)
            ? series
            : Report!.For(kind);

    private string LegendTitle(MetricKind kind) =>
        kind == MetricKind.CognitiveScore && _dimension is { } dimension && Report!.Dimensions.ContainsKey(dimension)
            ? string.Format(CultureInfo.CurrentCulture, "{0}, {1}", GetMetricTitle(kind), GetDimensionTitle(dimension))
            : GetMetricTitle(kind);

    private string Summary(MetricKind kind)
    {
        var series = SeriesOf(kind);
        return kind == MetricKind.Activity
            ? string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardActivityFormat, Format(series.Average))
            : IsBounded(kind)
                ? string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardAverageValueFormat, Format(series.Average), GetUnitTitle(MetricUnits.Of(kind)))
                : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardTotalFormat, Format(series.Total));
    }

    private void CreateMetrics(IReadOnlyList<MetricKind> kinds)
    {
        Metrics.Clear();
        foreach (var kind in kinds)
        {
            Metrics.Add(new MetricToggleViewModel(kind, GetMetricTitle(kind), GetMetricShortTitle(kind), Toggle) { IsSelected = kind == _selectionOrder[0] });
        }

        UpdateEnabledMetrics();
    }

    /// <summary>
    /// Switches a chip; the last selected chip stays selected, so the chart never goes blank, and a chip of a third unit
    /// cannot be selected (issue #94).
    /// </summary>
    private void Toggle(MetricToggleViewModel chip)
    {
        if (!chip.IsEnabled || (chip.IsSelected && _selectionOrder.Count == 1))
        {
            return;
        }

        chip.IsSelected = !chip.IsSelected;
        if (chip.IsSelected)
        {
            _selectionOrder.Add(chip.Kind);
        }
        else
        {
            _selectionOrder.Remove(chip.Kind);
        }

        UpdateEnabledMetrics();
        NotifySelectionChanged();
    }

    private void UpdateEnabledMetrics()
    {
        foreach (var chip in Metrics)
        {
            chip.IsEnabled = chip.IsSelected || MetricAxisPlan.CanSelect(_selectionOrder, chip.Kind);
        }

        OnPropertyChanged(nameof(HasDisabledMetrics));
    }

    /// <summary>Gets the title of the page, which names the shown section.</summary>
    public string Title => _section switch
    {
        AdminMetricsSections.Games => AppResources.AdminGameMetricsTitle,
        AdminMetricsSections.Training => AppResources.AdminTrainingMetricsTitle,
        _ => AppResources.AdminDashboardTitle,
    };

    /// <summary>Gets a value indicating whether the section offers a choice between several key figures.</summary>
    public bool ShowsMetricChoice => AdminMetricsSections.MetricsOf(_section).Count > 1;

    /// <summary>Gets a value indicating whether the games' relative performance belongs to the section.</summary>
    public bool ShowsRelativePerformance => AdminMetricsSections.ShowsRelativePerformance(_section);

    /// <summary>Chooses the section from the navigation query; without a known section every key figure is offered.</summary>
    /// <param name="query">The navigation query.</param>
    public void ApplyQuery(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var section = query.TryGetValue(AdminMetricsSections.QueryKey, out var value) ? value?.ToString() : null;
        if (section == _section)
        {
            return;
        }

        _section = section;
        var metrics = AdminMetricsSections.MetricsOf(_section);
        _selectionOrder.Clear();
        _selectionOrder.Add(metrics[0]);
        CreateMetrics(metrics);
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ShowsMetricChoice));
        OnPropertyChanged(nameof(ShowsRelativePerformance));
        OnPropertyChanged(nameof(HasRelativePerformance));
        OnPropertyChanged(nameof(IsRelativePerformanceEmpty));
        NotifySelectionChanged();
    }

    /// <summary>Gets the chosen period.</summary>
    public MetricRange Range => _range;

    /// <summary>Gets the key figure selected first, which the total and the average describe.</summary>
    public MetricKind Metric => _selectionOrder[0];

    /// <summary>Gets a value indicating whether any history exists in the period.</summary>
    public bool HasData => Report?.HasData == true;

    /// <summary>Gets a value indicating whether the empty state is shown.</summary>
    public bool IsEmpty => Report is not null && !Report.HasData;

    /// <summary>Gets the points of the chosen curve, oldest first.</summary>
    public IReadOnlyList<AdminDashboardChartPoint> Points =>
        Report is null ? [] : SeriesOf(Metric).Points.Select(p => new AdminDashboardChartPoint(GetLabel(p.Start, Report.BucketSize), p.ValueOrGap)).ToList();

    /// <summary>Gets the sum of the period, or the average fulfillment for the overall activity.</summary>
    public string TotalText => Report is null ? string.Empty : Summary(Metric);

    /// <summary>Gets the average per point of the period.</summary>
    public string AverageText => Report is null || IsBounded(Metric) ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardAverageFormat, Format(SeriesOf(Metric).Average), GetBucketTitle(Report.BucketSize));

    /// <summary>Gets the text read by screen readers for the curve.</summary>
    public string ChartDescription => Report is null ? string.Empty
        : string.Format(
            CultureInfo.CurrentCulture,
            AppResources.AdminDashboardChartDescriptionFormat,
            LegendTitle(Metric),
            GetRangeTitle(_range),
            Format(SeriesOf(Metric).Points.Where(p => p.HasValue).Select(p => p.Value).DefaultIfEmpty(0).Max()),
            Format(SeriesOf(Metric).Average));
    /// <summary>Gets one entry per age group with rounds: score, accuracy and time next to the provisional expected ranges.</summary>
    public IReadOnlyList<AdminDashboardAgeGroupItem> AgeGroups => Ages?.Groups.Select(g => new AdminDashboardAgeGroupItem(
        AgeGroupPresentation.GetTitle(g.Band.Group),
        new[]
        {
            g.Score is { } score ? AgeLine(AppResources.AdminAgeScoreFormat, score, false) : null,
            g.Accuracy is { } accuracy ? AgeLine(AppResources.AdminAgeAccuracyFormat, accuracy, false) : null,
            g.Time is { } time ? AgeLine(AppResources.AdminAgeTimeFormat, time, true) : null
        }.OfType<string>().ToList())).ToList() ?? [];

    /// <summary>Gets a value indicating whether any round with a known age is compared.</summary>
    public bool HasAgeData => Ages?.HasData == true;

    /// <summary>Gets a value indicating whether the comparison is loaded but has no round with a known age.</summary>
    public bool IsAgeDataEmpty => Ages is not null && !Ages.HasData;

    /// <summary>Gets a value indicating whether at least one game's relative values are shown.</summary>
    public bool HasRelativePerformance => ShowsRelativePerformance && RelativePerformance.Count > 0;

    /// <summary>Gets a value indicating whether the empty state of the relative values is shown.</summary>
    public bool IsRelativePerformanceEmpty => ShowsRelativePerformance && RelativePerformance.Count == 0;

    /// <summary>Gets the German name of a period.</summary>
    public static string GetRangeTitle(MetricRange range) => range switch
    {
        MetricRange.SevenDays => AppResources.MetricRangeSevenDays,
        MetricRange.OneMonth => AppResources.MetricRangeOneMonth,
        MetricRange.ThreeMonths => AppResources.MetricRangeThreeMonths,
        MetricRange.OneYear => AppResources.MetricRangeOneYear,
        _ => AppResources.MetricRangeThreeYears
    };

    /// <summary>Gets the compact name of a period for the selector row, e.g. "3 M".</summary>
    public static string GetRangeShortTitle(MetricRange range) => range switch
    {
        MetricRange.SevenDays => AppResources.MetricRangeSevenDaysShort,
        MetricRange.OneMonth => AppResources.MetricRangeOneMonthShort,
        MetricRange.ThreeMonths => AppResources.MetricRangeThreeMonthsShort,
        MetricRange.OneYear => AppResources.MetricRangeOneYearShort,
        _ => AppResources.MetricRangeThreeYearsShort
    };

    /// <summary>Gets the German name of a key figure.</summary>
    public static string GetMetricTitle(MetricKind kind) => kind switch
    {
        MetricKind.Calls => AppResources.MetricCalls,
        MetricKind.Places => AppResources.MetricPlaces,
        MetricKind.Diary => AppResources.MetricDiary,
        MetricKind.GameMinutes => AppResources.MetricGameMinutes,
        MetricKind.CognitiveScore => AppResources.MetricCognitiveScore,
        MetricKind.ProfileStability => AppResources.MetricProfileStability,
        MetricKind.DistractionResistance => AppResources.MetricDistractionResistance,
        MetricKind.PersonalBest => AppResources.MetricPersonalBest,
        MetricKind.PersonalBestAverage => AppResources.MetricPersonalBestAverage,
        _ => AppResources.MetricActivity
    };

    /// <summary>Gets the short German name of a key figure for its chip.</summary>
    public static string GetMetricShortTitle(MetricKind kind) => kind switch
    {
        MetricKind.Calls => AppResources.MetricCallsShort,
        MetricKind.Places => AppResources.MetricPlacesShort,
        MetricKind.Diary => AppResources.MetricDiaryShort,
        MetricKind.GameMinutes => AppResources.MetricGameMinutesShort,
        MetricKind.CognitiveScore => AppResources.MetricCognitiveScoreShort,
        MetricKind.ProfileStability => AppResources.MetricProfileStabilityShort,
        MetricKind.DistractionResistance => AppResources.MetricDistractionResistanceShort,
        MetricKind.PersonalBest => AppResources.MetricPersonalBestShort,
        MetricKind.PersonalBestAverage => AppResources.MetricPersonalBestAverageShort,
        _ => AppResources.MetricActivityShort
    };

    /// <summary>Gets the short label of a point starting on <paramref name="start"/>.</summary>
    public static string GetLabel(DateOnly start, MetricBucketSize size) =>
        size == MetricBucketSize.Month
            ? start.ToString("MMM yy", CultureInfo.CurrentCulture)
            : start.ToString("dd.MM.", CultureInfo.CurrentCulture);

    private static string GetBucketTitle(MetricBucketSize size) => size switch
    {
        MetricBucketSize.Day => AppResources.MetricBucketDay,
        MetricBucketSize.Week => AppResources.MetricBucketWeek,
        _ => AppResources.MetricBucketMonth
    };

    private static string AgeLine(string format, AgeValueComparison value, bool lowerIsBetter) => string.Format(
        CultureInfo.CurrentCulture,
        format,
        Format(value.Actual),
        Format(value.Expected.Low),
        Format(value.Expected.High),
        value.Position switch
        {
            < 0 => lowerIsBetter ? AppResources.AdminAgeFasterThanBand : AppResources.AdminAgeBelowBand,
            > 0 => lowerIsBetter ? AppResources.AdminAgeSlowerThanBand : AppResources.AdminAgeAboveBand,
            _ => AppResources.AdminAgeInsideBand
        });

    private static string Format(double value) => value.ToString(Math.Abs(value % 1) < 0.05 ? "0" : "0.0", CultureInfo.CurrentCulture);

    /// <summary>Reads the curves of the chosen period.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        Report = await _metrics.GetReportAsync(_range, _window);
        RebuildDimensionGroup();
        var relative = await _metrics.GetRelativePerformanceAsync(_range);
        RelativePerformance = relative.Select(p => new AdminRelativePerformanceItemViewModel(p)).ToList();
        if (ShowsRelativePerformance)
        {
            Ages = await _metrics.GetAgeComparisonAsync(_range);
        }
    });

    /// <summary>Offers the dimensions the report has curves for; a dimension that is no longer played resets the choice to all.</summary>
    private void RebuildDimensionGroup()
    {
        var played = Report?.Dimensions.Keys.Order().ToList() ?? [];
        if (_dimension is { } chosen && !played.Contains(chosen))
        {
            _dimension = null;
        }

        var choices = new List<Choice> { new(AppResources.MetricDimensionAll, AllDimensions) };
        choices.AddRange(played.Select(d => new Choice(GetDimensionTitle(d), (int)d)));
        DimensionGroup = new ChoiceGroupViewModel(
            AppResources.MetricDimensionTitle,
            _dimension is { } dimension ? (int)dimension : AllDimensions,
            choices,
            value =>
            {
                _dimension = (int)value == AllDimensions ? null : (CognitiveDimension)(int)value;
                NotifySelectionChanged();
            });
        OnPropertyChanged(nameof(ShowsDimensionChoice));
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(Metric));
        OnPropertyChanged(nameof(Points));
        OnPropertyChanged(nameof(SelectedMetrics));
        OnPropertyChanged(nameof(ChartSeries));
        OnPropertyChanged(nameof(LeftAxis));
        OnPropertyChanged(nameof(RightAxis));
        OnPropertyChanged(nameof(AxisHint));
        OnPropertyChanged(nameof(ShowsWindowChoice));
        OnPropertyChanged(nameof(ShowsDimensionChoice));
        OnPropertyChanged(nameof(Legend));
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(AverageText));
        OnPropertyChanged(nameof(ChartDescription));
    }
}
