namespace Spiritseers.Simulation.Tests;

public class VillageTests
{
    private static Match Settle(int units = 5, int sizeLog2 = 9, ulong seed = 1) => new(new MatchSetup(seed, sizeLog2, units, 0, true), Make.Rules);

    /// <summary>A clear place for a building near the first player's depot.</summary>
    private static (int X, int Z) Room(Match match, string kind, int from = 4)
    {
        for (int r = from; r < 24; r++)
            foreach (int cell in match.World.Square(0, r))
                if (match.World.Spacing(0, cell) == r && match.Buildings.CanPlace(Make.Rules.Building(kind), cell)) return (match.World.XOf(cell), match.World.ZOf(cell));
        throw new InvalidOperationException("No room.");
    }

    private static Building Build(Match match, string kind)
    {
        var (x, z) = Room(match, kind);
        match.Step([Command.Build(0, Make.Rules.Building(kind), x, z)]);
        return match.Buildings.At(match.World.Index(x, z))!;
    }

    private static void RunUntil(Match match, int most, Func<bool> done)
    {
        for (int i = 0; i < most && !done(); i++) match.Step([]);
        Assert.True(done(), $"Not done after {most} ticks.");
    }

    private static Source Tree(Match match) => Source(match, "tree");
    private static Source Source(Match match, string kind) => match.Sources.All.First(s => s.Type.Id == kind);

    private static void Send(Match match, int cell, params int[] units) =>
        match.Step([Command.Work(0, units, match.World.XOf(cell), match.World.ZOf(cell))]);

    [Fact]
    public void Nobody_works_unless_told_to()
    {
        var match = Settle();
        var before = match.UnitsOf(0).Select(match.Units.Position).ToArray();
        match.Run(1000);
        Assert.All(match.Workers, w => Assert.True(w.IsFree));
        Assert.Equal(Make.Rules.Village.StartWood, match.Villages[0].Stock(Resource.Wood));
        Assert.All(match.UnitsOf(0), u => Assert.InRange(match.World.CellsBetween(match.Units.Position(u), before[u].X / Fixed.One, before[u].Z / Fixed.One), 0, 1));
    }

    [Theory]
    [InlineData("tree", Resource.Wood, Job.Wood)]
    [InlineData("berries", Resource.Food, Job.Food)]
    [InlineData("rock", Resource.Stone, Job.Stone)]
    public void People_told_to_gather_keep_at_it_for_both_players_alike(string kind, Resource resource, Job job)
    {
        var match = Settle();
        int cell = Source(match, kind).Cell;
        int other = match.World.Index(match.World.XOf(cell) + 256, match.World.ZOf(cell) + 256);
        int before = match.Villages[0].Stock(resource);
        // Unit 5 belongs to the other player and must not obey.
        match.Step([Command.Work(0, [0, 1, 2, 5], match.World.XOf(cell), match.World.ZOf(cell)),
            Command.Work(1, [6, 7, 8], match.World.XOf(other), match.World.ZOf(other))]);
        match.Run(2000);
        for (int u = 0; u < 3; u++) Assert.Equal(job, match.Workers[u].Job);
        Assert.True(match.Workers[5].IsFree && match.Workers[3].IsFree);
        Assert.InRange(match.Villages[0].Stock(resource) - before, 8, 60);
        Assert.InRange(match.Villages[1].Stock(resource) - before, 8, 60);
    }

    [Fact]
    public void When_a_tree_is_used_up_they_move_to_one_beside_it()
    {
        var match = Settle();
        var trees = match.Sources.All.Where(s => s.Type.Id == "tree").ToList();
        // The tree furthest from the depot in the first wood: the next one must be near it, not near the depot.
        var tree = trees.Where(t => match.World.Spacing(0, t.Cell) < 24).MaxBy(t => match.World.Distance(0, t.Cell))!;
        tree.Amount = 1;
        Send(match, tree.Cell, 0);
        RunUntil(match, 2000, () => match.Workers[0].Source is { } s && s != tree);
        Assert.InRange(match.World.Spacing(match.Workers[0].Source!.Cell, tree.Cell), 1, 3);
    }

    [Fact]
    public void Nothing_appears_from_nowhere()
    {
        var match = Settle();
        Send(match, Tree(match).Cell, 0, 1, 2, 3, 4);
        long Held() => match.Villages[0].Stock(Resource.Wood) + match.UnitsOf(0).Sum(u => (long)match.Workers[u].Load);
        long Trees() => match.Sources.All.Where(s => s.Type.Id == "tree").Sum(s => (long)s.Amount);
        long trees = Trees(), before = Held();
        match.Run(900);
        Assert.True(Held() > before);
        // Trees may have grown back a little in the meantime, never the other way round.
        Assert.InRange(Held() - before, trees - Trees(), trees - Trees() + 5);
    }

    [Theory]
    [InlineData("woodshed", "tree", true)]
    [InlineData("depot", "tree", true)]
    [InlineData("granary", "tree", false)]
    [InlineData("granary", "berries", true)]
    [InlineData("stoneyard", "rock", true)]
    [InlineData("woodshed", "rock", false)]
    public void Everyone_carries_to_the_nearest_store_that_takes_it(string kind, string gathered, bool used)
    {
        var match = Settle();
        match.Villages[0].Add(Resource.Wood, 100);
        var world = match.World;
        int source = Source(match, gathered).Cell;
        // Right beside what is gathered, on the side away from the first depot.
        int spot = world.Square(source, 9).Where(c => match.Buildings.CanPlace(Make.Rules.Building(kind), c) && world.Distance(0, c) > world.Distance(source, c) * 2)
            .MinBy(c => world.Distance(source, c));
        match.Step([Command.Build(0, Make.Rules.Building(kind), world.XOf(spot), world.ZOf(spot))]);
        var store = match.Buildings.At(spot)!;
        RunUntil(match, 3000, () => store.Done);
        Send(match, source, 0);
        RunUntil(match, 1500, () => match.Workers[0].Chore == Chore.ToDepot);
        Assert.Equal(used, match.Workers[0].Store == store);
        var resource = match.Workers[0].Carried;
        int before = match.Villages[0].Stock(resource);
        RunUntil(match, 600, () => match.Villages[0].Stock(resource) == before + 1);
    }

    [Fact]
    public void Building_sites_call_free_people_and_leave_the_others_alone()
    {
        var match = Settle();
        Send(match, Source(match, "berries").Cell, 0, 1, 2);
        var house = Build(match, "house");
        match.Run(100);
        Assert.Equal(2, match.Workers.Count(w => w.Place == house));
        for (int u = 0; u < 3; u++) Assert.Equal(Job.Food, match.Workers[u].Job);
        RunUntil(match, 3000, () => house.Done);
        match.Run(5);
        Assert.True(match.Workers[3].IsFree && match.Workers[4].IsFree);
    }

    [Fact]
    public void Builders_cut_the_wood_they_lack_and_no_more()
    {
        var match = Settle();
        match.Villages[0].Take(Resource.Wood, 1000);
        var house = Build(match, "house");
        RunUntil(match, 4000, () => house.Done);
        match.Run(400);
        Assert.Equal(0, match.Villages[0].Stock(Resource.Wood));
        Assert.Equal(0, match.Workers.Sum(w => w.Load));
    }

    [Fact]
    public void Newborns_go_where_their_house_sends_them()
    {
        var match = Settle();
        var house = Build(match, "house");
        RunUntil(match, 3000, () => house.Done);
        var world = match.World;
        var commands = new[] { Command.Rally(0, world.XOf(house.Cell), world.ZOf(house.Cell), Tree(match).Cell) };
        match.Step(commands);
        RunUntil(match, 6000, () => match.UnitsOf(0).Length >= 7);
        match.Run(20);
        foreach (int unit in match.UnitsOf(0).Skip(5)) Assert.Equal(Job.Wood, match.Workers[unit].Job);
        Assert.DoesNotContain(match.UnitsOf(0).Take(5), u => match.Workers[u].Job == Job.Wood);
    }

    [Fact]
    public void A_house_is_built_with_carried_wood()
    {
        var match = Settle();
        var house = Build(match, "house");
        Assert.True(house.IsSite);
        Assert.Equal(0, house.Wood);
        RunUntil(match, 3000, () => house.Done);
        Assert.Equal(house.Type.Wood, house.Wood);
    }

    private static Building Housed(Match match)
    {
        var house = Build(match, "house");
        RunUntil(match, 3000, () => house.Done);
        return house;
    }

    [Fact]
    public void Someone_fetches_food_from_the_depot_and_then_a_child_is_born()
    {
        var match = Settle();
        var village = match.Villages[0];
        var house = Housed(match);
        RunUntil(match, 200, () => match.Workers.Any(w => w.Place == house && w.Job == Job.Home && w.Load == Make.Rules.Village.LoadSize && w.Carried == Resource.Food));
        Assert.Equal(Make.Rules.Village.StartFood - house.Type.BirthFood, village.Stock(Resource.Food));
        RunUntil(match, 400, () => house.Food == house.Type.BirthFood);
        match.Run(house.Type.BirthTicks - 20);
        Assert.Equal(5, village.People);
        match.Run(40);
        Assert.Equal(6, village.People);
        Assert.Equal(6, match.UnitsOf(0).Length);
        Assert.Equal(5, match.Villages[1].People);
    }

    [Fact]
    public void A_village_grows_until_its_houses_are_full_and_spends_one_food_each()
    {
        var match = Settle();
        match.Villages[0].Add(Resource.Food, 100);
        match.Villages[0].Add(Resource.Wood, 100);
        Build(match, "house");
        Build(match, "house");
        RunUntil(match, 9000, () => match.Villages[0].People == 15);
        match.Run(1500);
        Assert.Equal(15, match.Villages[0].People);
        Assert.Equal(Make.Rules.Village.StartFood + 100 - 10, match.Villages[0].Stock(Resource.Food));
        Assert.All(match.Workers, w => Assert.True(w.IsFree && w.Load == 0));
    }

    [Fact]
    public void Food_is_only_ever_spent_on_children()
    {
        var match = Settle();
        match.Run(4000);
        Assert.Equal(Make.Rules.Village.StartFood, match.Villages[0].Stock(Resource.Food));
        match.Villages[0].Take(Resource.Food, 1000);
        Housed(match);
        match.Run(2000);
        Assert.Equal(5, match.Villages[0].People);
        Assert.All(match.Workers, w => Assert.True(w.IsFree));
    }

    [Fact]
    public void Someone_sent_to_a_house_looks_after_it_until_told_otherwise()
    {
        var match = Settle();
        var house = Housed(match);
        match.Run(5);
        Send(match, Source(match, "berries").Cell, 0, 1, 2, 3, 4);
        Send(match, house.Cell, 2);
        RunUntil(match, 1500, () => match.Villages[0].People == 6);
        match.Run(30);
        Assert.Equal(Job.Home, match.Workers[2].Job);
        Assert.Same(house, match.Workers[2].Place);
        // Gatherers bring food to the depot, never straight home.
        Assert.All(new[] { 0, 1, 3, 4 }, u => Assert.Equal(Job.Food, match.Workers[u].Job));
    }

    [Fact]
    public void A_child_on_the_way_is_not_lost_when_its_keeper_leaves()
    {
        var match = Settle();
        var house = Housed(match);
        RunUntil(match, 1000, () => house.Birth > 200);
        int keeper = match.Workers.ToList().FindIndex(w => w.Place == house);
        int stock = match.Villages[0].Stock(Resource.Food), done = house.Birth;
        Send(match, Source(match, "rock").Cell, keeper);
        Assert.InRange(house.Birth, done, done + 1);
        RunUntil(match, 900, () => match.Villages[0].People == 6);
        Assert.InRange(match.Villages[0].Stock(Resource.Food), stock - 1, stock);
    }

    [Fact]
    public void Farmers_feed_the_village_without_berries()
    {
        var match = Settle();
        foreach (var source in match.Sources.All.Where(s => s.Type.Id == "berries")) source.Amount = 0;
        var field = Build(match, "field");
        RunUntil(match, 3000, () => field.Done);
        Send(match, field.Cell, 0, 1);
        foreach (var source in match.Sources.All.Where(s => s.Type.Id == "berries")) source.AvoidUntil = int.MaxValue;
        int before = match.Villages[0].Stock(Resource.Food);
        match.Run(1200);
        Assert.True(match.Villages[0].Stock(Resource.Food) > before);
        Assert.Equal(2, match.UnitsOf(0).Count(u => match.Workers[u].Place == field));
    }

    [Fact]
    public void People_sent_somewhere_drop_their_job_and_stay_there()
    {
        var match = Settle();
        var (x, z) = Room(match, "house", 12);
        Send(match, Tree(match).Cell, 0);
        match.Run(100);
        Assert.Equal(Job.Wood, match.Workers[0].Job);
        match.Step([Command.Move(0, [0], x, z)]);
        Assert.Equal(Job.None, match.Workers[0].Job);
        RunUntil(match, 1000, () => match.Units.IsIdle(0));
        Assert.InRange(match.World.CellsBetween(match.Units.Position(0), x, z), 0, 3);
        match.Run(100);
        Assert.InRange(match.World.CellsBetween(match.Units.Position(0), x, z), 0, 3);
        match.Run(400);
        Assert.InRange(match.World.CellsBetween(match.Units.Position(0), x, z), 0, 3);
        Assert.True(match.Workers[0].IsFree);
    }

    [Fact]
    public void Buildings_need_free_and_level_ground()
    {
        var match = Settle();
        Assert.False(match.Buildings.CanPlace(Make.Rules.Building("house"), 0));
        Assert.False(match.Buildings.CanPlace(Make.Rules.Building("house"), match.World.Index(3, 0)));
        Assert.False(match.Buildings.CanPlace(Make.Rules.Building("house"), match.Sources.All[0].Cell));
        var (x, z) = Room(match, "house");
        int cell = match.World.Index(x, z), count = match.Buildings.All.Count;
        match.World.SetHeight(cell, match.World.Height(cell) + 30);
        Assert.False(match.Buildings.CanPlace(Make.Rules.Building("house"), cell));
        match.Step([Command.Build(0, Make.Rules.Building("house"), x, z)]);
        Assert.Equal(count, match.Buildings.All.Count);
    }

    [Fact]
    public void Nobody_stays_inside_a_new_building()
    {
        var match = Settle(20);
        var (x, z) = Room(match, "house");
        match.Step([Command.Move(0, match.UnitsOf(0), x, z)]);
        RunUntil(match, 1000, () => match.UnitsOf(0).All(match.Units.IsIdle));
        match.Step([Command.Build(0, Make.Rules.Building("house"), x, z)]);
        match.Run(100);
        Assert.DoesNotContain(match.UnitsOf(0), u => match.World.IsBlocked(match.World.CellAt(match.Units.Position(u))));
    }

    [Fact]
    public void Moving_the_ground_under_a_building_damages_it_or_brings_it_down()
    {
        Building After(int amount)
        {
            var match = Settle();
            var depot = match.Buildings.All[0];
            match.World.SetHeight(depot.Cell, match.World.Height(depot.Cell) + amount);
            match.Run(41);
            return depot;
        }
        Assert.Equal(Make.Rules.Building("depot").Health, After(4).Health);
        Assert.InRange(After(10).Health, 1, Make.Rules.Building("depot").Health - 1);
        Assert.True(After(30).Gone);
    }

    [Fact]
    public void A_village_without_a_depot_can_always_start_again()
    {
        var match = Settle();
        match.Villages[0].Take(Resource.Wood, 1000);
        match.Step([Command.Demolish(0, 0, 0)]);
        match.Villages[0].Take(Resource.Wood, 1000);
        Assert.True(match.Buildings.All[0].Gone);
        var depot = Build(match, "depot");
        RunUntil(match, 3000, () => depot.Done);
        int wood = match.Villages[0].Stock(Resource.Wood);
        Send(match, Tree(match).Cell, 0, 1);
        RunUntil(match, 2000, () => match.Villages[0].Stock(Resource.Wood) > wood);
    }

    [Fact]
    public void Only_the_owner_can_take_a_building_down()
    {
        var match = Settle();
        match.Step([Command.Demolish(1, 0, 0)]);
        Assert.False(match.Buildings.All[0].Gone);
    }

    [Fact]
    public void Trees_grow_back()
    {
        var match = Settle();
        var tree = match.Sources.All.Last(s => s.Type.Id == "tree");
        tree.Amount = 0;
        tree.AvoidUntil = int.MaxValue;
        match.Run(tree.Type.GrowTicks * 3);
        Assert.Equal(tree.Type.Amount, tree.Amount);
    }

}

/// <summary>Apart from the others so that both run at the same time.</summary>
public class BusyVillageTests
{
    private static Match Settle(int units, ulong seed) => new(new MatchSetup(seed, 7, units, 0, true), Make.Rules);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_busy_village_replays_exactly_and_its_books_always_balance(ulong seed)
    {
        ulong[] Play()
        {
            var match = Settle(20, seed);
            var random = new DeterministicRandom(seed);
            var sums = new ulong[250];
            for (int i = 0; i < 2500; i++)
            {
                var commands = Make.RandomCommands(random, match);
                int x = random.Next(40) - 20, z = random.Next(40) - 20, player = random.Next(2);
                if (player == 1) { x += 64; z += 64; }
                if (random.Next(20) == 0) commands.Add(Command.Build(player, match.Rules.Buildings[random.Next(match.Rules.Buildings.Count)], x, z));
                if (random.Next(150) == 0) commands.Add(Command.Demolish(player, x, z));
                if (random.Next(40) == 0) commands.Add(Command.Rally(player, x, z, match.Sources.All[random.Next(match.Sources.All.Count)].Cell));
                if (random.Next(30) == 0)
                {
                    int cell = match.Sources.All[random.Next(match.Sources.All.Count)].Cell;
                    commands.Add(Command.Work(player, match.UnitsOf(player).Take(4), match.World.XOf(cell), match.World.ZOf(cell)));
                }
                match.Step(commands);
                // A difference never heals, so looking now and then still finds it.
                if (i % 10 == 9) sums[i / 10] = match.Checksum();
                if (i % 50 == 0) CheckBooks(match);
            }
            return sums;
        }
        Assert.Equal(Play(), Play());
    }

    private static void CheckBooks(Match match)
    {
        foreach (var source in match.Sources.All)
        {
            Assert.Equal(match.Workers.Count(w => w.Source == source), source.Users);
            Assert.InRange(source.Amount, 0, source.Type.Amount);
        }
        foreach (var building in match.Buildings.All)
        {
            Assert.Equal(match.Workers.Count(w => w.Place == building), building.Users);
            Assert.InRange(building.Wood, 0, building.Type.Wood);
            Assert.InRange(building.Food, 0, building.Type.BirthFood);
        }
        // Taking a house down can leave people without a place, but nobody is born beyond the places.
        Assert.Equal(match.Units.Count, match.Workers.Count);
        Assert.All(match.Villages, v => Assert.All(Enum.GetValues<Resource>(), r => Assert.True(v.Stock(r) >= 0)));
        Assert.All(match.Workers, w => Assert.InRange(w.Load, 0, Make.Rules.Village.LoadSize));
    }
}
