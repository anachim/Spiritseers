namespace Spiritseers.Simulation.Tests;

public class RampTests
{
    private const int Edge = 15, Wide = 24;
    private static readonly BuildingType Ramp = Make.Rules.Building("ramp");
    private static readonly int Steepest = Make.Rules.Movement.SteepestClimbDecimetres;

    /// <summary>A village beside a table mountain with walls too steep to climb.</summary>
    private static Match Settle(int rise = 60, int people = 5)
    {
        var match = new Match(new MatchSetup(1, 9, people, 0, true), Make.Rules);
        var world = match.World;
        for (int z = -Wide - 2; z <= Wide + 2; z++)
        for (int x = Edge - 5; x <= Edge + Wide * 2 + 2; x++)
        {
            bool above = x >= Edge && x <= Edge + Wide * 2 && Math.Abs(z) <= Wide;
            world.SetHeight(world.Index(x, z), 30 + (above ? rise : 0));
        }
        match.Step([]);
        return match;
    }

    private static Building Start(Match match, int x, int z)
    {
        match.Step([Command.Build(0, Ramp, x, z)]);
        return match.Buildings.All[^1];
    }

    private static void Finish(Match match, Building ramp, int most = 8000)
    {
        for (int i = 0; i < most && !ramp.Gone; i++) match.Step([]);
        Assert.True(ramp.Gone, $"Only {ramp.Digging!.Dug} rows of {ramp.Digging.Rows} after {most} ticks.");
    }

    [Fact]
    public void A_wall_that_cannot_be_climbed_is_climbed_after_the_work()
    {
        var match = Settle();
        int top = match.World.Index(Edge + 15, 0);
        Assert.False(match.Movement.CanReach(top, 0));
        var ramp = Start(match, Edge, 0);
        Assert.Equal(match.World.Index(Edge - 1, 0), ramp.Cell);
        match.Step([Command.Work(0, [0, 1, 2, 3, 4], Edge - 1, 0)]);
        int before = match.Tick;
        Finish(match, ramp);
        // One or two minutes with five people, walk included.
        Assert.InRange((match.Tick - before) / Match.TicksPerSecond, 60, 120);
        Assert.True(match.Movement.CanReach(top, 0));
        Assert.All(match.Workers, w => Assert.True(w.IsFree));

        match.Step([Command.Move(0, [0], match.World.XOf(top), match.World.ZOf(top))]);
        match.Run(1000);
        Assert.InRange(match.World.Spacing(match.World.CellAt(match.Units.Position(0)), top), 0, 1);
    }

    [Fact]
    public void It_only_takes_ground_away_and_only_from_its_way()
    {
        var match = Settle();
        var before = match.World.Heights.ToArray();
        var ramp = Start(match, Edge, 0);
        var way = ramp.Digging!.Cells.ToHashSet();
        Finish(match, ramp);
        for (int c = 0; c < match.World.CellCount; c++)
        {
            Assert.True(match.World.Height(c) <= before[c]);
            if (!way.Contains(c)) Assert.Equal(before[c], match.World.Height(c));
        }
    }

    [Fact]
    public void Free_people_come_on_their_own_and_wood_is_not_needed()
    {
        var match = Settle();
        match.Villages[0].Take(Resource.Wood, 1000);
        Finish(match, Start(match, Edge, 0));
        Assert.Equal(0, match.Villages[0].Stock(Resource.Wood));
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(-1)]
    [InlineData(0)]
    public void A_click_near_the_wall_finds_its_foot(int away)
    {
        var match = Settle();
        var way = Digging.Plan(match.World, Ramp.Digs!, match.World.Index(Edge + away, 3));
        Assert.Equal(match.World.Index(Edge - 1, 3), way!.Foot);
    }

    [Fact]
    public void It_is_refused_where_it_makes_no_sense()
    {
        var match = Settle();
        var world = match.World;
        bool Can(int x, int z) => match.CanBuild(0, Ramp, world.Index(x, z));
        Assert.True(Can(Edge, 0));
        // Flat ground, below and on top.
        Assert.False(Can(Edge - 9, 0));
        Assert.False(Can(Edge + 20, 0));
        // Over a building, or beside one.
        int spot = world.Index(Edge + 4, 10);
        match.Buildings.Place(Make.Rules.Building("house"), 0, spot);
        Assert.False(Can(Edge, 10));
        Assert.False(Can(Edge, 13));
        Assert.True(Can(Edge, 16));
    }

    [Fact]
    public void It_is_refused_where_nobody_can_get()
    {
        var match = Settle();
        // A second step on top: its foot is up there, out of reach.
        for (int z = -5; z <= 5; z++)
        for (int x = Edge + 14; x <= Edge + 40; x++) match.World.SetHeight(match.World.Index(x, z), 130);
        match.Step([]);
        int upper = match.World.Index(Edge + 14, 0);
        Assert.True(match.Buildings.CanPlace(Ramp, upper));
        Assert.False(match.CanBuild(0, Ramp, upper));
        int count = match.Buildings.All.Count;
        match.Step([Command.Build(0, Ramp, Edge + 14, 0)]);
        Assert.Equal(count, match.Buildings.All.Count);
    }

    [Fact]
    public void It_does_not_come_out_over_a_drop()
    {
        var match = Settle();
        // A thin wall: beyond it the ground is as low as before.
        for (int z = 10; z <= 20; z++)
        for (int x = Edge + 3; x <= Edge + 30; x++) match.World.SetHeight(match.World.Index(x, z), 30);
        Assert.False(match.Buildings.CanPlace(Ramp, match.World.Index(Edge, 15)));
    }

    [Fact]
    public void The_way_can_be_walked_row_by_row_while_it_is_dug()
    {
        var match = Settle();
        var ramp = Start(match, Edge, 0);
        while (!ramp.Gone)
        {
            match.Run(20);
            var world = match.World;
            for (int row = 1; row <= ramp.Digging!.Dug; row++)
                Assert.InRange(world.Height(world.Index(Edge - 1 + row, 0)) - world.Height(world.Index(Edge - 2 + row, 0)), 0, Steepest);
        }
    }

    [Fact]
    public void People_go_and_dig_even_very_far_away()
    {
        var match = new Match(new MatchSetup(3, 9, 5, 0, true), Make.Rules);
        var world = match.World;
        int home = match.Buildings.All[0].Cell;
        // The first places found at growing distances, up to the other side of the world.
        foreach (int away in new[] { 90, 150, 220 })
        {
            int cell = world.Square(home, away).First(c => world.Spacing(home, c) == away && match.CanBuild(0, Ramp, c));
            var ramp = Start(match, world.XOf(cell), world.ZOf(cell));
            match.Step([Command.Work(0, [0, 1, 2, 3, 4], world.XOf(ramp.Cell), world.ZOf(ramp.Cell))]);
            Finish(match, ramp, 15_000);
            Assert.Equal(ramp.Digging!.Rows, ramp.Digging.Dug);
        }
    }

    [Theory]
    [InlineData(2, 12, true)]
    [InlineData(2, 80, true)]
    [InlineData(2, -40, false)]
    [InlineData(-1, 40, false)]
    [InlineData(-1, -40, false)]
    public void Ground_that_changes_never_leaves_it_stuck(int at, int amount, bool finished)
    {
        var match = Settle();
        var ramp = Start(match, Edge, 0);
        while (ramp.Digging!.Dug < 3) match.Step([]);
        match.Step([Command.Reshape(1, Edge + at, 0, 2, amount)]);
        Finish(match, ramp);
        Assert.Equal(finished, ramp.Digging.Dug == ramp.Digging.Rows);
        Assert.All(match.Workers, w => Assert.True(w.IsFree || w.Place!.Gone));
        match.Run(100);
        Assert.All(match.Workers, w => Assert.True(w.IsFree));
    }

    [Fact]
    public void A_match_with_a_ramp_plays_back_and_the_checksum_knows_it()
    {
        ulong Play(int most, Action<Match>? change = null)
        {
            var match = Settle();
            var ramp = Start(match, Edge, 0);
            for (int i = 0; i < most; i++) match.Step([]);
            Assert.False(ramp.Gone);
            Assert.InRange(ramp.Digging!.Dug, 1, ramp.Digging.Rows - 1);
            change?.Invoke(match);
            return match.Checksum();
        }
        // The same on every computer. Changing the rules changes it on purpose, and then it is updated here.
        Assert.Equal(3097420414326987292UL, Play(1500));
        Assert.NotEqual(Play(1500), Play(1500, m => m.Buildings.All[^1].Digging!.Dug++));
        Assert.NotEqual(Play(1500), Play(1500, m => m.Buildings.All[^1].Digging!.Bottom++));
        Assert.NotEqual(Play(1500), Play(1500, m => m.Buildings.All[^1].Digging!.Before[^1]++));
    }

    /// <summary>One match through everything that can happen to a ramp, with the state it must reach on every computer.</summary>
    [Fact]
    public void Ramps_finished_cancelled_and_broken_give_the_same_result_everywhere()
    {
        ulong Play()
        {
            var match = new Match(new MatchSetup(3, 9, 5, 0, true), Make.Rules);
            var world = match.World;
            int home = match.Buildings.All[0].Cell;
            Building Begin(int away, bool wait)
            {
                int cell = world.Square(home, away).First(c => world.Spacing(home, c) == away && match.CanBuild(0, Ramp, c));
                var ramp = Start(match, world.XOf(cell), world.ZOf(cell));
                match.Step([Command.Work(0, [0, 1, 2, 3, 4], world.XOf(ramp.Cell), world.ZOf(ramp.Cell))]);
                for (int i = 0; wait && i < 8000 && ramp.Digging!.Dug < 2; i++) match.Step([]);
                return ramp;
            }
            // Too far for a short trip, so they take the long road.
            var finished = Begin(150, false);
            Finish(match, finished, 15_000);
            Assert.Equal(finished.Digging!.Rows, finished.Digging.Dug);

            var cancelled = Begin(90, true);
            Assert.InRange(cancelled.Digging!.Dug, 2, cancelled.Digging.Rows - 1);
            match.Step([Command.Demolish(0, world.XOf(cancelled.Cell), world.ZOf(cancelled.Cell))]);
            Assert.True(cancelled.Gone);

            var broken = Begin(60, true);
            Assert.InRange(broken.Digging!.Dug, 2, broken.Digging.Rows - 1);
            match.Step([Command.Reshape(1, world.XOf(broken.Cell), world.ZOf(broken.Cell), 1, -40)]);
            match.Run(40);
            Assert.True(broken.Gone);
            return match.Checksum();
        }
        Assert.Equal(9923839451894310374UL, Play());
    }
}
