using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the standalone diary page of the bottom navigation: a gentle call reminder on top of the flat
/// timeline of one day at a time.
/// </summary>
public partial class DiaryViewModel : ViewModelBase
{
    /// <summary>Query parameter of <see cref="Routes.Diary"/> naming the day to open, formatted as <c>yyyy-MM-dd</c>.</summary>
    public const string DayQueryKey = "day";

    private const string DayQueryFormat = "yyyy-MM-dd";

    private readonly IContactReminderService _contactReminders;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasContactReminder))]
    private string? contactReminder;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryViewModel"/> class.
    /// </summary>
    public DiaryViewModel(DiaryTimelineViewModel timeline, IContactReminderService contactReminders, ILogger<DiaryViewModel> logger)
        : base(logger)
    {
        Timeline = timeline;
        _contactReminders = contactReminders;
    }

    /// <summary>Gets the diary timeline showing one day at a time.</summary>
    public DiaryTimelineViewModel Timeline { get; }

    /// <summary>Gets a value indicating whether a gentle call reminder is shown.</summary>
    public bool HasContactReminder => !string.IsNullOrEmpty(ContactReminder);

    /// <summary>Gets the shell location opening the diary page on <paramref name="day"/>.</summary>
    public static string CreateLocation(DateOnly day) =>
        $"{Routes.Diary}?{DayQueryKey}={day.ToString(DayQueryFormat, CultureInfo.InvariantCulture)}";

    /// <summary>Reads the day of a diary location's query, see <see cref="CreateLocation"/>.</summary>
    /// <param name="query">The query parameters passed by the shell.</param>
    /// <param name="day">The requested day, if valid.</param>
    public static bool TryGetDay(IDictionary<string, object> query, out DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(query);
        day = default;
        return query.TryGetValue(DayQueryKey, out var value)
            && DateOnly.TryParseExact(Convert.ToString(value, CultureInfo.InvariantCulture), DayQueryFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }

    /// <summary>Selects the day requested by the shell query, e.g. by the diary widget; the next load shows it.</summary>
    /// <param name="query">The query parameters passed by the shell.</param>
    public void ApplyQuery(IDictionary<string, object> query)
    {
        if (TryGetDay(query, out var day))
        {
            Timeline.SelectDay(day);
        }
    }

    /// <summary>Loads the most due call reminder and the shown day of the timeline.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        // One suggestion at a time keeps the diary calm; a failing reminder never hides the timeline.
        await RunSafeAsync(async () =>
            ContactReminder = (await _contactReminders.GetDueRemindersAsync(maxCount: 1)).FirstOrDefault()?.Text);

        // The timeline handles its own errors.
        await Timeline.LoadCommand.ExecuteAsync(null);
    }
}
