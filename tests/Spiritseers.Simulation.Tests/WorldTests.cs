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
    public void Heights_stay_within_limits()
    {
        var world = Make.Flat();
        for (int i = 0; i < 50; i++) { world.Reshape(10, 10, 4, 100); world.Reshape(40, 40, 4, -100); }
        Assert.Equal(Make.Rules.Map.HighestDecimetres, world.Height(10, 10));
        Assert.Equal(Make.Rules.Map.LowestDecimetres, world.Height(40, 40));
    }
}
