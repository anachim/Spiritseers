namespace Spiritseers.Simulation;

/// <summary>Placeholder terrain from integer noise. Fair starts and spirit places come with stage 5.</summary>
internal static class MapGenerator
{
    private const int StartHeight = 30;
    private const int RiverTicks = 120 * Match.TicksPerSecond;

    public static (int X, int Z)[] Starts(int size) => [(0, 0), (size / 2, size / 2)];

    public static void Fill(World world, ulong seed)
    {
        int size = world.Size;
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            int height = (Noise(x, z, size, seed) - 470) * 9 / 10;
            // Steeper high ground, so mountains become real barriers.
            if (height > 90) height += (height - 90) * 2;
            // Round off the summits: clamping them to the highest height would cut them flat.
            if (height > 200) height = 200 + (height - 200) * 140 / (height + 40);
            foreach (var (sx, sz) in Starts(size))
            {
                int distance = Fixed.Length(world.CellDelta(sx, x), world.CellDelta(sz, z));
                int inner = size / 20, outer = size / 7;
                int blend = Math.Clamp((distance - inner) * 256 / (outer - inner), 0, 256);
                height = StartHeight + (height - StartHeight) * blend / 256;
            }
            world.SetHeight(world.Index(x, z), height);
        }
        world.FillLowGround();
    }

    /// <summary>Puts springs on the highest summits, far apart, and lets their rivers reach the sea.</summary>
    public static void AddRivers(World world, int count)
    {
        if (count <= 0) return;
        var summits = Enumerable.Range(0, world.CellCount).OrderByDescending(world.Height).ThenBy(c => c);
        var chosen = new List<int>();
        foreach (int cell in summits)
        {
            if (chosen.Any(c => Fixed.Length(world.CellDelta(world.XOf(c), world.XOf(cell)), world.CellDelta(world.ZOf(c), world.ZOf(cell))) < world.Size / 4)) continue;
            chosen.Add(cell);
            world.Water.AddSpring(cell);
            if (chosen.Count == count) break;
        }
        for (int i = 0; i < RiverTicks; i++) world.Water.Step();
        world.Changes.Clear();
    }

    /// <summary>Four octaves of value noise, from 0 to 1023, wrapping with the world.</summary>
    private static int Noise(int x, int z, int size, ulong seed)
    {
        long sum = 0;
        int weight = 8, total = 0;
        int step = size / 8;
        for (int octave = 0; octave < 4 && step >= 2; octave++, weight /= 2, step /= 2)
        {
            int cells = size / step, cx = x / step, cz = z / step;
            int fx = Smooth((x % step) * 1024 / step), fz = Smooth((z % step) * 1024 / step);
            int top = Blend(Corner(cx, cz), Corner(cx + 1, cz), fx);
            int bottom = Blend(Corner(cx, cz + 1), Corner(cx + 1, cz + 1), fx);
            sum += Blend(top, bottom, fz) * weight;
            total += weight;

            int Corner(int a, int b) => (int)(DeterministicRandom.Mix(
                seed + (ulong)octave * 0x100000001 + (ulong)(a % cells) * 0x9E3779B1 + (ulong)(b % cells) * 0x85EBCA77C2B2AE63) >> 54);
        }
        return (int)(sum / total);
    }

    private static int Smooth(int t) => (int)((long)t * t * (3072 - 2 * t) >> 20);
    private static int Blend(int a, int b, int t) => a + ((b - a) * t >> 10);
}
