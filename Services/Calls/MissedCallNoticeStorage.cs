using System.Globalization;

namespace Erinnerfant.Services.Calls;

/// <summary>Maps the <see cref="MissedCallNoticeState"/> to and from stored preference values (issue #116).</summary>
public static class MissedCallNoticeStorage
{
    /// <summary>Key of the times of the detected missed calls.</summary>
    public const string MissedKey = "calls.missedNotice";

    /// <summary>Key of the time the hint was last cleared.</summary>
    public const string ClearedKey = "calls.missedNoticeCleared";

    private const char Separator = ',';

    /// <summary>Stores times as UTC ticks separated by commas.</summary>
    public static string ToStoredValue(IEnumerable<DateTime> times) =>
        string.Join(Separator, times.Select(t => t.Ticks.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Reads times written by <see cref="ToStoredValue"/>; unreadable parts are left out.</summary>
    public static IReadOnlyList<DateTime> FromStoredValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => long.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                && ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks
                ? new DateTime(ticks, DateTimeKind.Utc)
                : (DateTime?)null)
            .OfType<DateTime>()
            .Order()
            .ToList();
    }
}
