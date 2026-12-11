namespace Erinnerfant.Models;

/// <summary>
/// Defaults and allowed ranges of the evaluation thresholds in <see cref="AppSettings"/>: the minimum call duration
/// that counts as contacted (issue #22) and the plausibility thresholds of vehicle trips (issues #22, #26).
/// </summary>
public static class EvaluationLimits
{
    /// <summary>Default minimum call duration in seconds.</summary>
    public const int DefaultMinimumCallSeconds = 60;

    /// <summary>Lowest minimum call duration the admin can choose, in seconds.</summary>
    public const int LowestMinimumCallSeconds = 30;

    /// <summary>Highest minimum call duration the admin can choose, in seconds.</summary>
    public const int HighestMinimumCallSeconds = 300;

    /// <summary>Default minimum trip duration in minutes.</summary>
    public const int DefaultMinimumTripMinutes = 5;

    /// <summary>Lowest minimum trip duration in minutes.</summary>
    public const int LowestMinimumTripMinutes = 1;

    /// <summary>Highest minimum trip duration in minutes.</summary>
    public const int HighestMinimumTripMinutes = 60;

    /// <summary>Default minimum trip distance in meters.</summary>
    public const int DefaultMinimumTripMeters = 2000;

    /// <summary>Lowest minimum trip distance in meters.</summary>
    public const int LowestMinimumTripMeters = 100;

    /// <summary>Highest minimum trip distance in meters.</summary>
    public const int HighestMinimumTripMeters = 50_000;

    /// <summary>Gets a value indicating whether <paramref name="seconds"/> is an allowed minimum call duration.</summary>
    public static bool IsValidMinimumCallSeconds(int seconds) =>
        seconds is >= LowestMinimumCallSeconds and <= HighestMinimumCallSeconds;

    /// <summary>Gets a value indicating whether <paramref name="minutes"/> is an allowed minimum trip duration.</summary>
    public static bool IsValidMinimumTripMinutes(int minutes) =>
        minutes is >= LowestMinimumTripMinutes and <= HighestMinimumTripMinutes;

    /// <summary>Gets a value indicating whether <paramref name="meters"/> is an allowed minimum trip distance.</summary>
    public static bool IsValidMinimumTripMeters(int meters) =>
        meters is >= LowestMinimumTripMeters and <= HighestMinimumTripMeters;
}
