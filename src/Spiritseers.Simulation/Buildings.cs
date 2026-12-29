namespace Spiritseers.Simulation;

public sealed class Building
{
    public required BuildingType Type { get; init; }
    public required int Owner { get; init; }
    public required int Cell { get; init; }

    /// <summary>All the ground it takes.</summary>
    public required IReadOnlyList<int> Cells { get; init; }

    /// <summary>The way it digs, if that is what it does.</summary>
    public Digging? Digging { get; init; }

    /// <summary>Height of the ground it was built on. Moving that ground damages it.</summary>
    internal int[] Ground { get; init; } = [];

    public int Wood { get; internal set; }
    public int Work { get; internal set; }
    public int Health { get; internal set; }

    /// <summary>Collapsed or taken down. The place in the list stays, so indices never move.</summary>
    public bool Gone { get; internal set; }
    internal int Users;
    internal int AvoidUntil;

    /// <summary>Food brought home for the next child.</summary>
    public int Food { get; internal set; }

    /// <summary>Ticks spent at home since the food arrived.</summary>
    public int Birth { get; internal set; }

    /// <summary>Where the people who come out go. Without one they stay near.</summary>
    public Flag? Flag { get; internal set; }

    public bool Done => !Gone && Work >= Type.BuildTicks;
    public bool IsSite => !Gone && Work < Type.BuildTicks;
}

/// <summary>Everything built, and the rules on where and how it stands.</summary>
public sealed class Buildings
{
    private readonly World _world;
    private readonly Sources _sources;
    private readonly VillageRules _rules;
    private readonly List<Building> _all = [];
    private readonly Dictionary<int, Building> _byCell = [];

    internal Buildings(World world, Sources sources, VillageRules rules)
    {
        (_world, _sources, _rules) = (world, sources, rules);
        Flags = new Flags(_all);
    }

    public Flags Flags { get; }

    public IReadOnlyList<Building> All => _all;
    public Building? At(int cell) => _byCell.GetValueOrDefault(cell);

    public bool CanPlace(BuildingType type, int cell)
    {
        if (type.Digs is { } digs)
            return Digging.Plan(_world, digs, cell) is { } way && !_world.IsBlocked(way.Top)
                && way.Cells.Append(way.Foot).All(c => !_world.IsBlocked(c) && _world.Square(c, 1).All(near => !_byCell.ContainsKey(near)));
        int low = int.MaxValue, high = int.MinValue;
        foreach (int c in _world.Square(cell, type.HalfSize))
        {
            if (_world.IsBlocked(c) || _world.Water.Depths[c] > 0 || _sources.At(c) != null) return false;
            low = Math.Min(low, _world.Height(c));
            high = Math.Max(high, _world.Height(c));
        }
        // One free cell all around, so people can always walk between two buildings.
        return high - low <= _rules.MostUnevenDecimetres && _world.Square(cell, type.HalfSize + 1).All(c => !_byCell.ContainsKey(c));
    }

    internal Building Place(BuildingType type, int owner, int cell)
    {
        if (type.Digs is { } digs) return PlaceDigging(type, owner, Digging.Plan(_world, digs, cell)!);
        bool free = type.FirstIsFree && !_all.Any(b => b.Owner == owner && b.Type == type && !b.Gone);
        var cells = _world.Square(cell, type.HalfSize).ToArray();
        int level = cells.Sum(_world.Height) / cells.Length;
        foreach (int c in cells)
        {
            if (!type.Walkable) _world.SetHeight(c, level);
            if (!type.Walkable) _world.SetBuilt(c, true);
        }
        var building = new Building { Wood = free ? type.Wood : 0, Type = type, Health = type.Health, Owner = owner, Cell = cell, Cells = cells, Ground = Array.ConvertAll(cells, c => _world.Height(c)) };
        return Add(building);
    }

    private Building PlaceDigging(BuildingType type, int owner, Digging way) =>
        Add(new Building { Type = type, Health = type.Health, Owner = owner, Cell = way.Foot, Cells = [way.Foot, .. way.Cells], Digging = way });

    private Building Add(Building building)
    {
        foreach (int c in building.Cells) _byCell.Add(c, building);
        _all.Add(building);
        return building;
    }

    /// <summary>Once a second: the ground follows the work. A finished way is only ground, and a broken one is given up.</summary>
    internal void Dig()
    {
        foreach (var building in _all)
        {
            if (building.Gone || building.Digging is not { } way) continue;
            way.Advance(building.Work, building.Type.BuildTicks);
            if (building.Done || !way.IsOpen) Remove(building);
        }
    }

    internal void Remove(Building building)
    {
        building.Gone = true;
        Flags.Choose(building, null);
        foreach (int c in building.Cells)
        {
            _byCell.Remove(c);
            _world.SetBuilt(c, false);
        }
    }

    /// <summary>Once a second: buildings on ground that moved or flooded are damaged or collapse.</summary>
    internal void CheckGround()
    {
        foreach (var building in _all)
        {
            if (building.Gone || building.Digging != null) continue;
            int worst = 0, i = 0;
            bool flooded = false;
            foreach (int c in building.Cells)
            {
                worst = Math.Max(worst, Math.Abs(_world.Height(c) - building.Ground[i++]));
                flooded |= _world.Water.IsDeep(c);
            }
            if (worst > _rules.GroundToleratedDecimetres || flooded) building.Health -= _rules.GroundDamagePerSecond;
            if (worst > _rules.GroundCollapseDecimetres || building.Health <= 0) Remove(building);
        }
    }
}
