namespace Spiritseers.Simulation.Tests;

internal static class Make
{
    public static Rules Rules { get; } = Simulation.Rules.Load(Path.Combine(AppContext.BaseDirectory, "data"));

    public static World Flat(int sizeLog2 = 6, int height = 20)
    {
        var world = new World(sizeLog2, Rules);
        for (int i = 0; i < world.CellCount; i++) world.SetHeight(i, height);
        world.FillLowGround();
        return world;
    }

    public static World Random(ulong seed, int sizeLog2 = 6)
    {
        var world = new World(sizeLog2, Rules);
        MapGenerator.Fill(world, seed);
        // Extra bumps: small maps from the generator are too gentle to stress the paths.
        var random = new DeterministicRandom(seed);
        for (int i = 0; i < world.Size / 2; i++)
            world.Reshape(random.Next(world.Size), random.Next(world.Size), 2 + random.Next(5), random.Next(120) - 60);
        world.FillLowGround();
        return world;
    }

    /// <summary>A flat match, so a test controls every obstacle.</summary>
    public static Match FlatMatch(int units, int sizeLog2 = 6)
    {
        var match = new Match(new MatchSetup(1, sizeLog2, units), Rules);
        for (int i = 0; i < match.World.CellCount; i++) match.World.SetHeight(i, 20);
        match.Step([]);
        return match;
    }

    public static void Run(this Match match, int ticks)
    {
        for (int i = 0; i < ticks; i++) match.Step([]);
    }

    public static int[] UnitsOf(this Match match, int player) =>
        Enumerable.Range(0, match.Units.Count).Where(u => match.Units.Owner(u) == player).ToArray();

    public static int CellsBetween(this World world, Point point, int x, int z) =>
        Fixed.Length(world.Delta(point.X, x * Fixed.One), world.Delta(point.Z, z * Fixed.One)) / Fixed.One;

    /// <summary>A mix of moves and terrain edits, the same for the same seed.</summary>
    public static List<Command> RandomCommands(DeterministicRandom random, Match match)
    {
        var commands = new List<Command>();
        int size = match.World.Size;
        if (random.Next(12) == 0)
        {
            int player = random.Next(2);
            var units = match.UnitsOf(player).Where(_ => random.Next(3) == 0);
            commands.Add(Command.Move(player, units, random.Next(size), random.Next(size)));
        }
        if (random.Next(8) == 0)
            commands.Add(Command.Reshape(random.Next(2), random.Next(size), random.Next(size), 2 + random.Next(8), random.Next(120) - 60));
        if (random.Next(200) == 0) commands.Add(Command.Spring(0, random.Next(size), random.Next(size)));
        return commands;
    }
}
