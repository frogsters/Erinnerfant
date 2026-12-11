using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Localized texts and icons describing phone calls.
/// </summary>
public static class CallPresentation
{
    /// <summary>Gets the icon of a call direction.</summary>
    public static string GetGlyph(CallDirection direction) => direction switch
    {
        CallDirection.Incoming => Icons.CallIncoming,
        CallDirection.Outgoing => Icons.CallOutgoing,
        _ => Icons.Call
    };

    /// <summary>Gets the localized description of a call direction.</summary>
    public static string GetDirectionText(CallDirection direction) => direction switch
    {
        CallDirection.Incoming => AppResources.CallDirectionIncoming,
        CallDirection.Outgoing => AppResources.CallDirectionOutgoing,
        _ => string.Empty
    };

    /// <summary>Formats the start of a call relative to today, e.g. "Heute, 14:05".</summary>
    /// <param name="timestampUtc">Start of the call in UTC.</param>
    /// <param name="timeProvider">Supplies today and the user's time zone.</param>
    public static string FormatTime(DateTime timestampUtc, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(timestampUtc, DateTimeKind.Utc), timeProvider.LocalTimeZone);
        var today = timeProvider.GetLocalNow().Date;
        var format = local.Date == today
            ? AppResources.CallTimeTodayFormat
            : local.Date == today.AddDays(-1) ? AppResources.CallTimeYesterdayFormat : AppResources.CallTimeDateFormat;
        return string.Format(format, local);
    }

    /// <summary>Formats when and how long a call took, e.g. "Heute, 14:05 · 3 Minuten".</summary>
    public static string FormatDetail(DateTime timestampUtc, int durationSeconds, TimeProvider timeProvider) =>
        string.Format(
            AppResources.CallCardDetailFormat,
            FormatTime(timestampUtc, timeProvider),
            Services.Calls.CallDurationFormatter.Format(durationSeconds));
}
