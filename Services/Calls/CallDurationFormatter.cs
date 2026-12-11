using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Formats the talk time of a call in whole minutes, which is easier to read than seconds.
/// </summary>
public static class CallDurationFormatter
{
    /// <summary>Formats <paramref name="durationSeconds"/>, e.g. "3 Minuten".</summary>
    public static string Format(int durationSeconds)
    {
        var minutes = (int)Math.Round(durationSeconds / 60.0, MidpointRounding.AwayFromZero);
        return minutes switch
        {
            < 1 => AppResources.CallDurationUnderOneMinute,
            1 => AppResources.CallDurationOneMinute,
            _ => string.Format(AppResources.CallDurationMinutesFormat, minutes)
        };
    }
}
