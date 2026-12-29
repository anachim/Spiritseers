namespace Spiritseers.Simulation;

/// <summary>Where the people coming out of some buildings go, to work if there is something to do.</summary>
public sealed class Flag
{
    public required int Owner { get; init; }
    public int Cell { get; internal set; }
}

/// <summary>
/// The flags of every player, never two of the same player on one cell. A flag disappears when the last building
/// that chose it leaves, but one that nobody chose yet stays.
/// </summary>
public sealed class Flags
{
    private readonly IReadOnlyList<Building> _buildings;
    private readonly List<Flag> _all = [];

    internal Flags(IReadOnlyList<Building> buildings) => _buildings = buildings;

    public IReadOnlyList<Flag> All => _all;

    public Flag? At(int cell, int owner) => _all.Find(f => f.Cell == cell && f.Owner == owner);

    /// <summary>How many buildings send their people to a flag.</summary>
    public int UsersOf(Flag flag) => _buildings.Count(b => b.Flag == flag);

    /// <summary>Returns the flag already there, if any.</summary>
    internal Flag Plant(int cell, int owner)
    {
        if (At(cell, owner) is { } there) return there;
        var flag = new Flag { Owner = owner, Cell = cell };
        _all.Add(flag);
        return flag;
    }

    /// <summary>The building chooses a flag, or none and keeps its people near.</summary>
    internal void Choose(Building building, Flag? flag)
    {
        var before = building.Flag;
        building.Flag = flag;
        if (before != null && before != flag && UsersOf(before) == 0) _all.Remove(before);
    }

    /// <summary>Everyone who chose the flag follows it. On top of another one, the two become one.</summary>
    internal void Move(Flag flag, int cell)
    {
        if (At(cell, flag.Owner) is { } other && other != flag) Replace(flag, other);
        else flag.Cell = cell;
    }

    internal void Remove(Flag flag) => Replace(flag, null);

    private void Replace(Flag flag, Flag? other)
    {
        foreach (var building in _buildings) if (building.Flag == flag) building.Flag = other;
        _all.Remove(flag);
    }
}
