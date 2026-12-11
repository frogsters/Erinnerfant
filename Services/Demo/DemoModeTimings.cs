namespace Erinnerfant.Services.Demo;

/// <summary>The accelerated intervals of the demo mode (issue #33); the real intervals stay untouched.</summary>
public static class DemoModeTimings
{
    /// <summary>How often the start page refreshes the elephant, the visitors and the hints while the demo mode is on.</summary>
    public static readonly TimeSpan PulseInterval = TimeSpan.FromSeconds(10);

    /// <summary>The rolling window of the elephant's feeding instead of 48 hours, so mood changes can be watched live.</summary>
    public static readonly TimeSpan TamagotchiWindow = TimeSpan.FromMinutes(2);

    /// <summary>How long one constellation of visitor animals stays on the horizon.</summary>
    public static readonly TimeSpan VisitorCycle = TimeSpan.FromSeconds(90);

    /// <summary>The length of one demo hint cycle: the hint appears, stays and disappears again.</summary>
    public static readonly TimeSpan HintPeriod = TimeSpan.FromSeconds(40);

    /// <summary>How long a demo hint stays visible within <see cref="HintPeriod"/>.</summary>
    public static readonly TimeSpan HintVisible = TimeSpan.FromSeconds(30);

    /// <summary>How long "Später" hides a card instead of a few hours.</summary>
    public static readonly TimeSpan CardParkDuration = TimeSpan.FromSeconds(30);
}
