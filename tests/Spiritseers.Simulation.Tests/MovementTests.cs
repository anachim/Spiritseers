namespace Spiritseers.Simulation.Tests;

public class MovementTests
{
    private static void Wall(World world, int x, int fromZ, int toZ)
    {
        for (int z = fromZ; z <= toZ; z++) world.SetHeight(world.Index(x, z), 200);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(40)]
    [InlineData(200)]
    public void A_group_arrives_and_stops(int size)
    {
        var match = Make.FlatMatch(size, 7);
        match.Step([Command.Move(0, match.UnitsOf(0), 120, 30)]);
        match.Run(600);
        int radius = 2 + Fixed.Sqrt(size);
        Assert.All(match.UnitsOf(0), u =>
        {
            Assert.True(match.Units.IsIdle(u));
            Assert.InRange(match.World.CellsBetween(match.Units.Position(u), 120, 30), 0, radius);
        });
        Assert.Empty(match.Movement.Orders);
    }

    [Fact]
    public void Players_cannot_command_the_enemy()
    {
        var match = Make.FlatMatch(5);
        match.Step([Command.Move(0, [.. match.UnitsOf(1), -1, 999], 10, 10)]);
        Assert.All(match.UnitsOf(1), u => Assert.True(match.Units.IsIdle(u)));
    }

    [Fact]
    public void A_wall_raised_on_the_way_is_walked_around()
    {
        var match = Make.FlatMatch(10, 7);
        match.Step([Command.Move(0, match.UnitsOf(0), 40, 0)]);
        match.Run(40);
        Wall(match.World, 25, -20, 20);
        match.Run(700);
        Assert.All(match.UnitsOf(0), u => Assert.InRange(match.World.CellsBetween(match.Units.Position(u), 40, 0), 0, 6));
    }

    [Fact]
    public void Only_routes_through_changed_ground_are_recomputed()
    {
        var match = Make.FlatMatch(1, 9);
        match.Step([Command.Move(0, match.UnitsOf(0), 60, 0), Command.Move(1, match.UnitsOf(1), 316, 256)]);
        Assert.Equal(2, match.Movement.FieldsBuilt);
        match.Step([Command.Reshape(0, 128, 128, 5, 60)]);
        match.Run(5);
        Assert.Equal(2, match.Movement.FieldsBuilt);
        match.Step([Command.Reshape(0, 50, 0, 5, 60)]);
        match.Run(5);
        Assert.Equal(3, match.Movement.FieldsBuilt);
    }

    [Fact]
    public void A_goal_that_opens_later_is_reached()
    {
        var match = Make.FlatMatch(1, 7);
        for (int i = -4; i <= 4; i++)
        {
            Wall(match.World, 40 + i, -4, -4);
            Wall(match.World, 40 + i, 4, 4);
            Wall(match.World, 36, i, i);
            Wall(match.World, 44, i, i);
        }
        match.Step([]);
        match.Step([Command.Move(0, match.UnitsOf(0), 40, 0)]);
        match.Run(60);
        match.World.SetHeight(match.World.Index(44, 0), 20);
        match.Run(500);
        Assert.Equal(0, match.World.CellsBetween(match.Units.Position(0), 40, 0));
    }

    [Fact]
    public void Units_cut_off_from_each_other_each_go_as_close_as_they_can()
    {
        var match = Make.FlatMatch(4, 7);
        // Two closed walls split the world into bands.
        for (int x = 0; x < 128; x++) { Wall(match.World, x, 30, 30); Wall(match.World, x, 100, 100); }
        match.Step([]);
        match.Units.Positions[0] = Point.AtCell(10, 60);
        match.Step([Command.Move(0, match.UnitsOf(0), 60, 60)]);
        Assert.Equal(2, match.Movement.Orders.Count);
        match.Run(800);
        Assert.InRange(match.World.CellsBetween(match.Units.Position(0), 60, 60), 0, 1);
        Assert.All(match.UnitsOf(0)[1..], u => Assert.InRange(match.World.CellsBetween(match.Units.Position(u), 60, 60), 28, 36));
    }

    [Fact]
    public void Someone_caught_by_the_water_swims_ashore()
    {
        var match = Make.FlatMatch(1);
        for (int z = -3; z <= 3; z++)
        for (int x = -3; x <= 3; x++) match.World.SetHeight(match.World.Index(x, z), -20);
        match.World.FillLowGround();
        match.Step([Command.Reshape(0, 30, 30, 1, 1)]);
        Assert.True(match.World.IsWater(match.World.CellAt(match.Units.Position(0))));
        match.Run(100);
        Assert.False(match.World.IsWater(match.World.CellAt(match.Units.Position(0))));
    }

    [Fact]
    public void People_outrun_shallow_water_but_not_a_deep_flood()
    {
        const int Person = 200;
        Assert.True(Fixed.One / World.FloodDelay(-10) < Person);
        Assert.True(Fixed.One / World.FloodDelay(-30) < Person);
        Assert.True(Fixed.One / World.FloodDelay(-60) > Person);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Nobody_ever_walks_into_water_or_through_a_cliff(ulong seed)
    {
        var match = new Simulation(new MatchSetup(seed, 7, 40));
        var random = new DeterministicRandom(seed);
        for (int tick = 0; tick < 800; tick++)
        {
            var before = Enumerable.Range(0, match.Units.Count).Select(match.Units.Position).ToArray();
            match.Step(Make.RandomCommands(random, match));
            for (int u = 0; u < before.Length; u++)
            {
                int from = match.World.CellAt(before[u]), to = match.World.CellAt(match.Units.Position(u));
                if (from == to || match.World.IsWater(from)) continue;
                int dx = match.World.CellDelta(match.World.XOf(from), match.World.XOf(to));
                int dz = match.World.CellDelta(match.World.ZOf(from), match.World.ZOf(to));
                int direction = Array.IndexOf(World.Neighbours, (dx, dz));
                Assert.True(direction >= 0, $"Unit {u} jumped by {dx}, {dz}.");
                Assert.NotEqual(0, match.World.StepCost(from, direction));
            }
        }
    }
}
