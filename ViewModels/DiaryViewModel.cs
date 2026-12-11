using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services;
using Erinnerfant.Services.Cards;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the standalone diary page of the bottom navigation: the proactive card feed (issue #24) on top of
/// the flat timeline of one day at a time.
/// </summary>
public partial class DiaryViewModel : ViewModelBase
{
    /// <summary>Query parameter of <see cref="Routes.Diary"/> naming the day to open, formatted as <c>yyyy-MM-dd</c>.</summary>
    public const string DayQueryKey = "day";

    private const string DayQueryFormat = "yyyy-MM-dd";

    private readonly IContactReminderCardPublisher _contactReminderCards;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryViewModel"/> class.
    /// </summary>
    public DiaryViewModel(
        DiaryTimelineViewModel timeline,
        CardFeedViewModel cards,
        IContactReminderCardPublisher contactReminderCards,
        ILogger<DiaryViewModel> logger)
        : base(logger)
    {
        Timeline = timeline;
        Cards = cards;
        _contactReminderCards = contactReminderCards;
    }

    /// <summary>Gets the diary timeline showing one day at a time.</summary>
    public DiaryTimelineViewModel Timeline { get; }

    /// <summary>Gets the proactive card feed above the timeline.</summary>
    public CardFeedViewModel Cards { get; }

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

    /// <summary>Starts following card changes while the page is shown.</summary>
    public void Activate() => Cards.Activate();

    /// <summary>Stops following card changes when the page is left.</summary>
    public void Deactivate() => Cards.Deactivate();

    /// <summary>Publishes the due call reminders as cards, then loads the card feed and the shown day of the timeline.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        // The publisher never throws, and feed and timeline handle their own errors, so a failing part never hides the others.
        await _contactReminderCards.PublishDueAsync();
        await Cards.LoadCommand.ExecuteAsync(null);
        await Timeline.LoadCommand.ExecuteAsync(null);
    }
}
