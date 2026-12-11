namespace Erinnerfant.Services.Places;

/// <summary>Power mode of the location tracking, shown in the app's tracking indicator.</summary>
public enum TrackingMode
{
    /// <summary>No positions are requested.</summary>
    Off,

    /// <summary>Standing still: rare, low-power positions.</summary>
    Standby,

    /// <summary>On foot or otherwise moving: regular positions.</summary>
    Moving,

    /// <summary>In a vehicle: frequent, precise positions.</summary>
    Driving
}

/// <summary>Accuracy and power level the platform should request positions with.</summary>
public enum TrackingAccuracy
{
    /// <summary>Satellite positioning; highest power use.</summary>
    High,

    /// <summary>Fused positioning; moderate power use.</summary>
    Balanced,

    /// <summary>Network positioning only; lowest power use.</summary>
    LowPower
}

/// <summary>How often and how precisely the platform requests positions.</summary>
/// <param name="Interval">Desired time between positions.</param>
/// <param name="MinimumDistanceMeters">Positions closer than this to the previous one are not delivered.</param>
/// <param name="Accuracy">Accuracy and power level.</param>
public sealed record TrackingInterval(TimeSpan Interval, double MinimumDistanceMeters, TrackingAccuracy Accuracy);
