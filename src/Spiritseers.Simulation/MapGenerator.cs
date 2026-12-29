namespace Spiritseers.Simulation;

/// <summary>Placeholder terrain from integer noise. Fair starts and spirit places come with stage 5.</summary>
internal static class MapGenerator
{
    public static (int X, int Z)[] Starts(int size) => [(0, 0), (size / 2, size / 2)];

    public static void Fill(World world, ulong seed)
    {
        int size = world.Size;
        var map = world.Rules.Map;
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            int height = (Noise(x, z, size, seed, map) - map.SeaNoise) * map.HeightPercent / 100;
            // Steeper high ground, so mountains become real barriers.
            if (height > map.MountainsFromDecimetres)
                height = map.MountainsFromDecimetres + (height - map.MountainsFromDecimetres) * map.MountainSteepnessPercent / 100;
            // Round off the summits: clamping them to the highest height would cut them flat.
            int above = height - map.SummitsFromDecimetres;
            if (above > 0) height = map.SummitsFromDecimetres + above * map.SummitsRoomDecimetres / (above + map.SummitsSoftnessDecimetres);
            foreach (var (sx, sz) in Starts(size))
            {
                int distance = Fixed.Length(world.CellDelta(sx, x), world.CellDelta(sz, z));
                int inner = size * map.StartFlatPermille / 1000, outer = size * map.StartBlendPermille / 1000;
                int blend = Math.Clamp((distance - inner) * 256 / (outer - inner), 0, 256);
                height = map.StartHeightDecimetres + (height - map.StartHeightDecimetres) * blend / 256;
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
            if (chosen.Any(c => Fixed.Length(world.CellDelta(world.XOf(c), world.XOf(cell)), world.CellDelta(world.ZOf(c), world.ZOf(cell))) < world.Size * world.Rules.Map.SpringSpacingPercent / 100)) continue;
            chosen.Add(cell);
            world.Water.AddSpring(cell);
            if (chosen.Count == count) break;
        }
        for (int i = 0; i < world.Rules.Map.RiverTicks; i++) world.Water.Step();
        world.Changes.Clear();
    }

    /// <summary>The same trees, berries and rocks around every start, then woods and outcrops elsewhere.</summary>
    public static void AddSources(World world, Sources sources, ulong seed)
    {
        var (rules, map) = (world.Rules, world.Rules.Map);
        foreach (var (x, z) in Starts(world.Size))
            foreach (var c in map.StartSources) Cluster(rules.Source(c.Source), x + c.X, z + c.Z, c.Radius, c.Spacing);
        var patches = map.Patches.Select(p => (Source: rules.Source(p.Source), p.NoiseAbove, p.Per1024)).ToArray();
        var scattered = map.Scattered.Select(s => (Source: rules.Source(s.Source), s.Per1024)).ToArray();
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            int x = world.XOf(cell), z = world.ZOf(cell), height = world.Height(cell);
            if (height < map.SourcesFromDecimetres || height > map.SourcesToDecimetres || Steepest(world, cell) > map.SourcesSteepestDecimetres) continue;
            if (Starts(world.Size).Any(s => world.Spacing(world.Index(s.X, s.Z), cell) < map.SourcesClearOfStart)) continue;
            int chance = (int)(DeterministicRandom.Mix(seed ^ (ulong)cell * 0x9E3779B97F4A7C15) >> 54);
            if (Pick(x, z, chance) is { } source) sources.Add(source, cell);
        }

        SourceType? Pick(int x, int z, int chance)
        {
            // Each patch follows its own noise, or all of them would grow in the same places.
            for (int i = 0; i < patches.Length; i++)
                if (Noise(x, z, world.Size, seed + 77 + (ulong)i * 22, map) > patches[i].NoiseAbove && chance < patches[i].Per1024) return patches[i].Source;
            // Strays are drawn from the other end, so they do not compete with the patches.
            int top = 1024;
            foreach (var (source, share) in scattered)
                if (chance >= (top -= share)) return source;
            return null;
        }

        void Cluster(SourceType kind, int x, int z, int radius, int spacing)
        {
            for (int dz = -radius; dz <= radius; dz++)
            for (int dx = -radius; dx <= radius; dx++)
                if (dx * dx + dz * dz <= radius * radius && (dx + dz * 3) % spacing == 0) sources.Add(kind, world.Index(x + dx, z + dz));
        }
    }

    private static int Steepest(World world, int cell) =>
        World.Neighbours.Max(n => Math.Abs(world.Height(world.XOf(cell) + n.X, world.ZOf(cell) + n.Z) - world.Height(cell)));

    /// <summary>Layers of value noise, from 0 to 1023, wrapping with the world.</summary>
    private static int Noise(int x, int z, int size, ulong seed, MapRules map)
    {
        long sum = 0;
        int weight = 1 << (map.Octaves - 1), total = 0;
        int step = size / map.FeaturesAcross;
        for (int octave = 0; octave < map.Octaves && step >= 2; octave++, weight /= 2, step /= 2)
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
