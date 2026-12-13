using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Pure rules of the gentle impulses (issue #37): which check-in window is due, which activity is suggested and whether
/// the start page may greet. Every rule respects the quiet hours and strict cooldowns, so seniors are never pressed.
/// </summary>
public static class ProactiveEngagementPlanner
{
    private const string CheckInKeyPrefix = "check-in:";
    private const string OpenListKeyPrefix = CheckInKeyPrefix + "openlist:";

    private static readonly EngagementActivity[] Rotation = [EngagementActivity.PlayGame, EngagementActivity.Walk, EngagementActivity.CallSomeone];

    /// <summary>Gets the source key of the check-in of a slot on a local day.</summary>
    public static string CreateCheckInKey(CheckInSlot slot, DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"{CheckInKeyPrefix}{slot}:{day:yyyy-MM-dd}");

    /// <summary>
    /// Gets the source key of the hint to the open list <paramref name="listId"/> on a local day (issue #86). It has no
    /// slot, so every check-in of the day that points to the list renews this one card instead of adding another.
    /// </summary>
    public static string CreateOpenListKey(Guid listId, DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"{OpenListKeyPrefix}{listId}:{day:yyyy-MM-dd}");

    /// <summary>Gets the slot of a check-in source key of <paramref name="day"/>, or <c>null</c> for other keys.</summary>
    public static CheckInSlot? ParseCheckInSlot(string? sourceKey, DateOnly day)
    {
        if (sourceKey is null || !sourceKey.StartsWith(CheckInKeyPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var parts = sourceKey[CheckInKeyPrefix.Length..].Split(':');
        return parts.Length == 2
            && parts[1] == day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            && Enum.TryParse<CheckInSlot>(parts[0], out var slot)
            ? slot
            : null;
    }

    /// <summary>
    /// Gets the check-in slots used for <paramref name="checkInsPerDay"/> check-ins, spread over the day: one gets the
    /// afternoon, two the morning and the early evening, three add the afternoon, four add noon and five the late evening.
    /// </summary>
    /// <param name="checkInsPerDay">The chosen number; values outside the allowed range are clamped.</param>
    public static IReadOnlyList<CheckInSlot> GetActiveSlots(int checkInsPerDay) =>
        Math.Clamp(checkInsPerDay, AppSettings.MinCheckInsPerDay, AppSettings.MaxCheckInsPerDay) switch
        {
            1 => [CheckInSlot.Afternoon],
            2 => [CheckInSlot.Morning, CheckInSlot.EarlyEvening],
            3 => [CheckInSlot.Morning, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening],
            4 => [CheckInSlot.Morning, CheckInSlot.Noon, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening],
            _ => [CheckInSlot.Morning, CheckInSlot.Noon, CheckInSlot.Afternoon, CheckInSlot.EarlyEvening, CheckInSlot.Evening]
        };

    /// <summary>
    /// Gets the one slot of the day that carries the diary messages (issue #53): the afternoon check-in if it is the only
    /// one, otherwise the early evening, when the day can be looked back on.
    /// </summary>
    /// <param name="checkInsPerDay">The chosen number of check-ins per day.</param>
    public static CheckInSlot GetDiarySlot(int checkInsPerDay) =>
        checkInsPerDay <= AppSettings.MinCheckInsPerDay ? CheckInSlot.Afternoon : CheckInSlot.EarlyEvening;

    /// <summary>Gets the check-in slot due now, or <c>null</c>.</summary>
    /// <param name="localNow">The current local time.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <param name="quietHours">The quiet hours.</param>
    /// <param name="deliveredToday">The slots already delivered today with their delivery time in UTC.</param>
    /// <param name="options">The windows and cooldowns.</param>
    /// <param name="checkInsPerDay">The chosen number of check-ins per day (issue #53); it limits the count and selects the windows.</param>
    public static CheckInSlot? GetDueSlot(
        DateTime localNow,
        DateTime nowUtc,
        QuietHours quietHours,
        IReadOnlyCollection<(CheckInSlot Slot, DateTime DeliveredAtUtc)> deliveredToday,
        ProactiveEngagementOptions options,
        int checkInsPerDay)
    {
        ArgumentNullException.ThrowIfNull(deliveredToday);
        ArgumentNullException.ThrowIfNull(options);

        var active = GetActiveSlots(checkInsPerDay);
        var time = TimeOnly.FromDateTime(localNow);
        if (quietHours.Contains(time) || deliveredToday.Count >= active.Count)
        {
            return null;
        }

        if (deliveredToday.Any(d => nowUtc - d.DeliveredAtUtc < options.MinimumCheckInGap))
        {
            return null;
        }

        var window = options.Windows.FirstOrDefault(w => active.Contains(w.Slot) && w.Contains(time) && deliveredToday.All(d => d.Slot != w.Slot));
        return window?.Slot;
    }

    /// <summary>
    /// Chooses the activity of an impulse: a game left in the middle first. In the diary slot of the day
    /// (<see cref="GetDiarySlot"/>) a longer pause names the days without a diary entry, an open list comes next and
    /// otherwise a gentle recommendation to write one. Else a calm rotation of a short game, a walk and a call that
    /// changes with the slot and the day.
    /// </summary>
    /// <param name="snapshot">What is waiting for the senior.</param>
    /// <param name="slot">The slot of the impulse.</param>
    /// <param name="day">The local day.</param>
    /// <param name="checkInsPerDay">The chosen number of check-ins per day, which decides the diary slot.</param>
    public static EngagementActivity ChooseActivity(
        EngagementSnapshot snapshot,
        CheckInSlot slot,
        DateOnly day,
        int checkInsPerDay = AppSettings.DefaultCheckInsPerDay)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.GamesAvailable && snapshot.HasOpenGame)
        {
            return EngagementActivity.ContinueGame;
        }

        var isDiarySlot = snapshot.DiaryAvailable && slot == GetDiarySlot(checkInsPerDay);
        if (isDiarySlot && DiaryGapPolicy.IsGap(snapshot.DaysWithoutDiaryEntry))
        {
            return EngagementActivity.DiaryGap;
        }

        if (snapshot.OpenListTitle is not null)
        {
            return EngagementActivity.OpenList;
        }

        if (isDiarySlot && DiaryGapPolicy.NeedsGentleHint(snapshot.DaysWithoutDiaryEntry))
        {
            return EngagementActivity.WriteDiary;
        }

        var candidates = snapshot.GamesAvailable ? Rotation : Rotation.Where(a => a != EngagementActivity.PlayGame).ToArray();
        return candidates[(int)(((long)day.DayNumber + (int)slot) % candidates.Length)];
    }

    /// <summary>Gets the slot whose part of the day <paramref name="localTime"/> belongs to, for greetings outside the windows.</summary>
    public static CheckInSlot GetPartOfDay(TimeOnly localTime) => localTime.Hour switch
    {
        < 13 => CheckInSlot.Morning,
        < 17 => CheckInSlot.Afternoon,
        _ => CheckInSlot.EarlyEvening
    };

    /// <summary>Gets a value indicating whether the start page may greet now.</summary>
    /// <param name="mode">The greeting setting.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="localTime">The current local time of day.</param>
    /// <param name="lastSeenUtc">When the start page was last shown or left, or <c>null</c>.</param>
    /// <param name="lastGreetingUtc">When it last greeted, or <c>null</c>.</param>
    /// <param name="quietHours">The quiet hours.</param>
    /// <param name="options">The pause and the cooldown.</param>
    public static bool IsGreetingDue(
        AppOpenGreeting mode,
        DateTimeOffset nowUtc,
        TimeOnly localTime,
        DateTimeOffset? lastSeenUtc,
        DateTimeOffset? lastGreetingUtc,
        QuietHours quietHours,
        ProactiveEngagementOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return mode != AppOpenGreeting.Off
            && !quietHours.Contains(localTime)
            && (lastSeenUtc is null || nowUtc - lastSeenUtc.Value >= options.AppOpenPause)
            && (lastGreetingUtc is null || nowUtc - lastGreetingUtc.Value >= options.AppOpenCooldown);
    }
}
