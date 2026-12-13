using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
    private MetricRange _range = MetricRange.SevenDays;
    private MetricKind _metric = MetricKind.Activity;
    private string? _section;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRelativePerformance), nameof(IsRelativePerformanceEmpty))]
    private IReadOnlyList<AdminRelativePerformanceItemViewModel> relativePerformance = [];

    /// <summary>The age distribution of the rounds next to the provisional bands (issue #85); games section only.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AgeGroups), nameof(HasAgeData), nameof(AgeUnknownText))]
    private AgeComparisonReport? ages;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasData),
        nameof(IsEmpty),
        nameof(Points),
        nameof(ChartSeries),
        nameof(ChartMaximum),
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
        CreateMetrics(AdminMetricsSections.MetricsOf(null));
    }

    /// <summary>Gets the choice of the period.</summary>
    public ChoiceGroupViewModel RangeGroup { get; }

    /// <summary>Gets the title above the key figure chips.</summary>
    public string MetricTitle => AppResources.AdminDashboardMetricTitle;

    /// <summary>Gets the key figure chips of the section; several can be selected and are overlaid (issue #84).</summary>
    public ObservableCollection<MetricToggleViewModel> Metrics { get; } = new();

    /// <summary>Gets the selected key figures in chip order.</summary>
    public IReadOnlyList<MetricKind> SelectedMetrics => Metrics.Where(m => m.IsSelected).Select(m => m.Kind).ToList();

    /// <summary>Gets the curves of the selected key figures, each in its own color, on one common scale.</summary>
    public IReadOnlyList<MetricChartSeries> ChartSeries
    {
        get
        {
            if (Report is null)
            {
                return [];
            }

            var selected = SelectedMetrics;
            var relative = UsesRelativeScale(selected);
            return selected.Select(kind =>
            {
                var values = Report.For(kind).Points.Select(p => p.ValueOrGap).ToList();
                var top = values.OfType<double>().DefaultIfEmpty(0).Max();
                return new MetricChartSeries(
                    MetricColors.Key(kind),
                    relative ? values.Select(v => v is { } value && top > 0 ? Math.Round(100 * value / top, 1) : v).ToList() : values);
            }).ToList();
        }
    }

    /// <summary>
    /// Gets the top of the value axis: 100 when every selected figure is a percentage or score, or when figures of
    /// different units are overlaid and each curve is scaled to its own highest point; otherwise <c>null</c>.
    /// </summary>
    public double? ChartMaximum => UsesRelativeScale(SelectedMetrics) || SelectedMetrics.All(IsBounded) ? 100 : null;

    /// <summary>Gets a value indicating whether overlaid curves are each scaled to their own highest point.</summary>
    public bool IsChartRelative => UsesRelativeScale(SelectedMetrics);

    /// <summary>Gets the legend: color, name and summary of every selected key figure.</summary>
    public IReadOnlyList<MetricLegendItem> Legend => Report is null ? []
        : SelectedMetrics.Select(kind => new MetricLegendItem(MetricColors.Key(kind), GetMetricTitle(kind), Summary(kind))).ToList();

    /// <summary>Gets a value indicating whether a key figure is a percentage or a score from 0 to 100.</summary>
    public static bool IsBounded(MetricKind kind) => kind == MetricKind.Activity || CognitiveMetricCalculator.Kinds.Contains(kind);

    private static bool UsesRelativeScale(IReadOnlyList<MetricKind> selected) =>
        selected.Count > 1 && !selected.All(IsBounded) && selected.Select(Unit).Distinct().Count() > 1;

    private static int Unit(MetricKind kind) => IsBounded(kind) ? 0 : kind == MetricKind.GameMinutes ? 1 : 2;

    private string Summary(MetricKind kind)
    {
        var series = Report!.For(kind);
        return IsBounded(kind)
            ? string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardActivityFormat, Format(series.Average))
            : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardTotalFormat, Format(series.Total));
    }

    private void CreateMetrics(IReadOnlyList<MetricKind> kinds)
    {
        Metrics.Clear();
        foreach (var kind in kinds)
        {
            Metrics.Add(new MetricToggleViewModel(kind, GetMetricTitle(kind), GetMetricShortTitle(kind), Toggle) { IsSelected = kind == _metric });
        }
    }

    /// <summary>Switches a chip; the last selected chip stays selected, so the chart never goes blank.</summary>
    private void Toggle(MetricToggleViewModel chip)
    {
        if (chip.IsSelected && Metrics.Count(m => m.IsSelected) == 1)
        {
            return;
        }

        chip.IsSelected = !chip.IsSelected;
        _metric = Metrics.First(m => m.IsSelected).Kind;
        NotifySelectionChanged();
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
        _metric = metrics[0];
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

    /// <summary>Gets the chosen key figure.</summary>
    public MetricKind Metric => _metric;

    /// <summary>Gets a value indicating whether any history exists in the period.</summary>
    public bool HasData => Report?.HasData == true;

    /// <summary>Gets a value indicating whether the empty state is shown.</summary>
    public bool IsEmpty => Report is not null && !Report.HasData;

    /// <summary>Gets the points of the chosen curve, oldest first.</summary>
    public IReadOnlyList<AdminDashboardChartPoint> Points =>
        Report is null ? [] : Report.For(_metric).Points.Select(p => new AdminDashboardChartPoint(GetLabel(p.Start, Report.BucketSize), p.ValueOrGap)).ToList();

    /// <summary>Gets the sum of the period, or the average fulfillment for the overall activity.</summary>
    public string TotalText => Report is null ? string.Empty : Summary(_metric);

    /// <summary>Gets the average per point of the period.</summary>
    public string AverageText => Report is null || IsBounded(_metric) ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardAverageFormat, Format(Report.For(_metric).Average), GetBucketTitle(Report.BucketSize));

    /// <summary>Gets the text read by screen readers for the curve.</summary>
    public string ChartDescription => Report is null ? string.Empty
        : string.Format(
            CultureInfo.CurrentCulture,
            AppResources.AdminDashboardChartDescriptionFormat,
            GetMetricTitle(_metric),
            GetRangeTitle(_range),
            Format(Report.For(_metric).Points.Where(p => p.HasValue).Select(p => p.Value).DefaultIfEmpty(0).Max()),
            Format(Report.For(_metric).Average));

    /// <summary>Gets one line per age group: rounds, actual mean and the expected band.</summary>
    public IReadOnlyList<AdminAgeGroupItem> AgeGroups => Ages?.Groups.Select(g => new AdminAgeGroupItem(
        g.Band.Label,
        string.Format(CultureInfo.CurrentCulture, AppResources.AdminAgeGroupFormat, g.Rounds, g.AverageScore is { } average ? Format(average) : "–", Format(g.Band.ExpectedLow), Format(g.Band.ExpectedHigh)),
        g.Position switch { -1 => AppResources.AdminAgeBelowBand, 1 => AppResources.AdminAgeAboveBand, 0 => AppResources.AdminAgeInsideBand, _ => string.Empty },
        g.Rounds)).ToList() ?? [];

    /// <summary>Gets a value indicating whether any round has a known age.</summary>
    public bool HasAgeData => Ages?.HasData == true;

    /// <summary>Gets the note on rounds without a known age.</summary>
    public string AgeUnknownText => Ages is null ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminAgeUnknownFormat, Ages.UnknownRounds);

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

    private static string Format(double value) => value.ToString(Math.Abs(value % 1) < 0.05 ? "0" : "0.0", CultureInfo.CurrentCulture);

    /// <summary>Reads the curves of the chosen period.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAdminAsync(async () =>
    {
        Report = await _metrics.GetReportAsync(_range);
        var relative = await _metrics.GetRelativePerformanceAsync(_range);
        RelativePerformance = relative.Select(p => new AdminRelativePerformanceItemViewModel(p)).ToList();
        if (ShowsRelativePerformance)
        {
            Ages = await _metrics.GetAgeComparisonAsync(_range);
        }
    });

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(Metric));
        OnPropertyChanged(nameof(Points));
        OnPropertyChanged(nameof(SelectedMetrics));
        OnPropertyChanged(nameof(ChartSeries));
        OnPropertyChanged(nameof(ChartMaximum));
        OnPropertyChanged(nameof(IsChartRelative));
        OnPropertyChanged(nameof(Legend));
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(AverageText));
        OnPropertyChanged(nameof(ChartDescription));
    }
}
