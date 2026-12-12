using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// The greeting below the elephant header of the start page (issue #29), chosen by the local time of day: morning,
/// afternoon, evening or night.
/// </summary>
public static class DashboardGreeting
{
    /// <summary>The hour the morning greeting starts.</summary>
    public const int MorningStartHour = 6;

    /// <summary>The hour the afternoon greeting starts.</summary>
    public const int AfternoonStartHour = 12;

    /// <summary>The hour the evening greeting starts.</summary>
    public const int EveningStartHour = 18;

    /// <summary>The hour the night greeting starts.</summary>
    public const int NightStartHour = 22;

    /// <summary>Gets the greeting for <paramref name="localTime"/> and the name of the main person, if known.</summary>
    /// <param name="localTime">The local time.</param>
    /// <param name="name">The name of the main person, or <c>null</c> or empty when none is set.</param>
    public static string For(DateTime localTime, string? name)
    {
        var hasName = !string.IsNullOrWhiteSpace(name);
        var trimmed = name?.Trim();
        return localTime.Hour switch
        {
            >= MorningStartHour and < AfternoonStartHour => hasName
                ? string.Format(AppResources.MainGreetingMorningWithName, trimmed)
                : AppResources.MainGreetingMorning,
            >= AfternoonStartHour and < EveningStartHour => AppResources.MainGreetingAfternoon,
            >= EveningStartHour and < NightStartHour => hasName
                ? string.Format(AppResources.MainGreetingEveningWithName, trimmed)
                : AppResources.MainGreetingEvening,
            _ => hasName
                ? string.Format(AppResources.MainGreetingNightWithName, trimmed)
                : AppResources.MainGreetingNight
        };
    }
}
