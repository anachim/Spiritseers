namespace Spiritseers.Simulation.Tests;

public class WaterTests
{
    private static void Run(World world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Water.Step();
    }

    private static int Depth(World world, int x, int z) => world.Water.Depths[world.Index(x, z)];

    /// <summary>A small deep sea with a straight trench dug from it, 15 cells long.</summary>
    private static World Trench(int depth)
    {
        var world = Make.Flat();
        for (int z = 17; z <= 23; z++)
        for (int x = 0; x <= 5; x++) world.SetHeight(world.Index(x, z), -90);
        world.FillLowGround();
        for (int x = 6; x <= 20; x++) world.SetHeight(world.Index(x, 20), -depth);
        return world;
    }

    [Fact]
    public void An_isolated_pit_stays_dry()
    {
        var world = Make.Flat();
        world.Reshape(20, 20, 5, -80);
        Run(world, 200);
        Assert.True(world.Height(20, 20) < 0);
        Assert.Equal(0, Depth(world, 20, 20));
    }

    [Fact]
    public void A_channel_fills_from_the_bottom_up_to_the_sea()
    {
        var world = Trench(30);
        world.Water.Step();
        Assert.Equal(0, Depth(world, 20, 20));
        while (Depth(world, 20, 20) == 0) world.Water.Step();
        Assert.InRange(Depth(world, 20, 20), 1, 1500);
        Run(world, 1500);
        Assert.InRange(world.Water.Level(world.Index(20, 20)), -50, 50);
        Assert.True(world.IsWater(20, 20));
    }

    [Fact]
    public void Water_runs_faster_down_a_deeper_channel()
    {
        int TicksToArrive(int depth)
        {
            var world = Trench(depth);
            int ticks = 0;
            for (; Depth(world, 20, 20) < 50 && ticks < 5000; ticks++) world.Water.Step();
            return ticks;
        }
        int shallow = TicksToArrive(5), middle = TicksToArrive(20), deep = TicksToArrive(60);
        Assert.True(deep < middle && middle < shallow && shallow < 1000, $"{shallow}, {middle}, {deep}");
    }

    [Fact]
    public void A_dam_keeps_the_water_behind_it()
    {
        var world = Trench(30);
        Run(world, 1500);
        world.SetHeight(world.Index(12, 20), 20);
        Run(world, 500);
        Assert.False(world.IsWater(12, 20));
        Assert.InRange(world.Water.Level(world.Index(18, 20)), -400, 300);
        Assert.True(world.IsWater(11, 20) && world.IsWater(13, 20));
    }

    [Fact]
    public void A_lake_above_the_sea_spills_over_its_lowest_edge()
    {
        var world = Make.Flat();
        for (int z = 24; z <= 40; z++)
        for (int x = 24; x <= 40; x++)
            if (x is 24 or 40 || z is 24 or 40) world.SetHeight(world.Index(x, z), 60);
        world.SetHeight(world.Index(40, 32), 40);
        world.Water.AddSpring(world.Index(32, 32));
        Run(world, 6000);
        Assert.InRange(world.Water.Level(world.Index(30, 30)), 4000, 4800);
        Assert.True(Depth(world, 42, 32) > 0);
        Assert.Equal(0, Depth(world, 32, 24));
    }

    [Fact]
    public void Water_is_never_created_and_only_thin_films_soak_away()
    {
        var world = Make.Flat();
        for (int z = 0; z < 64; z++)
        for (int x = 0; x < 64; x++)
            world.SetHeight(world.Index(x, z), Math.Min(300, 20 + 10 * Math.Max(Math.Abs(x - 32), Math.Abs(z - 32))));
        world.Water.AddSpring(world.Index(38, 32));
        Run(world, 400);
        long held = 0;
        foreach (int depth in world.Water.Depths)
        {
            Assert.True(depth >= 0);
            held += depth;
        }
        long given = 400 * 5 * Make.Rules.Water.SpringFlow;
        Assert.InRange(held, given * 90 / 100, given);
    }

    [Fact]
    public void Still_water_stops_costing_time()
    {
        var world = Trench(30);
        Run(world, 3000);
        Assert.InRange(world.Water.ActiveCells, 0, 10);
    }

    [Fact]
    public void Shallow_water_can_be_forded_and_small_waves_do_not_toggle_it()
    {
        var world = Make.Flat();
        world.SetHeight(world.Index(10, 10), -4);
        world.SetHeight(world.Index(20, 20), -5);
        world.FillLowGround();
        Assert.False(world.IsWater(10, 10));
        Assert.True(world.IsWater(20, 20));
        // Raising the bed a little leaves 400 mm: not enough to turn deep, still too much to reopen.
        world.SetHeight(world.Index(20, 20), -4);
        Assert.True(world.IsWater(20, 20));
        world.SetHeight(world.Index(20, 20), -3);
        Assert.False(world.IsWater(20, 20));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Rivers_run_down_to_the_sea(ulong seed)
    {
        var match = new Match(new MatchSetup(seed, 8, 5, 2), Make.Rules);
        Assert.Equal(2, match.World.Water.Springs.Count);
        long before = Land(match.World);
        match.Run(600);
        long grown = Land(match.World) - before;
        // The springs gave this much more: a river that reached the sea carries most of it away.
        Assert.True(grown < 600L * 2 * 5 * Make.Rules.Water.SpringFlow, $"Rivers kept {grown}.");

        static long Land(World world)
        {
            long sum = 0;
            for (int i = 0; i < world.CellCount; i++) if (!world.Water.IsSea(i)) sum += world.Water.Depths[i];
            return sum;
        }
    }

    /// <summary>Share of the springs' water that enters the sea, in percent.</summary>
    private static long ReachesTheSea(World world, int ticks)
    {
        var water = world.Water;
        long arrived = 0;
        for (int t = 0; t < ticks; t++)
        {
            water.Step();
            if (t % 10 != 0) continue;
            for (int cell = 0; cell < world.CellCount; cell++)
            {
                int x = world.XOf(cell), z = world.ZOf(cell);
                Count(cell, world.Index(x + 1, z), water.EastFlows[cell]);
                Count(cell, world.Index(x, z + 1), water.SouthFlows[cell]);
            }
        }
        return arrived / 256 * 10 * 100 / ((long)ticks * water.Springs.Count * 5 * Make.Rules.Water.SpringFlow);

        void Count(int from, int to, int flow)
        {
            if (water.IsSea(from) != water.IsSea(to)) arrived += water.IsSea(to) ? flow : -flow;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_river_is_not_lost_on_its_way_down_a_mountain(bool dug)
    {
        var world = MountainSide();
        if (dug) for (int x = 6; x < 56; x++) world.Reshape(x, 32, 3, -15);
        world.Water.AddSpring(world.Index(6, 32));
        Run(world, 2400);
        Assert.InRange(ReachesTheSea(world, 600), 80, 105);
    }

    [Fact]
    public void Most_of_the_rivers_on_a_real_map_reach_the_sea()
    {
        var world = new Match(new MatchSetup(3, 9, 5, 3), Make.Rules).World;
        Assert.InRange(ReachesTheSea(world, 1200), 60, 105);
    }

    [Fact]
    public void A_slope_dries_up_once_its_spring_stops()
    {
        var world = MountainSide();
        world.Water.AddSpring(world.Index(6, 32));
        Run(world, 600);
        world.Water.ClearSprings();
        Run(world, 3000);
        // The shore itself may stay damp, level with the sea.
        int wet = Enumerable.Range(0, world.CellCount).Count(c => !world.Water.IsSea(c) && world.Water.Depths[c] > 2);
        Assert.Equal(0, wet);
        Assert.Equal(0, world.Water.ActiveCells);
    }

    /// <summary>A long steep slope with the sea at its foot.</summary>
    private static World MountainSide()
    {
        var world = Make.Flat();
        for (int z = 0; z < 64; z++)
        for (int x = 0; x < 64; x++)
            world.SetHeight(world.Index(x, z), x > 55 ? -50 : 300 - Math.Abs(x - 4) * 6);
        world.FillLowGround();
        return world;
    }
}
