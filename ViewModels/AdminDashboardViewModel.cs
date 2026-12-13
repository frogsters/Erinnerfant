using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The key figure dashboard of the admin tier (issue #32): one curve per key figure over 7 days, 1 month, 3 months,
/// 1 year or 3 years, with the sum and average of the chosen period, the games' mean values relative to their level
/// references (issue #57) and the collected profile answers of the "Durchgerüttelt" (issue #35).
/// </summary>
public partial class AdminDashboardViewModel : AdminViewModelBase
{
    private readonly IAdminMetricsService _metrics;
    private readonly IProfileAnswerRepository _profileAnswers;
    private MetricRange _range = MetricRange.SevenDays;
    private MetricKind _metric = MetricKind.Activity;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProfileAnswers), nameof(IsProfileEmpty), nameof(ProfileCountText))]
    private IReadOnlyList<AdminProfileAnswerItemViewModel> profileAnswers = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRelativePerformance), nameof(IsRelativePerformanceEmpty))]
    private IReadOnlyList<AdminRelativePerformanceItemViewModel> relativePerformance = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasData),
        nameof(IsEmpty),
        nameof(Points),
        nameof(TotalText),
        nameof(AverageText),
        nameof(ChartDescription))]
    private AdminMetricsReport? report;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminDashboardViewModel"/> class.
    /// </summary>
    public AdminDashboardViewModel(
        IAdminMetricsService metrics,
        IProfileAnswerRepository profileAnswers,
        IAdminSessionService adminSession,
        ILogger<AdminDashboardViewModel> logger)
        : base(adminSession, logger)
    {
        _metrics = metrics;
        _profileAnswers = profileAnswers;
        RangeGroup = new(
            AppResources.AdminDashboardRangeTitle,
            _range,
            Enum.GetValues<MetricRange>().Select(r => new Choice(GetRangeTitle(r), r, ShortTitle: GetRangeShortTitle(r))),
            value =>
            {
                _range = (MetricRange)value;
                LoadCommand.Execute(null);
            });
        MetricGroup = new(
            AppResources.AdminDashboardMetricTitle,
            _metric,
            Enum.GetValues<MetricKind>().Select(k => new Choice(GetMetricTitle(k), k)),
            value =>
            {
                _metric = (MetricKind)value;
                NotifySelectionChanged();
            });
    }

    /// <summary>Gets the choice of the period.</summary>
    public ChoiceGroupViewModel RangeGroup { get; }

    /// <summary>Gets the choice of the key figure.</summary>
    public ChoiceGroupViewModel MetricGroup { get; }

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
        Report is null ? [] : Report.For(_metric).Points.Select(p => new AdminDashboardChartPoint(GetLabel(p.Start, Report.BucketSize), p.Value)).ToList();

    /// <summary>Gets the sum of the period, or the average fulfillment for the overall activity.</summary>
    public string TotalText => Report is null ? string.Empty
        : _metric == MetricKind.Activity
            ? string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardActivityFormat, Format(Report.For(_metric).Average))
            : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardTotalFormat, Format(Report.For(_metric).Total));

    /// <summary>Gets the average per point of the period.</summary>
    public string AverageText => Report is null || _metric == MetricKind.Activity ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardAverageFormat, Format(Report.For(_metric).Average), GetBucketTitle(Report.BucketSize));

    /// <summary>Gets the text read by screen readers for the curve.</summary>
    public string ChartDescription => Report is null ? string.Empty
        : string.Format(
            CultureInfo.CurrentCulture,
            AppResources.AdminDashboardChartDescriptionFormat,
            GetMetricTitle(_metric),
            GetRangeTitle(_range),
            Format(Report.For(_metric).Points.Select(p => p.Value).DefaultIfEmpty(0).Max()),
            Format(Report.For(_metric).Average));

    /// <summary>Gets a value indicating whether at least one game's relative values are shown.</summary>
    public bool HasRelativePerformance => RelativePerformance.Count > 0;

    /// <summary>Gets a value indicating whether the empty state of the relative values is shown.</summary>
    public bool IsRelativePerformanceEmpty => RelativePerformance.Count == 0;

    /// <summary>Gets a value indicating whether at least one profile answer is shown.</summary>
    public bool HasProfileAnswers => ProfileAnswers.Count > 0;

    /// <summary>Gets a value indicating whether the empty profile state is shown.</summary>
    public bool IsProfileEmpty => ProfileAnswers.Count == 0;

    /// <summary>Gets how many questions have a real answer.</summary>
    public string ProfileCountText => ProfileAnswers.Count == 1
        ? AppResources.AdminDashboardProfileCountOne
        : string.Format(CultureInfo.CurrentCulture, AppResources.AdminDashboardProfileCountFormat, ProfileAnswers.Count);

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
        _ => AppResources.MetricActivity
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
        var records = await _profileAnswers.GetAllAsync();
        ProfileAnswers = ProfileAnswerOverview.Build(records).Select(s => new AdminProfileAnswerItemViewModel(s)).ToList();
    });

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(Metric));
        OnPropertyChanged(nameof(Points));
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(AverageText));
        OnPropertyChanged(nameof(ChartDescription));
    }
}
