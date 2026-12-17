using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Clock;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Threading;
using Erinnerfant.Services.Weather;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The full-bleed start page header (issue #29): live clock, date and weather. It is large at the top, a slim bar with
/// time and date while hints are shown and a compact bar with only time and weather icon after scrolling down.
/// </summary>
/// <remarks>
/// The clock only ticks between <see cref="Start"/> and <see cref="Stop"/>, i.e. while the page is shown. Each tick reads
/// the wall clock and waits for the next full minute again, and <see cref="ISystemClockMonitor"/> brings it back in step
/// at once after the device slept or the system time or time zone changed (issue #108).
/// </remarks>
public sealed partial class DashboardHeaderViewModel : ViewModelBase, IDisposable
{
    private readonly TimeProvider _timeProvider;
    private readonly IWeatherService _weather;
    private readonly ISystemClockMonitor _systemClock;
    private readonly IUiDispatcher _dispatcher;
    private readonly DashboardHeaderState _state = new();
    private ITimer? _clockTimer;
    private bool _isStarted;

    [ObservableProperty]
    private string timeText = string.Empty;

    [ObservableProperty]
    private string dateText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWeather), nameof(ShowWeatherBesideClock), nameof(ShowWeatherAtRight), nameof(WeatherGlyph), nameof(TemperatureText), nameof(WeatherText), nameof(AccessibleText))]
    private WeatherSnapshot? weather;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWeatherBesideClock), nameof(ShowWeatherAtRight))]
    private bool isWeatherBesideClock;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardHeaderViewModel"/> class.
    /// </summary>
    public DashboardHeaderViewModel(
        TimeProvider timeProvider,
        IWeatherService weather,
        ISystemClockMonitor systemClock,
        IUiDispatcher dispatcher,
        ILogger<DashboardHeaderViewModel> logger)
        : base(logger)
    {
        _timeProvider = timeProvider;
        _weather = weather;
        _systemClock = systemClock;
        _dispatcher = dispatcher;
        UpdateClock();
    }

    /// <summary>Raised after <see cref="Mode"/> changed, so the page can animate the header.</summary>
    public event EventHandler<DashboardHeaderMode>? ModeChanged;

    /// <summary>Gets the current header size.</summary>
    public DashboardHeaderMode Mode => _state.Mode;

    /// <summary>Gets a value indicating whether the large header is shown.</summary>
    public bool IsExpanded => Mode == DashboardHeaderMode.Expanded;

    /// <summary>Gets a value indicating whether the large header is shown at the top of the page, i.e. without hints.</summary>
    public bool IsExpandedAtTop => DashboardHeaderState.Resolve(_state.HasNotices, isScrolledDown: false) == DashboardHeaderMode.Expanded;

    /// <summary>Gets a value indicating whether one of the slim bars is shown.</summary>
    public bool IsCompact => !IsExpanded;

    /// <summary>Gets a value indicating whether the slim bar shows the date: only above hints, never after scrolling.</summary>
    public bool ShowsCompactDate => Mode == DashboardHeaderMode.NoticeBar;

    /// <summary>Gets a value indicating whether a weather is known.</summary>
    public bool HasWeather => Weather is not null;

    /// <summary>Gets a value indicating whether the weather is shown beside the clock (with the elephant).</summary>
    public bool ShowWeatherBesideClock => HasWeather && IsWeatherBesideClock;

    /// <summary>Gets a value indicating whether the weather is shown on the right of the large header.</summary>
    public bool ShowWeatherAtRight => HasWeather && !IsWeatherBesideClock;

    /// <summary>Gets the weather icon.</summary>
    public string WeatherGlyph => Weather is null ? string.Empty : WeatherPresentation.GetGlyph(Weather);

    /// <summary>Gets the temperature, e.g. "3°".</summary>
    public string TemperatureText => Weather is null ? string.Empty : WeatherPresentation.GetTemperatureText(Weather);

    /// <summary>Gets the short condition text.</summary>
    public string WeatherText => Weather is null ? string.Empty : WeatherPresentation.GetText(Weather);

    /// <summary>Gets the text read by screen readers for the whole header.</summary>
    public string AccessibleText
    {
        get
        {
            var clock = string.Format(CultureInfo.CurrentCulture, AppResources.DashboardClockAccessibleFormat, TimeText, DateText);
            return Weather is null
                ? clock
                : string.Join(" ", clock, string.Format(CultureInfo.CurrentCulture, AppResources.WeatherAccessibleFormat, WeatherText, TemperatureText));
        }
    }

    /// <summary>Starts the clock, aligned to the next full minute, and follows changes of the system clock.</summary>
    public void Start()
    {
        if (!_isStarted)
        {
            _isStarted = true;
            _systemClock.TimeChanged += OnSystemTimeChanged;
        }

        Tick();
    }

    /// <summary>Stops the clock while the page is not shown.</summary>
    public void Stop()
    {
        if (_isStarted)
        {
            _isStarted = false;
            _systemClock.TimeChanged -= OnSystemTimeChanged;
        }

        _clockTimer?.Dispose();
        _clockTimer = null;
    }

    /// <summary>Loads the weather; without one the header simply leaves it out.</summary>
    public async Task RefreshWeatherAsync()
    {
        try
        {
            Weather = await _weather.GetCurrentAsync();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Loading the weather failed");
        }
    }

    /// <summary>The page scrolled to <paramref name="offset"/>.</summary>
    public void UpdateScroll(double offset)
    {
        if (_state.UpdateScroll(offset))
        {
            OnModeChanged();
        }
    }

    /// <summary>The header gives up <paramref name="distance"/> when it collapses, measured by the page.</summary>
    public void UpdateCollapseDistance(double distance)
    {
        if (_state.UpdateCollapseDistance(distance))
        {
            OnModeChanged();
        }
    }

    /// <summary>Hints appeared or disappeared above the page content.</summary>
    public void UpdateNotices(bool hasNotices)
    {
        var wasExpandedAtTop = IsExpandedAtTop;
        if (_state.UpdateNotices(hasNotices))
        {
            OnModeChanged();
        }

        if (IsExpandedAtTop != wasExpandedAtTop)
        {
            OnPropertyChanged(nameof(IsExpandedAtTop));
        }
    }

    /// <inheritdoc />
    public void Dispose() => Stop();

    /// <summary>Reads the time and date again.</summary>
    internal void UpdateClock()
    {
        var now = _timeProvider.GetLocalNow();
        TimeText = ClockPresentation.FormatTime(now);
        DateText = ClockPresentation.FormatDate(now);
        OnPropertyChanged(nameof(AccessibleText));
    }

    /// <summary>
    /// Shows the current time and waits for the next full minute on the wall clock. A one-shot timer measured anew each
    /// minute cannot drift, unlike a periodic one whose interval stands still while the device sleeps.
    /// </summary>
    private void Tick()
    {
        UpdateClock();
        var now = _timeProvider.GetLocalNow();
        var untilNextMinute = TimeSpan.FromSeconds(60 - now.Second) - TimeSpan.FromMilliseconds(now.Millisecond);
        if (_clockTimer is null)
        {
            _clockTimer = _timeProvider.CreateTimer(_ => _dispatcher.Post(OnTimer), null, untilNextMinute, Timeout.InfiniteTimeSpan);
        }
        else
        {
            _clockTimer.Change(untilNextMinute, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnTimer()
    {
        if (_isStarted)
        {
            Tick();
        }
    }

    private void OnSystemTimeChanged(object? sender, EventArgs e) => _dispatcher.Post(OnTimer);

    private void OnModeChanged()
    {
        OnPropertyChanged(nameof(Mode));
        OnPropertyChanged(nameof(IsExpanded));
        OnPropertyChanged(nameof(IsCompact));
        OnPropertyChanged(nameof(ShowsCompactDate));
        ModeChanged?.Invoke(this, Mode);
    }
}
