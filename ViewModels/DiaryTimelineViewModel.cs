using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The diary timeline of the diary page (issue #55): one day at a time from the data pool, browsed with arrows or swipes,
/// narrowed by the filter chips, with expandable entries, photo tiles and the fullscreen photo view. On today it also
/// previews the latest entries of yesterday; the filter "Fotos" shows the photo tiles of the week up to the shown day.
/// </summary>
public partial class DiaryTimelineViewModel : ViewModelBase
{
    /// <summary>Number of yesterday's latest entries previewed on today.</summary>
    public const int YesterdayPreviewCount = 4;

    /// <summary>Days covered by the filter "Fotos", ending with the shown day.</summary>
    public const int PhotoPeriodDays = 7;

    private readonly IDataPoolService _dataPool;
    private readonly IDiaryPhotoReader? _photos;
    private readonly IPhotoThumbnailService? _thumbnails;
    private readonly IPhoneCallLauncher? _phone;
    private readonly IContactService? _contacts;
    private readonly DiaryDayCursor _cursor;
    private int _loadVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsToday), nameof(DayHeadline), nameof(DateText), nameof(EmptyText))]
    [NotifyCanExecuteChangedFor(nameof(NextDayCommand))]
    private DateOnly selectedDay;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private IReadOnlyList<DiaryEntryViewModel> entries = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasYesterdayPreview))]
    private IReadOnlyList<DiaryEntryViewModel> yesterdayPreview = [];

    [ObservableProperty]
    private bool isIncomplete;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool isLoaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EmptyText), nameof(IsCallsFilter), nameof(IsPhotosFilter))]
    private DiaryFilter filter;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMorePhotos))]
    private string? morePhotosText;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryTimelineViewModel"/> class.
    /// </summary>
    /// <param name="dataPool">The entries of the days.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="photos">The own photos; without it the diary shows no photos.</param>
    /// <param name="thumbnails">The photo previews; without it tiles show the originals.</param>
    /// <param name="phone">Starts callbacks; without it no callback button is offered.</param>
    /// <param name="contacts">Provides the number of a linked contact for a callback.</param>
    public DiaryTimelineViewModel(
        IDataPoolService dataPool,
        TimeProvider timeProvider,
        ILogger<DiaryTimelineViewModel> logger,
        IDiaryPhotoReader? photos = null,
        IPhotoThumbnailService? thumbnails = null,
        IPhoneCallLauncher? phone = null,
        IContactService? contacts = null)
        : base(logger)
    {
        _dataPool = dataPool;
        _photos = photos;
        _thumbnails = thumbnails;
        _phone = phone;
        _contacts = contacts;
        _cursor = new DiaryDayCursor(timeProvider);
        selectedDay = _cursor.Day;
        FilterChips = DiaryFilters.Ordered.Select(f => new DiaryFilterChipViewModel(f, SelectFilterAndLoadAsync) { IsSelected = f == DiaryFilter.All }).ToList();
    }

    /// <summary>Gets the filter chips in their order.</summary>
    public IReadOnlyList<DiaryFilterChipViewModel> FilterChips { get; }

    /// <summary>Gets the fullscreen photo view.</summary>
    public DiaryPhotoViewerViewModel Viewer { get; } = new();

    /// <summary>Gets the current local day.</summary>
    public DateOnly Today => _cursor.Today;

    /// <summary>Gets a value indicating whether today is shown; there is no browsing into the future.</summary>
    public bool IsToday => SelectedDay >= Today;

    /// <summary>Gets the large day headline, e.g. "Heute" or "Vor 3 Tagen".</summary>
    public string DayHeadline => DiaryPresentation.GetDayHeadline(SelectedDay, Today);

    /// <summary>Gets the full date of the shown day.</summary>
    public string DateText => DiaryPresentation.GetDateText(SelectedDay);

    /// <summary>Gets the calm message of a day without entries.</summary>
    public string EmptyText => Filter switch
    {
        DiaryFilter.All => IsToday ? AppResources.DiaryEmptyToday : AppResources.DiaryEmptyDay,
        DiaryFilter.Photos => AppResources.DiaryPhotosEmptyWeek,
        _ => AppResources.DiaryEmptyFilter
    };

    /// <summary>Gets a value indicating whether the loaded day has no entries.</summary>
    public bool IsEmpty => IsLoaded && Entries.Count == 0;

    /// <summary>Gets a value indicating whether yesterday's latest entries are previewed.</summary>
    public bool HasYesterdayPreview => YesterdayPreview.Count > 0;

    /// <summary>Gets a value indicating whether the filter "Telefonate" is selected.</summary>
    public bool IsCallsFilter => Filter == DiaryFilter.Calls;

    /// <summary>Gets a value indicating whether the filter "Fotos" is selected.</summary>
    public bool IsPhotosFilter => Filter == DiaryFilter.Photos;

    /// <summary>Gets a value indicating whether the "Mehr" hint of the photo tiles is shown.</summary>
    public bool HasMorePhotos => !string.IsNullOrEmpty(MorePhotosText);

    /// <summary>Gets the preview loading started by the last load; awaited by tests.</summary>
    internal Task PendingThumbnails { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Loads the shown day. A timeline left on today follows the date, so it shows the new day after midnight.
    /// </summary>
    [RelayCommand]
    private Task LoadAsync()
    {
        SelectedDay = _cursor.Refresh();
        return LoadDayAsync();
    }

    /// <summary>
    /// Selects the day to show without loading it, e.g. the day passed by the start page before the diary page
    /// appears and loads; never beyond today.
    /// </summary>
    /// <param name="day">The local day to show.</param>
    public void SelectDay(DateOnly day) => SelectedDay = _cursor.Select(day);

    /// <summary>Selects the filter without loading, e.g. passed by the route before the page appears.</summary>
    /// <param name="value">The filter.</param>
    public void SelectFilter(DiaryFilter value)
    {
        Filter = value;
        foreach (var chip in FilterChips)
        {
            chip.IsSelected = chip.Filter == value;
        }
    }

    /// <summary>Shows the day before.</summary>
    [RelayCommand]
    private Task PreviousDayAsync() => ShowDayAsync(SelectedDay.AddDays(-1));

    /// <summary>Shows the day after; never beyond today.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToNextDay))]
    private Task NextDayAsync() => ShowDayAsync(SelectedDay.AddDays(1));

    /// <summary>Jumps back to today from any day.</summary>
    [RelayCommand]
    private Task GoToTodayAsync() => ShowDayAsync(Today);

    /// <summary>Opens yesterday from its preview on today.</summary>
    [RelayCommand]
    private Task ShowYesterdayAsync() => ShowDayAsync(Today.AddDays(-1));

    private bool CanGoToNextDay() => !IsToday;

    private Task SelectFilterAndLoadAsync(DiaryFilter value)
    {
        SelectFilter(value);
        return LoadDayAsync();
    }

    private Task ShowDayAsync(DateOnly day)
    {
        SelectDay(day);
        return LoadDayAsync();
    }

    private Task LoadDayAsync() => RunSafeAsync(async () =>
    {
        // Fast taps start several loads: only the latest one may update the timeline.
        var version = ++_loadVersion;
        var day = SelectedDay;
        var filter = Filter;
        var actions = new DiaryTimelineBuilder.Actions(_phone is null ? null : CallBackAsync, Viewer.Open);
        DiaryTimelineBuilder.Result built;
        IReadOnlyList<DiaryEntryViewModel> preview = [];
        var isComplete = true;
        string? more = null;

        if (filter == DiaryFilter.Photos)
        {
            var grouping = DiaryPhotoGrouper.Group(await ReadPhotosAsync(day.AddDays(1 - PhotoPeriodDays), day));
            built = DiaryTimelineBuilder.BuildPhotoTiles(grouping, Viewer.Open);
            more = grouping.HasMore ? string.Format(AppResources.DiaryMorePhotosFormat, grouping.HiddenPhotoCount) : null;
        }
        else
        {
            var isToday = IsToday && filter == DiaryFilter.All;
            var yesterday = day.AddDays(-1);
            var result = await _dataPool.GetEntriesAsync(new DataPoolRange(isToday ? yesterday : day, day));
            var photos = await ReadPhotosAsync(day, day);
            built = DiaryTimelineBuilder.BuildDay(result.ForDay(day), photos, filter, actions);
            preview = isToday
                ? result.ForDay(yesterday).TakeLast(YesterdayPreviewCount).Select(DiaryPresentation.CreateEntry).ToList()
                : [];
            isComplete = result.IsComplete;
        }

        if (version != _loadVersion)
        {
            return;
        }

        Entries = built.Entries;
        YesterdayPreview = preview;
        MorePhotosText = more;
        IsIncomplete = !isComplete;
        IsLoaded = true;
        PendingThumbnails = LoadThumbnailsAsync(version, built.Photos);
    });

    private async Task<IReadOnlyList<DiaryPhoto>> ReadPhotosAsync(DateOnly first, DateOnly last) =>
        _photos is null ? [] : await _photos.GetPhotosAsync(first, last);

    /// <summary>Shows the cached previews at once, then generates the missing ones in the background.</summary>
    private async Task LoadThumbnailsAsync(int version, IReadOnlyList<DiaryPhotoViewModel> photos)
    {
        if (photos.Count == 0)
        {
            return;
        }

        try
        {
            if (_thumbnails is null)
            {
                ShowOriginals(photos);
                return;
            }

            var sources = photos.Select(p => p.Source).Distinct(StringComparer.Ordinal).ToList();
            Apply(photos, await _thumbnails.GetCachedAsync(sources));
            if (photos.All(p => p.HasThumbnail))
            {
                return;
            }

            var all = await _thumbnails.EnsureAsync(sources);
            if (version != _loadVersion)
            {
                return;
            }

            Apply(photos, all);
            ShowOriginals(photos);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Loading the photo previews of the diary failed");
            ShowOriginals(photos);
        }
    }

    private static void Apply(IReadOnlyList<DiaryPhotoViewModel> photos, IReadOnlyDictionary<string, string> thumbnails)
    {
        foreach (var photo in photos)
        {
            if (!photo.HasThumbnail && thumbnails.TryGetValue(photo.Source, out var path))
            {
                photo.ShowThumbnail(path);
            }
        }
    }

    private static void ShowOriginals(IReadOnlyList<DiaryPhotoViewModel> photos)
    {
        foreach (var photo in photos)
        {
            photo.ShowOriginal();
        }
    }

    /// <summary>Calls the number of a call back, or else the first number of its contact.</summary>
    private Task CallBackAsync(DiaryEntryViewModel entry) => RunSafeAsync(async () =>
    {
        var number = entry.Details.PhoneNumber;
        if (string.IsNullOrWhiteSpace(number) && entry.Details.ContactId is { } contactId && _contacts is not null)
        {
            var contact = await _contacts.GetContactAsync(contactId);
            number = contact?.PhoneNumbers.Select(p => p.Number).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            ErrorMessage = AppResources.DiaryCallBackNoNumber;
            return;
        }

        if (_phone is null || !await _phone.CallAsync(number))
        {
            Logger.LogWarning("Calling back from the diary could not be started");
            ErrorMessage = AppResources.DiaryCallBackFailed;
        }
    });
}
