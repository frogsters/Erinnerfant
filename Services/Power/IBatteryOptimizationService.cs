namespace Erinnerfant.Services.Power;

/// <summary>
/// Battery optimization of the app (issue #33). Without an exemption, Android and Samsung One UI may freeze background
/// checks while the phone is idle.
/// </summary>
public interface IBatteryOptimizationService
{
    /// <summary>Gets whether the platform can exempt the app from battery optimization.</summary>
    bool IsSupported { get; }

    /// <summary>Gets whether the app is exempt from battery optimization ("Nicht eingeschränkt").</summary>
    bool IsIgnoringBatteryOptimizations();

    /// <summary>Opens the system dialog asking to exempt the app, or the battery optimization list as a fallback.</summary>
    Task RequestExemptionAsync();
}

/// <summary>The <see cref="IBatteryOptimizationService"/> of platforms without battery optimization.</summary>
public sealed class UnsupportedBatteryOptimizationService : IBatteryOptimizationService
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsIgnoringBatteryOptimizations() => true;

    /// <inheritdoc />
    public Task RequestExemptionAsync() => Task.CompletedTask;
}
