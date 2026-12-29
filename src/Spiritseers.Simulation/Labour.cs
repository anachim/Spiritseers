namespace Spiritseers.Simulation;

public enum Job : byte { None, Food, Wood, Stone, Build, Home }

public enum Chore : byte { None, ToSource, Gather, ToDepot, Fetch, ToSite, Build, ToHome, Tend }

/// <summary>What one person is doing for the village.</summary>
public sealed class Worker
{
    public Job Job { get; internal set; }
    public Chore Chore { get; internal set; }
    public Resource Carried { get; internal set; }
    public int Load { get; internal set; }

    /// <summary>Has nothing to do, so a building site may call them.</summary>
    public bool IsFree => Job == Job.None;

    internal Source? Source;

    /// <summary>Field being worked, site being built, or house being looked after.</summary>
    internal Building? Place;
    internal Building? Store;

    /// <summary>Where the player sent them to work. When a tree is used up, the next one is looked for around here.</summary>
    internal int Spot = -1;
    internal int Timer, RestUntil, Slot;

    /// <summary>Waiting for a turn to work out the way.</summary>
    internal bool NeedsWay;
}

/// <summary>
/// Carries out what people were told to do: walking, gathering, carrying and building. Nobody picks a job
/// on their own, except that building sites and houses call free people nearby. Always processed in index order.
/// </summary>
public sealed class Labour
{
    private readonly World _world;
    private readonly Units _units;
    private readonly Movement _movement;
    private readonly Sources _sources;
    private readonly Buildings _buildings;
    private readonly Village[] _villages;
    private readonly VillageRules _rules;
    private readonly int _waysPerTick;
    private readonly List<Worker> _workers = [];
    private int _ways;
    private readonly List<Building> _births = [];

    internal Labour(World world, Units units, Movement movement, Sources sources, Buildings buildings, Village[] villages, Rules rules)
    {
        (_rules, _waysPerTick) = (rules.Village, rules.Engine.WorkerRoutesPerTick);
        (_world, _units, _movement, _sources, _buildings, _villages) = (world, units, movement, sources, buildings, villages);
        AddNewcomers();
    }

    public IReadOnlyList<Worker> Workers => _workers;

    /// <summary>Houses where a child was born in the last step.</summary>
    public IReadOnlyList<Building> Births => _births;

    public void AddNewcomers()
    {
        while (_workers.Count < _units.Count) _workers.Add(new Worker());
        foreach (var village in _villages) village.People = 0;
        for (int unit = 0; unit < _units.Count; unit++) _villages[_units.Owner(unit)].People++;
    }

    /// <summary>The player moved this person: drop the job, keep what is in their hands.</summary>
    public void Interrupt(int unit)
    {
        var worker = _workers[unit];
        Release(worker);
        (worker.Job, worker.Chore, worker.NeedsWay, worker.Spot) = (Job.None, Chore.None, false, -1);
        _movement.Halt(unit);
    }

    /// <summary>The job to be done on a cell, or none when there is only ground.</summary>
    public Job JobAt(int cell, int player)
    {
        if (_sources.At(cell) is { } source) return JobFor(source.Type.Gives);
        if (_buildings.At(cell) is not { } place || place.Owner != player) return Job.None;
        return place.IsSite ? Job.Build : place.Type.IsFarmed ? Job.Food : place.Type.RaisesChildren ? Job.Home : Job.None;
    }

    /// <summary>The player pointed at something to gather, farm, build or look after. They keep at it until told otherwise.</summary>
    public void Assign(List<int> units, int cell)
    {
        var place = _buildings.At(cell);
        var source = _sources.At(cell);
        foreach (int unit in units)
        {
            var job = JobAt(cell, _units.Owner(unit));
            if (job == Job.None) continue;
            _movement.Cancel(unit);
            Interrupt(unit);
            var worker = _workers[unit];
            (worker.Job, worker.Spot, worker.RestUntil) = (job, cell, 0);
            if (source != null) { if (source.Users < source.Type.Gatherers) ClaimSource(worker, source); }
            else if (place!.Users < MostUsers(place)) ClaimPlace(worker, place);
        }
    }

    public void Step(int tick)
    {
        _ways = _waysPerTick;
        _births.Clear();
        CountPlaces();
        if (tick % _rules.CallTicks == 0)
        {
            CallBuilders(tick);
            CallHome(tick);
        }
        for (int unit = 0; unit < _workers.Count; unit++)
        {
            var worker = _workers[unit];
            if (!_units.IsIdle(unit))
            {
                // On the long way to a place to dig: the only walk that belongs to a job.
                if (worker.Place?.Digging != null) continue;
                worker.RestUntil = tick + _rules.RestTicks;
            }
            if (tick < worker.RestUntil || _world.IsBlocked(_world.CellAt(_units.Position(unit)))) continue;
            Work(unit, worker, tick);
        }
    }

    /// <summary>Building sites take the closest free people. Whoever has a job is left alone.</summary>
    private void CallBuilders(int tick)
    {
        foreach (var site in _buildings.All)
        {
            if (!site.IsSite || tick < site.AvoidUntil) continue;
            while (site.Users < _rules.BuildersPerSite && Call(site, Job.Build, tick)) { }
        }
    }

    /// <summary>A house with room for a child and food in store takes one free person.</summary>
    private void CallHome(int tick)
    {
        foreach (var house in _buildings.All)
            if (house.Type.RaisesChildren && house.Users == 0 && tick >= house.AvoidUntil && CanRaise(house)) Call(house, Job.Home, tick);
    }

    private bool Call(Building place, Job job, int tick)
    {
        int best = -1, nearest = _rules.CallRange * Fixed.One;
        for (int unit = 0; unit < _workers.Count; unit++)
        {
            if (_units.Owner(unit) != place.Owner || !_workers[unit].IsFree || !_units.IsIdle(unit) || tick < _workers[unit].RestUntil) continue;
            int distance = _world.Distance(_world.CellAt(_units.Position(unit)), place.Cell);
            if (distance < nearest) (best, nearest) = (unit, distance);
        }
        if (best < 0) return false;
        Interrupt(best);
        _workers[best].Job = job;
        ClaimPlace(_workers[best], place);
        return true;
    }

    private void CountPlaces()
    {
        foreach (var village in _villages) village.Places = 0;
        foreach (var b in _buildings.All) if (b.Done) _villages[b.Owner].Places += b.Type.Places;
    }

    /// <summary>Whether this house can start or go on with a child: food for it, and a place to live once born.</summary>
    private bool CanRaise(Building house)
    {
        if (!house.Done) return false;
        var village = _villages[house.Owner];
        if (house.Food < house.Type.BirthFood && village.Stock(Resource.Food) < house.Type.BirthFood - house.Food && !_workers.Any(w => w.Place == house && w.Load > 0)) return false;
        // Children already on the way in other houses need places too.
        int expected = village.People + _births.Count(b => b.Owner == house.Owner);
        foreach (var b in _buildings.All)
            if (b != house && b.Owner == house.Owner && b.Done && (b.Food > 0 || _workers.Any(w => w.Place == b && w.Job == Job.Home && (w.Load > 0 || w.Chore == Chore.Fetch)))) expected++;
        return expected < village.Places;
    }

    private static Job JobFor(Resource resource) => (Job)((int)resource + 1);

    // ---- Places taken

    private static int MostUsers(Building place) => place.IsSite ? int.MaxValue : place.Type.IsFarmed ? place.Type.Farmers : 1;

    private static void ClaimSource(Worker worker, Source source)
    {
        ReleaseSource(worker);
        worker.Source = source;
        source.Users++;
    }

    private static void ClaimPlace(Worker worker, Building place)
    {
        Release(worker);
        worker.Place = place;
        worker.Slot = place.Users++;
    }

    private static void ReleaseSource(Worker worker)
    {
        if (worker.Source != null) worker.Source.Users--;
        worker.Source = null;
    }

    private static void Release(Worker worker)
    {
        ReleaseSource(worker);
        if (worker.Place != null) worker.Place.Users--;
        worker.Place = null;
    }

    // ---- One person

    private void Work(int unit, Worker worker, int tick)
    {
        var village = _villages[_units.Owner(unit)];
        if (worker.Chore == Chore.None)
        {
            if (worker.IsFree && worker.Load == 0) return;
            if (_ways <= 0) return;
            Decide(unit, worker, village, tick);
            if (worker.Chore == Chore.None) return;
        }
        if (worker.NeedsWay)
        {
            if (_ways <= 0) return;
            _ways--;
            var (goal, reach) = Goal(worker);
            if (!_movement.Walk(unit, goal, reach))
            {
                // Too far for a short trip. Whoever digs takes the same road as any other order, then tries again.
                if (worker.Place?.Digging != null && worker.Chore == Chore.ToSite && _movement.CanWalk(unit, goal)) _movement.Send([unit], goal);
                else GiveUp(worker, tick);
            }
            else worker.NeedsWay = false;
            return;
        }
        if (_movement.TripOf(unit) != null)
        {
            // Do not walk all the way to something that is no longer there.
            if (!StillThere(worker)) Stop(unit, worker);
            return;
        }

        if (!StillThere(worker)) { Stop(unit, worker); return; }
        var (place, within) = Goal(worker);
        if (_world.Spacing(_world.CellAt(_units.Position(unit)), place) > within)
        {
            // Pushed away, or the way closed on the walk.
            worker.NeedsWay = true;
            return;
        }
        switch (worker.Chore)
        {
            case Chore.ToSource:
                (worker.Chore, worker.Timer) = (Chore.Gather, 0);
                break;
            case Chore.Gather:
                Gather(worker);
                break;
            case Chore.ToDepot:
                village.Add(worker.Carried, worker.Load);
                worker.Load = 0;
                worker.Chore = Chore.None;
                break;
            case Chore.Fetch:
                bool forHome = worker.Job == Job.Home;
                int needed = Math.Min(_rules.LoadSize, forHome ? worker.Place!.Type.BirthFood - worker.Place.Food : Missing(worker));
                worker.Carried = forHome ? Resource.Food : Resource.Wood;
                worker.Load = village.Take(worker.Carried, needed);
                worker.Chore = Chore.None;
                break;
            case Chore.ToSite:
                var site = worker.Place!;
                if (worker.Load > 0 && worker.Carried == Resource.Wood)
                {
                    int given = Math.Min(worker.Load, site.Type.Wood - site.Wood);
                    site.Wood += given;
                    worker.Load -= given;
                }
                worker.Chore = site.Wood >= site.Type.Wood ? Chore.Build : Chore.None;
                break;
            case Chore.Build:
                worker.Place!.Work++;
                if (worker.Place.Done) Finish(worker);
                break;
            case Chore.ToHome:
                if (worker.Load > 0 && worker.Carried == Resource.Food)
                {
                    int brought = Math.Min(worker.Load, worker.Place!.Type.BirthFood - worker.Place.Food);
                    worker.Place.Food += brought;
                    worker.Load -= brought;
                }
                worker.Chore = worker.Place!.Food >= worker.Place.Type.BirthFood ? Chore.Tend : Chore.None;
                break;
            case Chore.Tend:
                var house = worker.Place!;
                if (house.Birth < house.Type.BirthTicks) house.Birth++;
                // The village may have lost a house meanwhile: then the child waits.
                if (house.Birth < house.Type.BirthTicks || village.People + _births.Count(b => b.Owner == house.Owner) >= village.Places) break;
                (house.Birth, house.Food) = (0, 0);
                _births.Add(house);
                worker.Chore = Chore.None;
                break;
        }
    }

    /// <summary>Nothing left to do: from now on they are free.</summary>
    private static void Finish(Worker worker)
    {
        Release(worker);
        (worker.Job, worker.Chore, worker.Spot) = (Job.None, Chore.None, -1);
    }

    private void Gather(Worker worker)
    {
        if (++worker.Timer < (worker.Source?.Type.GatherTicks ?? worker.Place!.Type.HarvestTicks)) return;
        worker.Timer = 0;
        worker.Carried = worker.Source?.Type.Gives ?? Resource.Food;
        worker.Load++;
        if (worker.Source != null) worker.Source.Amount--;
        // Builders only cut what their site still needs.
        int enough = worker.Job == Job.Build ? Math.Min(_rules.LoadSize, Missing(worker)) : _rules.LoadSize;
        if (worker.Load < enough && worker.Source is not { Amount: <= 0 }) return;
        if (worker.Source is { } source && (worker.Job == Job.Build || source.Amount < _rules.LoadSize)) ReleaseSource(worker);
        worker.Chore = Chore.None;
    }

    private void Decide(int unit, Worker worker, Village village, int tick)
    {
        int here = _world.CellAt(_units.Position(unit));
        if (worker.Job == Job.Build)
        {
            DecideBuilding(unit, worker, village, here, tick);
            return;
        }
        if (worker.Job == Job.Home)
        {
            DecideHome(unit, worker, village, here, tick);
            return;
        }
        if (worker.Load > 0)
        {
            if (NearestStore(worker.Carried, unit, here, tick, worker)) Head(worker, Chore.ToDepot);
            else worker.RestUntil = tick + _rules.RetryTicks;
        }
        else if (worker.Source != null || worker.Place != null || Choose(unit, worker, tick)) Head(worker, Chore.ToSource);
        else Finish(worker);
    }

    private void DecideBuilding(int unit, Worker worker, Village village, int here, int tick)
    {
        if (worker.Place is not { IsSite: true } site) { Finish(worker); return; }
        bool hasWood = worker.Load > 0 && worker.Carried == Resource.Wood;
        if (hasWood || site.Wood >= site.Type.Wood) { Head(worker, Chore.ToSite); return; }
        if (Missing(worker) <= 0)
        {
            // The rest is on its way.
            worker.RestUntil = tick + _rules.WaitTicks;
            return;
        }
        bool depot = NearestStore(worker.Load > 0 ? worker.Carried : Resource.Wood, unit, here, tick, worker);
        if (worker.Load > 0)
        {
            // Hands full of something else: put it away, or down when there is nowhere to put it.
            if (depot) Head(worker, Chore.ToDepot);
            else worker.Load = 0;
        }
        else if (depot && village.Stock(Resource.Wood) > 0) Head(worker, Chore.Fetch);
        else if (NearestSource(Resource.Wood, site.Cell, tick) is { } tree)
        {
            ClaimSource(worker, tree);
            Head(worker, Chore.ToSource);
        }
        else worker.RestUntil = tick + _rules.RetryTicks;
    }

    private void DecideHome(int unit, Worker worker, Village village, int here, int tick)
    {
        if (worker.Place is not { Done: true } house)
        {
            Release(worker);
            if (worker.Spot < 0 || !Choose(unit, worker, tick)) Finish(worker);
            return;
        }
        bool hasFood = worker.Load > 0 && worker.Carried == Resource.Food;
        bool useful = CanRaise(house);
        if (useful && (hasFood || house.Food >= house.Type.BirthFood)) Head(worker, Chore.ToHome);
        else if (worker.Load > 0)
        {
            if (NearestStore(worker.Carried, unit, here, tick, worker)) Head(worker, Chore.ToDepot);
            else worker.RestUntil = tick + _rules.RetryTicks;
        }
        else if (useful && NearestStore(Resource.Food, unit, here, tick, worker)) Head(worker, Chore.Fetch);
        // Nothing to do: whoever was only called is free again, whoever was sent waits at the door.
        else if (worker.Spot < 0) Finish(worker);
        else if (_world.Spacing(here, house.Cell) > house.Type.HalfSize + 1) Head(worker, Chore.ToHome);
        else worker.RestUntil = tick + _rules.WaitTicks;
    }

    private static void Head(Worker worker, Chore chore) => (worker.Chore, worker.NeedsWay) = (chore, true);

    private (int Cell, int Reach) Goal(Worker worker) => worker.Chore switch
    {
        Chore.ToDepot or Chore.Fetch => (worker.Store!.Cell, worker.Store.Type.HalfSize + 1),
        Chore.ToSite or Chore.Build when worker.Place!.Digging is { } way => (way.Front, 1),
        Chore.ToSite or Chore.Build or Chore.ToHome or Chore.Tend => (worker.Place!.Cell, worker.Place.Type.HalfSize + 1),
        _ when worker.Source != null => (worker.Source.Cell, 1),
        // Farmers stand apart inside their field.
        _ => (_world.Index(_world.XOf(worker.Place!.Cell) + worker.Slot % 2 * 2 - 1, _world.ZOf(worker.Place.Cell)), 1),
    };

    private static bool StillThere(Worker worker)
    {
        if (worker.Job == Job.Build && worker.Place is not { IsSite: true }) return false;
        if (worker.Job == Job.Home && worker.Place is not { Done: true }) return false;
        return worker.Chore switch
        {
            Chore.ToDepot or Chore.Fetch => worker.Store is { Done: true },
            Chore.ToSite or Chore.Build or Chore.ToHome or Chore.Tend => true,
            _ => worker.Source is { Amount: > 0 } || (worker.Job != Job.Build && worker.Place is { Done: true }),
        };
    }

    private void Stop(int unit, Worker worker)
    {
        _movement.Halt(unit);
        if (worker.Chore is Chore.ToSource or Chore.Gather)
        {
            ReleaseSource(worker);
            if (worker.Place is { IsSite: false, Done: false }) Release(worker);
        }
        (worker.Chore, worker.NeedsWay) = (Chore.None, false);
    }

    private void GiveUp(Worker worker, int tick)
    {
        int until = tick + _rules.AvoidTicks;
        if (worker.Chore is Chore.ToDepot or Chore.Fetch) worker.Store!.AvoidUntil = until;
        else if (worker.Chore == Chore.ToSource && worker.Source != null)
        {
            worker.Source.AvoidUntil = until;
            ReleaseSource(worker);
        }
        else if (worker.Place != null)
        {
            worker.Place.AvoidUntil = until;
            Release(worker);
        }
        (worker.Chore, worker.NeedsWay) = (Chore.None, false);
    }

    /// <summary>Wood the site still lacks for this builder, not counting what the others are bringing.</summary>
    private int Missing(Worker worker)
    {
        var site = worker.Place!;
        int missing = site.Type.Wood - site.Wood;
        foreach (var other in _workers)
        {
            if (other == worker || other.Place != site) continue;
            if (other.Chore is Chore.Fetch or Chore.ToSource or Chore.Gather) missing -= _rules.LoadSize;
            else if (other.Carried == Resource.Wood) missing -= other.Load;
        }
        return missing;
    }

    private bool NearestStore(Resource resource, int unit, int here, int tick, Worker worker)
    {
        worker.Store = _buildings.All
            .Where(b => b.Owner == _units.Owner(unit) && b.Type.Stores.Contains(resource) && b.Done && tick >= b.AvoidUntil)
            .MinBy(b => _world.Distance(here, b.Cell));
        return worker.Store != null;
    }

    private Source? NearestSource(Resource wanted, int centre, int tick)
    {
        _ways--;
        Source? best = null;
        int nearest = _rules.SearchRange * Fixed.One;
        foreach (var source in _sources.Near(centre, _rules.SearchRange))
        {
            if (source.Type.Gives != wanted || source.Users >= source.Type.Gatherers || source.Amount < _rules.LoadSize || tick < source.AvoidUntil) continue;
            int distance = _world.Distance(centre, source.Cell);
            if (distance < nearest) (best, nearest) = (source, distance);
        }
        return best;
    }

    /// <summary>Finds more of the same work around the place the player pointed at.</summary>
    private bool Choose(int unit, Worker worker, int tick)
    {
        var source = worker.Job == Job.Home ? null : NearestSource((Resource)((int)worker.Job - 1), worker.Spot, tick);
        int nearest = source == null ? _rules.SearchRange * Fixed.One : _world.Distance(worker.Spot, source.Cell);
        Building? field = null;
        if (worker.Job is Job.Food or Job.Home)
            foreach (var b in _buildings.All)
            {
                if ((worker.Job == Job.Home ? !b.Type.RaisesChildren : !b.Type.IsFarmed) || !b.Done || b.Owner != _units.Owner(unit) || b.Users >= MostUsers(b) || tick < b.AvoidUntil) continue;
                int distance = _world.Distance(worker.Spot, b.Cell);
                if (distance <= nearest) (field, nearest) = (b, distance);
            }
        if (field != null) ClaimPlace(worker, field);
        else if (source != null) ClaimSource(worker, source);
        return field != null || source != null;
    }
}
