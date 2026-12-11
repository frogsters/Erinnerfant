namespace Erinnerfant.Services.Demo;

/// <summary>The demo hint shown at one moment of the demo mode.</summary>
/// <param name="Index">Running number of the cycle, starting at zero.</param>
/// <param name="IsVisible">Whether the hint of the cycle is shown right now.</param>
public readonly record struct DemoHintSlot(long Index, bool IsVisible);

/// <summary>Pure timing of the demo hints (issue #33): every <see cref="DemoModeTimings.HintPeriod"/> a new hint appears and disappears again.</summary>
public static class DemoHintSchedule
{
    /// <summary>Gets the hint slot <paramref name="elapsed"/> after the demo hints started.</summary>
    public static DemoHintSlot At(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }

        var index = elapsed.Ticks / DemoModeTimings.HintPeriod.Ticks;
        var withinCycle = TimeSpan.FromTicks(elapsed.Ticks % DemoModeTimings.HintPeriod.Ticks);
        return new DemoHintSlot(index, withinCycle < DemoModeTimings.HintVisible);
    }
}
