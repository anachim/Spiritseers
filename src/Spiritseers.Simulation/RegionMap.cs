namespace Spiritseers.Simulation;

/// <summary>
/// Splits each chunk into areas that can be crossed on foot and links the ones that touch.
/// Answers "can I get there" cheaply, and only rebuilds the chunks where the ground changed.
/// </summary>
internal sealed class RegionMap
{
    // A chunk of cliffs can hold one region per cell, plus zero for "no region".
    private const int LabelBits = World.ChunkShift * 2 + 1;

    private sealed class Chunk
    {
        public int Count;
        public readonly List<int> Centre = [];
        public readonly List<List<int>> Links = [];
    }

    private readonly World _world;
    private readonly ushort[] _label;
    private readonly Chunk[] _chunks;
    private readonly bool[] _dirty;
    private readonly List<int> _dirtyList = [], _relink = [];
    private readonly bool[] _relinkFlag;
    private readonly Stack<int> _open = new();

    public RegionMap(World world)
    {
        _world = world;
        _label = new ushort[world.CellCount];
        int count = world.Chunks * world.Chunks;
        _chunks = new Chunk[count];
        _dirty = new bool[count];
        _relinkFlag = new bool[count];
        for (int c = 0; c < count; c++)
        {
            _chunks[c] = new Chunk();
            MarkChunk(c);
        }
        Refresh();
    }

    public int IdLimit => _chunks.Length << LabelBits;

    /// <summary>Chunks relabelled so far. Lets tests check that work stays local.</summary>
    public long RebuiltChunks { get; private set; }

    /// <summary>Region of a cell, or -1 where nobody can stand.</summary>
    public int RegionOf(int cell) => _label[cell] == 0 ? -1 : (_world.ChunkOf(cell) << LabelBits) | _label[cell];

    public List<int> Links(int region) => _chunks[region >> LabelBits].Links[(region & ((1 << LabelBits) - 1)) - 1];
    public int CentreOf(int region) => _chunks[region >> LabelBits].Centre[(region & ((1 << LabelBits) - 1)) - 1];

    public void MarkCell(int cell) => MarkChunk(_world.ChunkOf(cell));

    private void MarkChunk(int chunk)
    {
        if (_dirty[chunk]) return;
        _dirty[chunk] = true;
        _dirtyList.Add(chunk);
    }

    public void Refresh()
    {
        if (_dirtyList.Count == 0) return;
        foreach (int c in _dirtyList)
        {
            Label(c);
            RebuiltChunks++;
            int n = _world.Chunks, x = c % n, z = c / n;
            NeedsLinks(c);
            NeedsLinks(z * n + (x + 1) % n);
            NeedsLinks(z * n + (x + n - 1) % n);
            NeedsLinks((z + 1) % n * n + x);
            NeedsLinks((z + n - 1) % n * n + x);
            _dirty[c] = false;
        }
        foreach (int c in _relink)
        {
            Link(c);
            _relinkFlag[c] = false;
        }
        _dirtyList.Clear();
        _relink.Clear();
    }

    private void NeedsLinks(int chunk)
    {
        if (_relinkFlag[chunk]) return;
        _relinkFlag[chunk] = true;
        _relink.Add(chunk);
    }

    private (int X, int Z) Origin(int chunk) =>
        (chunk % _world.Chunks << World.ChunkShift, chunk / _world.Chunks << World.ChunkShift);

    private void Label(int c)
    {
        var chunk = _chunks[c];
        var (x0, z0) = Origin(c);
        chunk.Count = 0;
        chunk.Centre.Clear();
        for (int z = 0; z < World.ChunkSize; z++)
        for (int x = 0; x < World.ChunkSize; x++)
            _label[_world.Index(x0 + x, z0 + z)] = 0;

        for (int z = 0; z < World.ChunkSize; z++)
        for (int x = 0; x < World.ChunkSize; x++)
        {
            int start = _world.Index(x0 + x, z0 + z);
            if (_label[start] != 0 || _world.IsBlocked(start)) continue;
            ushort label = (ushort)++chunk.Count;
            long sumX = 0, sumZ = 0;
            int cells = 0;
            _label[start] = label;
            _open.Push(start);
            while (_open.TryPop(out int cell))
            {
                sumX += _world.XOf(cell);
                sumZ += _world.ZOf(cell);
                cells++;
                for (int d = 0; d < 4; d++)
                {
                    int next = Neighbour(cell, d);
                    if (_label[next] != 0 || _world.ChunkOf(next) != c || _world.StepCost(cell, d) == 0) continue;
                    _label[next] = label;
                    _open.Push(next);
                }
            }
            chunk.Centre.Add(_world.Index((int)(sumX / cells), (int)(sumZ / cells)));
        }
    }

    // Straight steps are enough: a diagonal is only open when both ways around it are.
    private void Link(int c)
    {
        var chunk = _chunks[c];
        var (x0, z0) = Origin(c);
        chunk.Links.Clear();
        for (int i = 0; i < chunk.Count; i++) chunk.Links.Add([]);
        for (int i = 0; i < World.ChunkSize; i++)
        {
            Border(_world.Index(x0 + World.ChunkSize - 1, z0 + i), 0);
            Border(_world.Index(x0 + i, z0 + World.ChunkSize - 1), 1);
            Border(_world.Index(x0, z0 + i), 2);
            Border(_world.Index(x0 + i, z0), 3);
        }

        void Border(int cell, int direction)
        {
            if (_label[cell] == 0 || _world.StepCost(cell, direction) == 0) return;
            int other = RegionOf(Neighbour(cell, direction));
            var links = chunk.Links[_label[cell] - 1];
            if (!links.Contains(other)) links.Add(other);
        }
    }

    private int Neighbour(int cell, int direction)
    {
        var (dx, dz) = World.Neighbours[direction];
        return _world.Index(_world.XOf(cell) + dx, _world.ZOf(cell) + dz);
    }
}
