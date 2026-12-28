namespace Spiritseers.Simulation;

/// <summary>SplitMix64. The only source of chance allowed in the simulation.</summary>
public sealed class DeterministicRandom(ulong seed)
{
    public ulong State { get; private set; } = seed;

    public ulong Next()
    {
        State += 0x9E3779B97F4A7C15;
        return Mix(State);
    }

    /// <summary>A value from zero up to, but not including, the limit.</summary>
    public int Next(int limit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        return (int)(Next() % (ulong)limit);
    }

    public static ulong Mix(ulong z)
    {
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return z ^ (z >> 31);
    }
}
