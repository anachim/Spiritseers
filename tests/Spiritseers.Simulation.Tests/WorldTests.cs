namespace Spiritseers.Simulation.Tests;

public class WorldTests
{
    [Fact]
    public void The_world_has_no_edges()
    {
        var world = Make.Flat();
        Assert.Equal(world.Index(0, 5), world.Index(64, 5));
        Assert.Equal(world.Index(63, 63), world.Index(-1, -1));
        Assert.Equal(-2 * Fixed.One, world.Delta(1 * Fixed.One, 63 * Fixed.One));
        Assert.Equal(2 * Fixed.One, world.Delta(63 * Fixed.One, 1 * Fixed.One));
        Assert.Equal(World.StraightCost, world.StepCost(world.Index(63, 10), 0));
    }

    [Theory]
    [InlineData(4, World.StraightCost)]
    [InlineData(5, World.StraightCost * 2)]
    [InlineData(10, World.StraightCost * 2)]
    [InlineData(11, 0)]
    [InlineData(-10, World.StraightCost)]
    [InlineData(-11, 0)]
    public void Slope_decides_the_cost_of_a_step(int climb, int cost)
    {
        var world = Make.Flat();
        world.SetHeight(world.Index(11, 10), 20 + climb);
        Assert.Equal(cost, world.StepCost(world.Index(10, 10), 0));
    }

    [Fact]
    public void Diagonals_do_not_cut_through_corners()
    {
        var world = Make.Flat();
        Assert.Equal(World.DiagonalCost, world.StepCost(world.Index(10, 10), 4));
        world.SetHeight(world.Index(11, 10), 200);
        Assert.Equal(0, world.StepCost(world.Index(10, 10), 4));
    }

    [Fact]
    public void An_isolated_pit_stays_dry()
    {
        var world = Make.Flat();
        world.Reshape(20, 20, 5, -80);
        for (int i = 0; i < 100; i++) world.SpreadWater();
        Assert.True(world.Height(20, 20) < 0);
        Assert.False(world.IsWater(20, 20));
    }

    [Fact]
    public void A_channel_fills_a_pit_little_by_little()
    {
        var world = Make.Flat();
        world.SetHeight(world.Index(5, 20), -30);
        world.FillLowGround();
        for (int x = 6; x <= 20; x++) world.SetHeight(world.Index(x, 20), -30);
        int delay = World.FloodDelay(-30);
        for (int i = 0; i < delay; i++) world.SpreadWater();
        Assert.True(world.IsWater(6, 20));
        Assert.False(world.IsWater(7, 20));
        for (int i = 0; i < 14 * delay; i++) world.SpreadWater();
        Assert.True(world.IsWater(20, 20));
        Assert.All(world.WaterFront, c => Assert.True(world.IsWater(c)));
    }

    [Fact]
    public void A_dam_dries_only_what_it_raises_and_a_reopened_dam_floods_again()
    {
        var world = Make.Flat();
        for (int x = 5; x <= 20; x++) world.SetHeight(world.Index(x, 20), -30);
        world.FillLowGround();
        world.SetHeight(world.Index(12, 20), 10);
        for (int i = 0; i < 300; i++) world.SpreadWater();
        Assert.False(world.IsWater(12, 20));
        Assert.True(world.IsWater(11, 20));
        Assert.True(world.IsWater(13, 20));
        world.SetHeight(world.Index(12, 20), -10);
        for (int i = 0; i < 20; i++) world.SpreadWater();
        Assert.True(world.IsWater(12, 20));
    }

    [Fact]
    public void Water_runs_faster_down_a_deeper_channel()
    {
        int TicksToFill(int depth)
        {
            var world = Make.Flat();
            world.SetHeight(world.Index(5, 20), -depth);
            world.FillLowGround();
            for (int x = 6; x <= 20; x++) world.SetHeight(world.Index(x, 20), -depth);
            int ticks = 0;
            for (; !world.IsWater(20, 20); ticks++) world.SpreadWater();
            return ticks;
        }
        Assert.Equal(15 * 14, TicksToFill(5));
        Assert.Equal(15 * 9, TicksToFill(30));
        Assert.Equal(15 * 4, TicksToFill(60));
        Assert.Equal(15 * 4, TicksToFill(100));
    }

    [Fact]
    public void Digging_next_to_water_does_not_restart_its_advance()
    {
        var world = Make.Flat();
        world.SetHeight(world.Index(5, 20), -30);
        world.FillLowGround();
        for (int i = 0; i < 9; i++)
        {
            world.SetHeight(world.Index(6, 20), -30 - i % 2);
            Assert.InRange(world.WaterFront.Count, 1, 1);
            world.SpreadWater();
        }
        Assert.True(world.IsWater(6, 20));
    }

    [Fact]
    public void Heights_stay_within_limits()
    {
        var world = Make.Flat();
        for (int i = 0; i < 50; i++) { world.Reshape(10, 10, 4, 100); world.Reshape(40, 40, 4, -100); }
        Assert.Equal(World.MaxHeight, world.Height(10, 10));
        Assert.Equal(World.MinHeight, world.Height(40, 40));
    }
}
