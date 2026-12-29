namespace Spiritseers.Simulation;

public enum Resource : byte { Food, Wood, Stone }

/// <summary>Something to gather, standing on one cell. It never disappears: what is taken grows back slowly.</summary>
public sealed class Source
{
    public required SourceType Type { get; init; }
    public required int Cell { get; init; }
    public int Amount { get; internal set; }

    /// <summary>How many people have chosen it.</summary>
    internal int Users;

    /// <summary>Someone found no way here: nobody tries again before this tick.</summary>
    internal int AvoidUntil;

}

/// <summary>All sources of the map, findable by place.</summary>
public sealed class Sources
{
    private readonly World _world;
    private readonly List<Source> _all = [];
    private readonly List<int>[] _byChunk;
    private readonly Dictionary<int, int> _byCell = [];

    internal Sources(World world)
    {
        _world = world;
        _byChunk = new List<int>[world.Chunks * world.Chunks];
        for (int i = 0; i < _byChunk.Length; i++) _byChunk[i] = [];
    }

    public IReadOnlyList<Source> All => _all;
    public Source? At(int cell) => _byCell.TryGetValue(cell, out int id) ? _all[id] : null;

    internal bool Add(SourceType type, int cell)
    {
        if (_world.IsBlocked(cell) || _world.Water.Depths[cell] > 0 || _byCell.ContainsKey(cell)) return false;
        var source = new Source { Type = type, Cell = cell, Amount = type.Amount };
        _byCell.Add(cell, _all.Count);
        _byChunk[_world.ChunkOf(cell)].Add(_all.Count);
        _all.Add(source);
        return true;
    }

    /// <summary>Sources in the chunks around a cell, always in the same order.</summary>
    internal IEnumerable<Source> Near(int cell, int range)
    {
        int chunks = _world.Chunks, reach = Math.Min((range >> World.ChunkShift) + 1, (chunks - 1) / 2);
        int cx = _world.XOf(cell) >> World.ChunkShift, cz = _world.ZOf(cell) >> World.ChunkShift;
        for (int dz = -reach; dz <= reach; dz++)
        for (int dx = -reach; dx <= reach; dx++)
            foreach (int id in _byChunk[((cz + dz) & (chunks - 1)) * chunks + ((cx + dx) & (chunks - 1))]) yield return _all[id];
    }

    internal void Grow(int tick)
    {
        // Each source has its own moment, so the work is spread over the ticks.
        for (int i = 0; i < _all.Count; i++)
        {
            var source = _all[i];
            if (source.Amount < source.Type.Amount && (tick + i) % source.Type.GrowTicks == 0) source.Amount++;
        }
    }
}
