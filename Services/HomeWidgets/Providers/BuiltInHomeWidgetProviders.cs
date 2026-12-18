using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Clock;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.News;
using Erinnerfant.Services.Weather;
using Erinnerfant.ViewModels;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets.Providers;

/// <summary>Widget showing a large clock with weekday and date (issue #149).</summary>
public sealed class ClockTimeDateWidgetProvider : IHomeWidgetProvider
{
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<ClockTimeDateWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="ClockTimeDateWidgetProvider"/> class.</summary>
    public ClockTimeDateWidgetProvider(INavigationService navigation, TimeProvider time, ILogger<ClockTimeDateWidgetProvider> logger)
    {
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.ClockTimeDate,
        HomeWidgetCategory.ClockAndWeather,
        AppResources.HomeWidgetClockTimeDateTitle,
        AppResources.HomeWidgetClockTimeDateDesc,
        Icons.Timer,
        [HomeWidgetSize.Small, HomeWidgetSize.Wide],
        HomeWidgetSize.Small);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(HomeWidgetAvailability.Available);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        Timer? timer = null;
        HomeWidgetCardViewModel? card = null;

        void UpdateClock()
        {
            if (card is null)
            {
                return;
            }

            var local = TimeZoneInfo.ConvertTime(_time.GetUtcNow(), _time.LocalTimeZone);
            var timeText = local.ToString("HH:mm", CultureInfo.CurrentCulture);
            var dateText = local.ToString("dddd, d. MMMM", CultureInfo.CurrentCulture);
            card.PrimaryValue = timeText;
            card.Subtitle = dateText;
            card.AccessibleDescription = $"{AppResources.HomeWidgetClockTimeDateTitle}: {timeText}, {dateText}";
        }

        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: _ =>
            {
                UpdateClock();
                return Task.CompletedTask;
            },
            openAction: () => _navigation.GoToAsync(Routes.Clock),
            onActivate: () =>
            {
                UpdateClock();
                timer?.Dispose();
                timer = new Timer(_ => UpdateClock(), null, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(15));
            },
            onDeactivate: () =>
            {
                timer?.Dispose();
                timer = null;
            },
            isLargeDisplay: true)
        {
            Title = Descriptor.Title,
            Glyph = Icons.Timer
        };

        UpdateClock();
        return card;
    }
}

/// <summary>Widget showing the next active alarm with remaining time (issue #149).</summary>
public sealed class ClockNextAlarmWidgetProvider : IHomeWidgetProvider
{
    private readonly IAlarmRepository _alarms;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<ClockNextAlarmWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="ClockNextAlarmWidgetProvider"/> class.</summary>
    public ClockNextAlarmWidgetProvider(
        IAlarmRepository alarms,
        INavigationService navigation,
        TimeProvider time,
        ILogger<ClockNextAlarmWidgetProvider> logger)
    {
        _alarms = alarms;
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.ClockNextAlarm,
        HomeWidgetCategory.ClockAndWeather,
        AppResources.HomeWidgetClockNextAlarmTitle,
        AppResources.HomeWidgetClockNextAlarmDesc,
        Icons.Notifications,
        [HomeWidgetSize.Small, HomeWidgetSize.Wide],
        HomeWidgetSize.Small);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public async Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default)
    {
        var all = await _alarms.GetAllAsync().ConfigureAwait(false);
        return all.Any(a => a.IsEnabled) ? HomeWidgetAvailability.Available : HomeWidgetAvailability.HiddenNoData;
    }

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                var now = _time.GetUtcNow();
                var all = await _alarms.GetAllAsync().ConfigureAwait(false);
                var next = all
                    .Where(a => a.IsEnabled)
                    .Select(a => (Alarm: a, At: AlarmSchedule.NextOccurrence(a.Hour, a.Minute, a.Weekdays, now, _time.LocalTimeZone)))
                    .OrderBy(x => x.At)
                    .FirstOrDefault();

                if (next.Alarm is null)
                {
                    card.IsVisible = false;
                    return;
                }

                var local = TimeZoneInfo.ConvertTime(next.At, _time.LocalTimeZone);
                var remaining = next.At - now;
                var remainingText = FormatRemaining(remaining);
                var timeText = local.ToString("HH:mm", CultureInfo.CurrentCulture);
                card.IsVisible = true;
                card.PrimaryValue = timeText;
                card.Subtitle = string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetNextAlarmInFormat, remainingText);
                card.AccessibleDescription = $"{Descriptor.Title}: {timeText}, {card.Subtitle}";
            },
            openAction: () => _navigation.GoToAsync(Routes.Clock),
            isLargeDisplay: true)
        {
            Title = Descriptor.Title,
            Glyph = Icons.Notifications
        };

        return card;
    }

    private static string FormatRemaining(TimeSpan remaining)
    {
        if (remaining.TotalMinutes < 60)
        {
            var mins = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
            return mins == 1 ? "1 Minute" : $"{mins} Minuten";
        }

        var hours = (int)Math.Floor(remaining.TotalHours);
        var remMins = remaining.Minutes;
        if (remMins == 0)
        {
            return hours == 1 ? "1 Stunde" : $"{hours} Stunden";
        }

        return $"{hours} Std. {remMins} Min.";
    }
}

/// <summary>Widget showing the current weather tile (issue #149).</summary>
public sealed class WeatherCurrentWidgetProvider : IHomeWidgetProvider
{
    private readonly IWeatherService _weather;
    private readonly ILogger<WeatherCurrentWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="WeatherCurrentWidgetProvider"/> class.</summary>
    public WeatherCurrentWidgetProvider(IWeatherService weather, ILogger<WeatherCurrentWidgetProvider> logger)
    {
        _weather = weather;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.WeatherCurrent,
        HomeWidgetCategory.ClockAndWeather,
        AppResources.HomeWidgetWeatherCurrentTitle,
        AppResources.HomeWidgetWeatherCurrentDesc,
        Icons.WeatherClear,
        [HomeWidgetSize.Small],
        HomeWidgetSize.Small);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(HomeWidgetAvailability.Available);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async ct =>
            {
                if (card is null)
                {
                    return;
                }

                var snap = await _weather.GetCurrentAsync(ct).ConfigureAwait(false);
                if (snap is null)
                {
                    card.IsVisible = false;
                    return;
                }

                card.IsVisible = true;
                card.Glyph = WeatherPresentation.GetGlyph(snap);
                card.PrimaryValue = WeatherPresentation.GetTemperatureText(snap);
                card.Subtitle = WeatherPresentation.GetText(snap);
                card.AccessibleDescription = $"{Descriptor.Title}: {card.PrimaryValue}, {card.Subtitle}";
            },
            isLargeDisplay: true)
        {
            Title = Descriptor.Title,
            Glyph = Icons.WeatherClear
        };

        return card;
    }
}

/// <summary>Widget showing the last 1 to 3 phone calls (issue #149).</summary>
public sealed class PhoneRecentCallsWidgetProvider : IHomeWidgetProvider
{
    private readonly ICallRecordRepository _calls;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<PhoneRecentCallsWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="PhoneRecentCallsWidgetProvider"/> class.</summary>
    public PhoneRecentCallsWidgetProvider(
        ICallRecordRepository calls,
        IFeatureFlagService features,
        INavigationService navigation,
        TimeProvider time,
        ILogger<PhoneRecentCallsWidgetProvider> logger)
    {
        _calls = calls;
        _features = features;
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.PhoneRecentCalls,
        HomeWidgetCategory.PhoneAndContacts,
        AppResources.HomeWidgetPhoneRecentCallsTitle,
        AppResources.HomeWidgetPhoneRecentCallsDesc,
        Icons.History,
        [HomeWidgetSize.Wide],
        HomeWidgetSize.Wide,
        IsConfigurable: true,
        RequiredFeature: FeatureNames.CallLog);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("maxItems", AppResources.HomeWidgetSettingsMaxItemsLabel, HomeWidgetOptionKind.ItemCount)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(_features.IsEnabled(FeatureNames.CallLog)
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenFeatureOff);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<ItemCountWidgetConfig>(instance.ConfigJson);
        var maxItems = Math.Clamp(cfg.MaxItems, 1, 5);
        HomeWidgetCardViewModel? card = null;

        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                var since = _time.GetUtcNow().UtcDateTime.AddDays(-7);
                var records = await _calls.GetSinceAsync(since).ConfigureAwait(false);
                var latest = records.OrderByDescending(c => c.TimestampUtc).Take(maxItems).ToList();
                if (latest.Count == 0)
                {
                    card.IsVisible = false;
                    return;
                }

                var lines = latest.Select(c =>
                {
                    var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(c.TimestampUtc, DateTimeKind.Utc), _time.LocalTimeZone);
                    var glyph = c.Direction switch
                    {
                        CallDirection.Missed => Icons.PhoneMissed,
                        CallDirection.Outgoing => Icons.CallOutgoing,
                        _ => Icons.CallIncoming
                    };
                    var name = string.IsNullOrWhiteSpace(c.ContactName) ? (c.PhoneNumber ?? string.Empty) : c.ContactName;
                    return new HomeWidgetLineItem(glyph, name, local.ToString("ddd HH:mm", CultureInfo.CurrentCulture));
                }).ToList();

                card.IsVisible = true;
                card.SetLines(lines);
                card.AccessibleDescription = $"{Descriptor.Title}: {lines.Count}";
            },
            openAction: () => _navigation.GoToAsync(Routes.PhoneTab))
        {
            Title = Descriptor.Title,
            Glyph = Icons.History,
            ActionLabel = AppResources.HomeWidgetOpenCalls
        };

        return card;
    }
}

/// <summary>Large tile opening the phone dialer directly (issue #149).</summary>
public sealed class PhoneDialWidgetProvider : IHomeWidgetProvider
{
    private readonly INavigationService _navigation;
    private readonly ILogger<PhoneDialWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="PhoneDialWidgetProvider"/> class.</summary>
    public PhoneDialWidgetProvider(INavigationService navigation, ILogger<PhoneDialWidgetProvider> logger)
    {
        _navigation = navigation;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.PhoneDial,
        HomeWidgetCategory.PhoneAndContacts,
        AppResources.HomeWidgetPhoneDialTitle,
        AppResources.HomeWidgetPhoneDialDesc,
        Icons.Dialpad,
        [HomeWidgetSize.Small],
        HomeWidgetSize.Small);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(HomeWidgetAvailability.Available);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance) =>
        new HomeWidgetCardViewModel(
            instance,
            _logger,
            openAction: () => _navigation.GoToAsync(Routes.PhoneTab),
            isIconStyle: true)
        {
            Title = AppResources.HomeWidgetDialAction,
            Glyph = Icons.Dialpad,
            AccessibleDescription = AppResources.HomeWidgetDialAction
        };
}

/// <summary>Widget showing open tasks count and top tasks (issue #149).</summary>
public sealed class TasksOpenWidgetProvider : IHomeWidgetProvider
{
    private readonly ICardRepository _cards;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<TasksOpenWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="TasksOpenWidgetProvider"/> class.</summary>
    public TasksOpenWidgetProvider(
        ICardRepository cards,
        INavigationService navigation,
        TimeProvider time,
        ILogger<TasksOpenWidgetProvider> logger)
    {
        _cards = cards;
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.TasksOpen,
        HomeWidgetCategory.Tasks,
        AppResources.HomeWidgetTasksOpenTitle,
        AppResources.HomeWidgetTasksOpenDesc,
        Icons.Tasks,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(HomeWidgetAvailability.Available);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var maxItems = instance.Size == HomeWidgetSize.Large ? 4 : 2;
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                var visible = await _cards.GetVisibleAsync(_time.GetUtcNow().UtcDateTime).ConfigureAwait(false);
                if (visible.Count == 0)
                {
                    card.IsVisible = false;
                    return;
                }

                card.IsVisible = true;
                card.Subtitle = visible.Count == 1
                    ? AppResources.HomeWidgetOpenTasksOne
                    : string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetOpenTasksCountFormat, visible.Count);
                card.SetLines(visible.Take(maxItems).Select(c => new HomeWidgetLineItem(Icons.Tasks, c.Title)));
                card.AccessibleDescription = $"{Descriptor.Title}: {card.Subtitle}";
            },
            openAction: () => _navigation.GoToAsync(Routes.Tasks))
        {
            Title = Descriptor.Title,
            Glyph = Icons.Tasks
        };

        return card;
    }
}

/// <summary>Widget showing today's latest diary entries (issue #149).</summary>
public sealed class DiaryRecentWidgetProvider : IHomeWidgetProvider
{
    private readonly IDatabaseService _database;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<DiaryRecentWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="DiaryRecentWidgetProvider"/> class.</summary>
    public DiaryRecentWidgetProvider(
        IDatabaseService database,
        IFeatureFlagService features,
        INavigationService navigation,
        TimeProvider time,
        ILogger<DiaryRecentWidgetProvider> logger)
    {
        _database = database;
        _features = features;
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.DiaryRecent,
        HomeWidgetCategory.Diary,
        AppResources.HomeWidgetDiaryRecentTitle,
        AppResources.HomeWidgetDiaryRecentDesc,
        Icons.Diary,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        IsConfigurable: true,
        RequiredFeature: FeatureNames.Diary);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("maxItems", AppResources.HomeWidgetSettingsMaxItemsLabel, HomeWidgetOptionKind.ItemCount)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(_features.IsEnabled(FeatureNames.Diary)
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenFeatureOff);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<ItemCountWidgetConfig>(instance.ConfigJson);
        var maxItems = Math.Clamp(cfg.MaxItems, 1, 5);
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                var today = TimeZoneInfo.ConvertTime(_time.GetUtcNow(), _time.LocalTimeZone).Date;
                var events = await _database.GetEventsForDateAsync(today).ConfigureAwait(false);
                var recent = events.OrderByDescending(e => e.Date).Take(maxItems).ToList();
                if (recent.Count == 0)
                {
                    card.IsVisible = false;
                    return;
                }

                card.IsVisible = true;
                card.SetLines(recent.Select(e => new HomeWidgetLineItem(
                    Icons.Diary,
                    e.Title,
                    e.Date.ToString("HH:mm", CultureInfo.CurrentCulture))));
                card.AccessibleDescription = $"{Descriptor.Title}: {recent.Count}";
            },
            openAction: () => _navigation.GoToAsync(Routes.Diary))
        {
            Title = Descriptor.Title,
            Glyph = Icons.Diary,
            ActionLabel = AppResources.HomeWidgetOpenDiary
        };

        return card;
    }
}

/// <summary>Widget showing only the single next upcoming appointment in large type (issue #149).</summary>
public sealed class AppointmentsNextWidgetProvider : IHomeWidgetProvider
{
    private readonly IDatabaseService _database;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<AppointmentsNextWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="AppointmentsNextWidgetProvider"/> class.</summary>
    public AppointmentsNextWidgetProvider(
        IDatabaseService database,
        IFeatureFlagService features,
        INavigationService navigation,
        TimeProvider time,
        ILogger<AppointmentsNextWidgetProvider> logger)
    {
        _database = database;
        _features = features;
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.AppointmentsNext,
        HomeWidgetCategory.Appointments,
        AppResources.HomeWidgetAppointmentsNextTitle,
        AppResources.HomeWidgetAppointmentsNextDesc,
        Icons.Appointments,
        [HomeWidgetSize.Small, HomeWidgetSize.Wide],
        HomeWidgetSize.Wide,
        RequiredFeature: FeatureNames.Appointments);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(_features.IsEnabled(FeatureNames.Appointments)
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenFeatureOff);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                var nowLocal = TimeZoneInfo.ConvertTime(_time.GetUtcNow(), _time.LocalTimeZone).DateTime;
                var upcoming = await _database.GetAppointmentsAsync(nowLocal, nowLocal.AddDays(30)).ConfigureAwait(false);
                var next = upcoming.OrderBy(a => a.DateTime).FirstOrDefault();
                if (next is null)
                {
                    card.IsVisible = false;
                    return;
                }

                card.IsVisible = true;
                card.PrimaryValue = next.Title;
                card.Subtitle = next.DateTime.ToString("ddd, d. MMM · HH:mm", CultureInfo.CurrentCulture);
                card.AccessibleDescription = $"{Descriptor.Title}: {next.Title}, {card.Subtitle}";
            },
            openAction: () => _navigation.GoToAsync(Routes.Appointments),
            isLargeDisplay: true)
        {
            Title = Descriptor.Title,
            Glyph = Icons.Appointments
        };

        return card;
    }
}

/// <summary>Widget showing one caregiver-selected list and its top open items (issue #149).</summary>
public sealed class ListsSingleWidgetProvider : IHomeWidgetProvider
{
    private readonly IListRepository _lists;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly ILogger<ListsSingleWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="ListsSingleWidgetProvider"/> class.</summary>
    public ListsSingleWidgetProvider(
        IListRepository lists,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<ListsSingleWidgetProvider> logger)
    {
        _lists = lists;
        _features = features;
        _navigation = navigation;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.ListsSingle,
        HomeWidgetCategory.Lists,
        AppResources.HomeWidgetListsSingleTitle,
        AppResources.HomeWidgetListsSingleDesc,
        Icons.Lists,
        [HomeWidgetSize.Wide],
        HomeWidgetSize.Wide,
        AllowMultiple: true,
        IsConfigurable: true,
        RequiredFeature: FeatureNames.Lists);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("listId", AppResources.HomeWidgetSettingsSelectListLabel, HomeWidgetOptionKind.ListPicker)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(_features.IsEnabled(FeatureNames.Lists)
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenFeatureOff);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<SingleListWidgetConfig>(instance.ConfigJson);
        Guid? resolvedListId = cfg.ListId;
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                List? list = cfg.ListId.HasValue
                    ? await _lists.GetListAsync(cfg.ListId.Value).ConfigureAwait(false)
                    : (await _lists.GetListsAsync(isActive: true).ConfigureAwait(false)).FirstOrDefault();

                if (list is null)
                {
                    card.IsVisible = false;
                    return;
                }

                resolvedListId = list.Id;
                var items = await _lists.GetItemsAsync(list.Id).ConfigureAwait(false);
                var openItems = items.Where(i => !i.IsChecked).Take(3).ToList();
                card.IsVisible = true;
                card.Title = list.Title;
                card.SetLines(openItems.Select(i => new HomeWidgetLineItem(Icons.Check, i.Text)));
                card.AccessibleDescription = $"{list.Title}: {openItems.Count}";
            },
            openAction: () => resolvedListId.HasValue
                ? _navigation.GoToAsync($"{Routes.ListDetail}?id={resolvedListId.Value}")
                : _navigation.GoToAsync(Routes.Lists))
        {
            Title = Descriptor.Title,
            Glyph = Icons.Lists
        };

        return card;
    }
}

/// <summary>Widget showing one caregiver-selected photo gallery (issue #149).</summary>
public sealed class GalleriesSingleWidgetProvider : IHomeWidgetProvider
{
    private readonly IPhotoGalleryRepository _galleries;
    private readonly INavigationService _navigation;
    private readonly ILogger<GalleriesSingleWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="GalleriesSingleWidgetProvider"/> class.</summary>
    public GalleriesSingleWidgetProvider(
        IPhotoGalleryRepository galleries,
        INavigationService navigation,
        ILogger<GalleriesSingleWidgetProvider> logger)
    {
        _galleries = galleries;
        _navigation = navigation;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.GalleriesSingle,
        HomeWidgetCategory.Galleries,
        AppResources.HomeWidgetGalleriesSingleTitle,
        AppResources.HomeWidgetGalleriesSingleDesc,
        Icons.PhotoLibrary,
        [HomeWidgetSize.Small, HomeWidgetSize.Wide],
        HomeWidgetSize.Small,
        AllowMultiple: true,
        IsConfigurable: true);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("galleryId", AppResources.HomeWidgetSettingsSelectGalleryLabel, HomeWidgetOptionKind.GalleryPicker)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(HomeWidgetAvailability.Available);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<SingleGalleryWidgetConfig>(instance.ConfigJson);
        Guid? resolvedGalleryId = cfg.GalleryId;
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async _ =>
            {
                if (card is null)
                {
                    return;
                }

                var gallery = cfg.GalleryId.HasValue
                    ? await _galleries.GetGalleryAsync(cfg.GalleryId.Value).ConfigureAwait(false)
                    : (await _galleries.GetGalleriesAsync().ConfigureAwait(false)).FirstOrDefault();

                if (gallery is null)
                {
                    card.IsVisible = false;
                    return;
                }

                resolvedGalleryId = gallery.Id;
                var photos = await _galleries.GetPhotosAsync(gallery.Id).ConfigureAwait(false);
                card.IsVisible = true;
                card.Title = gallery.Title;
                card.Subtitle = photos.Count == 1
                    ? AppResources.HomeWidgetPhotoCountOne
                    : string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetPhotoCountFormat, photos.Count);
                card.AccessibleDescription = $"{gallery.Title}, {card.Subtitle}";
            },
            openAction: () => resolvedGalleryId.HasValue
                ? _navigation.GoToAsync($"{Routes.GalleryViewer}?galleryId={resolvedGalleryId.Value}")
                : _navigation.GoToAsync(Routes.Galleries),
            isLargeDisplay: true)
        {
            Title = Descriptor.Title,
            Glyph = Icons.PhotoLibrary
        };

        return card;
    }
}

/// <summary>Widget launching a chosen game or a random game (issue #149).</summary>
public sealed class GamesLaunchWidgetProvider : IHomeWidgetProvider
{
    private static readonly (string Key, string Label, string Route)[] BuiltInGames =
    [
        ("puzzle", "Bilder-Puzzle", Routes.GamesImagePuzzle),
        ("hugo", "Finde Hugo", Routes.GamesFindHugo),
        ("dice", "Durchgerüttelt", Routes.GamesDiceQuiz),
        ("stroop", "Startampel", Routes.GamesStroop),
        ("simon", "Klangfolge", Routes.GamesSimonSays),
        ("reaction", "Blitzschnell", Routes.GamesReactionTest),
        ("drawing", "Malstunde", Routes.GamesDrawing),
        ("memory", "Erinnerungs-Quiz", Routes.MemoryQuiz),
    ];

    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly ILogger<GamesLaunchWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="GamesLaunchWidgetProvider"/> class.</summary>
    public GamesLaunchWidgetProvider(
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<GamesLaunchWidgetProvider> logger)
    {
        _features = features;
        _navigation = navigation;
        _logger = logger;
    }

    /// <summary>Gets the catalog of launchable games for the caregiver picker.</summary>
    public static IReadOnlyList<(string Key, string Label, string Route)> Games => BuiltInGames;

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.GamesLaunch,
        HomeWidgetCategory.Games,
        AppResources.HomeWidgetGamesLaunchTitle,
        AppResources.HomeWidgetGamesLaunchDesc,
        Icons.Games,
        [HomeWidgetSize.Small, HomeWidgetSize.Wide],
        HomeWidgetSize.Small,
        AllowMultiple: true,
        IsConfigurable: true,
        RequiredFeature: FeatureNames.Games);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("gameKey", AppResources.HomeWidgetSettingsSelectGameLabel, HomeWidgetOptionKind.GamePicker)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(_features.IsEnabled(FeatureNames.Games)
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenFeatureOff);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<GameLaunchWidgetConfig>(instance.ConfigJson);
        var chosen = BuiltInGames.FirstOrDefault(g => string.Equals(g.Key, cfg.GameKey, StringComparison.OrdinalIgnoreCase));
        var label = string.IsNullOrEmpty(chosen.Key) ? AppResources.HomeWidgetSettingsRandomGame : chosen.Label;

        return new HomeWidgetCardViewModel(
            instance,
            _logger,
            openAction: () =>
            {
                var route = string.IsNullOrEmpty(chosen.Route)
                    ? BuiltInGames[Random.Shared.Next(BuiltInGames.Length)].Route
                    : chosen.Route;
                return _navigation.GoToAsync(route);
            },
            isIconStyle: instance.Size == HomeWidgetSize.Small)
        {
            Title = label,
            Glyph = Icons.Games,
            Subtitle = Descriptor.Title,
            AccessibleDescription = $"{Descriptor.Title}: {label}"
        };
    }
}

/// <summary>Widget showing 2 to 4 games as quick-launch entries (issue #149).</summary>
public sealed class GamesOverviewWidgetProvider : IHomeWidgetProvider
{
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly ILogger<GamesOverviewWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="GamesOverviewWidgetProvider"/> class.</summary>
    public GamesOverviewWidgetProvider(
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<GamesOverviewWidgetProvider> logger)
    {
        _features = features;
        _navigation = navigation;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.GamesOverview,
        HomeWidgetCategory.Games,
        AppResources.HomeWidgetGamesOverviewTitle,
        AppResources.HomeWidgetGamesOverviewDesc,
        Icons.Games,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        RequiredFeature: FeatureNames.Games);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options => Array.Empty<HomeWidgetOption>();

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(_features.IsEnabled(FeatureNames.Games)
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenFeatureOff);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var count = instance.Size == HomeWidgetSize.Large ? 4 : 2;
        var card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            openAction: () => _navigation.GoToAsync(Routes.Games))
        {
            Title = Descriptor.Title,
            Glyph = Icons.Games,
            ActionLabel = AppResources.HomeWidgetOpenAllGames,
            AccessibleDescription = Descriptor.Title
        };

        card.SetLines(GamesLaunchWidgetProvider.Games
            .Take(count)
            .Select(g => new HomeWidgetLineItem(
                Icons.PlayCircle,
                g.Label,
                tapCommand: new AsyncRelayCommand(() => _navigation.GoToAsync(g.Route)))));

        return card;
    }
}

/// <summary>Widget showing 2 to 3 recent news headlines with a 30-minute in-memory cache (issue #149).</summary>
public sealed class NewsHeadlinesWidgetProvider : IHomeWidgetProvider
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(30);
    private readonly INewsService _news;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private readonly ILogger<NewsHeadlinesWidgetProvider> _logger;
    private IReadOnlyList<NewsArticle>? _cachedArticles;
    private DateTimeOffset _cachedAt;

    /// <summary>Initializes a new instance of the <see cref="NewsHeadlinesWidgetProvider"/> class.</summary>
    public NewsHeadlinesWidgetProvider(
        INewsService news,
        INavigationService navigation,
        TimeProvider time,
        ILogger<NewsHeadlinesWidgetProvider> logger)
    {
        _news = news;
        _navigation = navigation;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.NewsHeadlines,
        HomeWidgetCategory.News,
        AppResources.HomeWidgetNewsHeadlinesTitle,
        AppResources.HomeWidgetNewsHeadlinesDesc,
        Icons.RssFeed,
        [HomeWidgetSize.Wide, HomeWidgetSize.Large],
        HomeWidgetSize.Wide,
        IsConfigurable: true);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("maxItems", AppResources.HomeWidgetSettingsMaxItemsLabel, HomeWidgetOptionKind.ItemCount)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default) =>
        Task.FromResult(HomeWidgetAvailability.Available);

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<ItemCountWidgetConfig>(instance.ConfigJson);
        var maxItems = Math.Clamp(cfg.MaxItems, 1, 5);
        HomeWidgetCardViewModel? card = null;
        card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            refreshAction: async ct =>
            {
                if (card is null)
                {
                    return;
                }

                var now = _time.GetUtcNow();
                if (_cachedArticles is null || now - _cachedAt > CacheDuration)
                {
                    var result = await _news.LoadArticlesAsync(maxArticlesPerSource: 5, ct).ConfigureAwait(false);
                    _cachedArticles = result.Articles;
                    _cachedAt = now;
                }

                var top = (_cachedArticles ?? Array.Empty<NewsArticle>()).Take(maxItems).ToList();
                if (top.Count == 0)
                {
                    card.IsVisible = false;
                    return;
                }

                card.IsVisible = true;
                card.SetLines(top.Select(a => new HomeWidgetLineItem(Icons.RssFeed, a.Title, a.SourceName)));
                card.AccessibleDescription = $"{Descriptor.Title}: {top.Count}";
            },
            openAction: () => _navigation.GoToAsync(Routes.News))
        {
            Title = Descriptor.Title,
            Glyph = Icons.RssFeed,
            ActionLabel = AppResources.HomeWidgetOpenAllNews
        };

        return card;
    }
}

/// <summary>
/// Simple large app-icon widget launching an internal app, specifically designed as an app-icon replacement
/// in kiosk mode (issue #149). Multiple instances can be placed for different internal apps.
/// </summary>
public sealed class IconAppWidgetProvider : IHomeWidgetProvider
{
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly ILogger<IconAppWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="IconAppWidgetProvider"/> class.</summary>
    public IconAppWidgetProvider(
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<IconAppWidgetProvider> logger)
    {
        _features = features;
        _navigation = navigation;
        _logger = logger;
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.IconApp,
        HomeWidgetCategory.Icons,
        AppResources.HomeWidgetIconAppTitle,
        AppResources.HomeWidgetIconAppDesc,
        Icons.Apps,
        [HomeWidgetSize.Small],
        HomeWidgetSize.Small,
        AllowMultiple: true,
        IsConfigurable: true);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("targetAppKey", AppResources.HomeWidgetSettingsSelectAppLabel, HomeWidgetOptionKind.IconTargetPicker)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<IconWidgetConfig>(instance.ConfigJson);
        var target = HomeWidgetIconCatalog.FindOrDefault(cfg.TargetAppKey);
        if (target.RequiredFeature is not null && !_features.IsEnabled(target.RequiredFeature))
        {
            return Task.FromResult(HomeWidgetAvailability.HiddenFeatureOff);
        }

        return Task.FromResult(HomeWidgetAvailability.Available);
    }

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        var cfg = HomeWidgetConfigSerializer.Deserialize<IconWidgetConfig>(instance.ConfigJson);
        var target = HomeWidgetIconCatalog.FindOrDefault(cfg.TargetAppKey);
        return new HomeWidgetCardViewModel(
            instance,
            _logger,
            openAction: () => _navigation.GoToAsync(target.Route),
            isIconStyle: true)
        {
            Title = target.Label,
            Glyph = target.Glyph,
            AccessibleDescription = target.Label
        };
    }
}
