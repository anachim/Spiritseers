namespace Spiritseers.Simulation.Tests;

public class PathTests
{
    public static TheoryData<ulong> Seeds => [.. Enumerable.Range(1, 12).Select(i => (ulong)i)];

    /// <summary>Exact costs to the goal over the whole world, written independently of the real search.</summary>
    private static int[] ExactCosts(World world, int goal)
    {
        var cost = new int[world.CellCount];
        Array.Fill(cost, int.MaxValue);
        var open = new PriorityQueue<int, int>();
        cost[goal] = 0;
        open.Enqueue(goal, 0);
        while (open.TryDequeue(out int cell, out int at))
        {
            if (at != cost[cell]) continue;
            for (int d = 0; d < 8; d++)
            {
                var (dx, dz) = World.Neighbours[d];
                int from = world.Index(world.XOf(cell) - dx, world.ZOf(cell) - dz);
                int step = world.StepCost(from, d);
                if (step == 0 || at + step >= cost[from]) continue;
                cost[from] = at + step;
                open.Enqueue(from, at + step);
            }
        }
        return cost;
    }

    [Theory, MemberData(nameof(Seeds))]
    public void Reachability_and_length_match_an_exact_search(ulong seed)
    {
        var world = Make.Random(seed);
        var regions = new RegionMap(world);
        var paths = new PathFinder(world, regions);
        var random = new DeterministicRandom(seed);
        long total = 0, best = 0;
        for (int n = 0; n < 25; n++)
        {
            int goal = random.Next(world.CellCount), start = random.Next(world.CellCount);
            if (world.IsWater(goal) || world.IsWater(start)) continue;
            int exact = ExactCosts(world, goal)[start];
            paths.Flood(regions.RegionOf(start));
            Assert.Equal(exact != int.MaxValue, paths.Reached(goal));
            if (exact == int.MaxValue) continue;

            var field = paths.Build(goal, [start]);
            int found = field.CostAt(world, start);
            Assert.InRange(found, exact, exact * 3 / 2 + 60);
            total += found;
            best += exact;

            // Following the field must really arrive, one legal step at a time.
            int cell = start, steps = 0;
            while (cell != goal && steps++ < world.CellCount) cell = field.NextFrom(world, cell);
            Assert.Equal(goal, cell);
        }
        Assert.True(total <= best * 105 / 100, $"Routes are {total * 100 / Math.Max(best, 1) - 100}% longer than the best ones.");
    }

    [Theory, MemberData(nameof(Seeds))]
    public void Updating_changed_chunks_equals_rebuilding_everything(ulong seed)
    {
        var world = Make.Random(seed);
        var regions = new RegionMap(world);
        var random = new DeterministicRandom(seed + 100);
        for (int n = 0; n < 40; n++)
        {
            world.Reshape(random.Next(64), random.Next(64), 1 + random.Next(6), random.Next(160) - 80);
            world.SpreadWater();
            foreach (int cell in world.Changes) regions.MarkCell(cell);
            world.Changes.Clear();
            regions.Refresh();
        }
        var fresh = new RegionMap(world);
        for (int cell = 0; cell < world.CellCount; cell++)
        {
            int region = regions.RegionOf(cell);
            Assert.Equal(fresh.RegionOf(cell), region);
            if (region >= 0) Assert.Equal(fresh.Links(region), regions.Links(region));
        }
    }

    [Fact]
    public void A_small_edit_only_rebuilds_nearby_chunks()
    {
        var world = Make.Flat(9);
        var regions = new RegionMap(world);
        long before = regions.RebuiltChunks;
        world.Reshape(200, 200, 5, 50);
        foreach (int cell in world.Changes) regions.MarkCell(cell);
        regions.Refresh();
        Assert.InRange(regions.RebuiltChunks - before, 1, 4);
    }

    [Fact]
    public void The_short_way_crosses_the_border()
    {
        var world = Make.Flat(9);
        var paths = new PathFinder(world, new RegionMap(world));
        int start = world.Index(500, 10), goal = world.Index(12, 10);
        var field = paths.Build(goal, [start]);
        Assert.Equal(24 * World.StraightCost, field.CostAt(world, start));
        Assert.InRange(field.CoveredChunks, 1, 40);
    }

    [Fact]
    public void An_unreachable_goal_becomes_the_nearest_reachable_place()
    {
        var world = Make.Flat();
        for (int z = 20; z <= 40; z++)
        for (int x = 20; x <= 40; x++)
            if (x is 20 or 40 || z is 20 or 40) world.SetHeight(world.Index(x, z), 200);
        var regions = new RegionMap(world);
        var paths = new PathFinder(world, regions);
        paths.Flood(regions.RegionOf(world.Index(5, 30)));
        Assert.Equal(world.Index(19, 30), paths.NearestReached(world.Index(23, 30)));
    }
}
