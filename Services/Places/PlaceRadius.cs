namespace Erinnerfant.Services.Places;

/// <summary>Radius values offered for manual places.</summary>
public static class PlaceRadius
{
    /// <summary>Smallest allowed radius in meters; below that GPS inaccuracy splits stays.</summary>
    public const double MinimumMeters = 50;

    /// <summary>Largest allowed radius in meters.</summary>
    public const double MaximumMeters = 500;

    /// <summary>Gets the radius choices in meters, smallest first.</summary>
    public static IReadOnlyList<double> Choices { get; } = [50, 100, 200, 500];

    /// <summary>Gets a value indicating whether <paramref name="meters"/> lies within the allowed range.</summary>
    public static bool IsValid(double meters) => meters is >= MinimumMeters and <= MaximumMeters;
}
