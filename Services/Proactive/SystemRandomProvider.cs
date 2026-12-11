namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Default <see cref="IRandomProvider"/> on the thread-safe <see cref="Random.Shared"/>.
/// </summary>
public sealed class SystemRandomProvider : IRandomProvider
{
    /// <inheritdoc />
    public double NextDouble() => Random.Shared.NextDouble();
}
