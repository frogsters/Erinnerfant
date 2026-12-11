namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Source of randomness of the proactive rotation, injectable so tests are deterministic.
/// </summary>
public interface IRandomProvider
{
    /// <summary>Gets a random number that is at least 0.0 and less than 1.0.</summary>
    double NextDouble();
}
