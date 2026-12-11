namespace Erinnerfant.Services.Quiz;

/// <summary>
/// A small seeded pseudo random generator (SplitMix32) whose sequence is fixed for a seed on every platform and runtime,
/// so a saved puzzle can be shuffled again exactly the same way.
/// </summary>
public sealed class DeterministicRandom
{
    private uint _state;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeterministicRandom"/> class.
    /// </summary>
    public DeterministicRandom(int seed)
    {
        _state = unchecked((uint)seed);
    }

    /// <summary>Gets the next number that is at least 0 and less than <paramref name="maxExclusive"/>.</summary>
    public int Next(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);
        return (int)(NextUInt() % (uint)maxExclusive);
    }

    private uint NextUInt()
    {
        unchecked
        {
            _state += 0x9E3779B9;
            var z = _state;
            z = (z ^ (z >> 16)) * 0x85EBCA6B;
            z = (z ^ (z >> 13)) * 0xC2B2AE35;
            return z ^ (z >> 16);
        }
    }
}
