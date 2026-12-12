using System.Globalization;
using Erinnerfant.Models;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Pure rules of the gentle impulses (issue #37): which check-in window is due, which activity is suggested and whether
/// the start page may greet. Every rule respects the quiet hours and strict cooldowns, so seniors are never pressed.
/// </summary>
public static class ProactiveEngagementPlanner
{
    private const string CheckInKeyPrefix = "check-in:";

    private static readonly EngagementActivity[] Rotation = [EngagementActivity.PlayGame, EngagementActivity.Walk, EngagementActivity.CallSomeone];

    /// <summary>Gets the source key of the check-in of a slot on a local day.</summary>
    public static string CreateCheckInKey(CheckInSlot slot, DateOnly day) =>
        string.Create(CultureInfo.InvariantCulture, $"{CheckInKeyPrefix}{slot}:{day:yyyy-MM-dd}");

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

    /// <summary>Gets the check-in slot due now, or <c>null</c>.</summary>
    /// <param name="localNow">The current local time.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <param name="quietHours">The quiet hours.</param>
    /// <param name="deliveredToday">The slots already delivered today with their delivery time in UTC.</param>
    /// <param name="options">The windows and cooldowns.</param>
    public static CheckInSlot? GetDueSlot(
        DateTime localNow,
        DateTime nowUtc,
        QuietHours quietHours,
        IReadOnlyCollection<(CheckInSlot Slot, DateTime DeliveredAtUtc)> deliveredToday,
        ProactiveEngagementOptions options)
    {
        ArgumentNullException.ThrowIfNull(deliveredToday);
        ArgumentNullException.ThrowIfNull(options);

        var time = TimeOnly.FromDateTime(localNow);
        if (quietHours.Contains(time) || deliveredToday.Count >= options.MaxCheckInsPerDay)
        {
            return null;
        }

        if (deliveredToday.Any(d => nowUtc - d.DeliveredAtUtc < options.MinimumCheckInGap))
        {
            return null;
        }

        var window = options.Windows.FirstOrDefault(w => w.Contains(time) && deliveredToday.All(d => d.Slot != w.Slot));
        return window?.Slot;
    }

    /// <summary>
    /// Chooses the activity of an impulse: a game left in the middle first, then an open list, otherwise a calm rotation
    /// of a short game, a walk and a call that changes with the slot and the day.
    /// </summary>
    public static EngagementActivity ChooseActivity(EngagementSnapshot snapshot, CheckInSlot slot, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.GamesAvailable && snapshot.HasOpenGame)
        {
            return EngagementActivity.ContinueGame;
        }

        if (snapshot.OpenListTitle is not null)
        {
            return EngagementActivity.OpenList;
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
