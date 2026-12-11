namespace Erinnerfant.Models.Photos;

/// <summary>
/// The choices for how many own photos the pool includes (issue #34), configurable in the caregiver settings.
/// </summary>
public static class PhotoPoolSize
{
    /// <summary>The stored value for "all own photos".</summary>
    public const int All = 0;

    /// <summary>The default pool size.</summary>
    public const int Default = 20;

    /// <summary>Gets the offered pool sizes; <see cref="All"/> includes every own photo.</summary>
    public static IReadOnlyList<int> Presets { get; } = [10, 20, 50, All];

    /// <summary>Gets a value indicating whether <paramref name="value"/> is one of the <see cref="Presets"/>.</summary>
    public static bool IsValid(int value) => Presets.Contains(value);

    /// <summary>Gets the most own photos to include for a stored pool size, or <c>null</c> for all.</summary>
    public static int? ToLimit(int value) => value == All ? null : value;
}
