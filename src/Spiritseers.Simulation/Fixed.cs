namespace Spiritseers.Simulation;

/// <summary>Integer arithmetic for positions: one cell is <see cref="One"/> units.</summary>
public static class Fixed
{
    public const int Shift = 10;
    public const int One = 1 << Shift;

    /// <summary>From millimetres, or millimetres per second split into ticks, to the nearest unit.</summary>
    internal static int FromMillimetres(int millimetres, int parts = 1) => (int)(((long)millimetres * One + 500L * parts) / (1000L * parts));

    public static int Sqrt(long value)
    {
        if (value <= 0) return 0;
        long root = 0, bit = 1L << 62;
        while (bit > value) bit >>= 2;
        while (bit != 0)
        {
            if (value >= root + bit)
            {
                value -= root + bit;
                root = (root >> 1) + bit;
            }
            else root >>= 1;
            bit >>= 2;
        }
        return (int)root;
    }

    public static int Length(int x, int z) => Sqrt((long)x * x + (long)z * z);
}

/// <summary>A place in the world, in fixed-point units.</summary>
public readonly record struct Point(int X, int Z)
{
    public static Point AtCell(int x, int z) => new(x << Fixed.Shift, z << Fixed.Shift);
}
