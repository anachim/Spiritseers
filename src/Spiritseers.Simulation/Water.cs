namespace Spiritseers.Simulation;

/// <summary>
/// Water as an amount per cell, in whole millimetres, moving through the sides that touch lower water.
/// Pools, rivers, lakes above the sea and waterfalls all come from this one rule.
/// </summary>
public sealed class Water
{
    /// <summary>A spring pours on its cell and the four beside it.</summary>
    internal const int SpringCells = 5;

    private const int MillimetresPerHeight = 100;

    // Flows are kept in finer steps than water, or gentle currents would round down to nothing.
    private const int Fine = 256;

    private readonly World _world;
    private readonly int _deepFrom, _fordBelow, _springFlow, _film, _soakTicks, _kept, _shallow, _softness, _pushDepth, _pushDivisor, _fastest, _still;
    private readonly int[] _depth, _east, _south;
    private readonly long[] _outflow;
    private readonly bool[] _sea, _deep, _active, _eastUsed, _southUsed;
    private readonly List<int> _eastSides = [], _southSides = [], _springs = [];
    private List<int> _cells = [], _next = [];

    internal Water(World world, WaterRules rules)
    {
        (_deepFrom, _fordBelow) = (rules.DeepFromMillimetres, rules.FordBelowMillimetres);
        (_springFlow, _film, _soakTicks) = (rules.SpringFlow, rules.FilmMillimetres, rules.SoakTicks);
        (_kept, _shallow, _softness) = (rules.FlowKeptPermille, rules.ShallowMillimetres, rules.BedSoftnessMillimetres);
        (_pushDepth, _pushDivisor) = (rules.PushDepthMillimetres, rules.PushDivisor);
        (_fastest, _still) = (Fine / rules.FastestDivisor, rules.StillMillimetres);
        _world = world;
        int count = world.CellCount;
        _depth = new int[count];
        _east = new int[count];
        _south = new int[count];
        _outflow = new long[count];
        _sea = new bool[count];
        _deep = new bool[count];
        _active = new bool[count];
        _eastUsed = new bool[count];
        _southUsed = new bool[count];
    }

    public int ActiveCells => _cells.Count;

    /// <summary>Depth of every cell, in millimetres.</summary>
    public ReadOnlySpan<int> Depths => _depth;

    /// <summary>Too deep to walk through.</summary>
    public bool IsDeep(int cell) => _deep[cell];

    /// <summary>Part of the endless sea, which neither rises nor empties.</summary>
    public bool IsSea(int cell) => _sea[cell];

    /// <summary>Height of the surface above the sea, in millimetres.</summary>
    public int Level(int cell) => Ground(cell) + _depth[cell];

    internal int Ticks { get; private set; }
    internal ReadOnlySpan<int> EastFlows => _east;
    internal ReadOnlySpan<int> SouthFlows => _south;
    public IReadOnlyList<int> Springs => _springs;

    private int Ground(int cell) => _world.Height(cell) * MillimetresPerHeight;
    private int East(int c) => (c & ~(_world.Size - 1)) | ((c + 1) & (_world.Size - 1));
    private int West(int c) => (c & ~(_world.Size - 1)) | ((c - 1) & (_world.Size - 1));
    private int South(int c) => (c + _world.Size) & (_world.CellCount - 1);
    private int North(int c) => (c - _world.Size) & (_world.CellCount - 1);

    /// <summary>Turns all ground below zero into sea and removes any other water.</summary>
    internal void FillSea()
    {
        for (int cell = 0; cell < _depth.Length; cell++)
        {
            _sea[cell] = _world.Height(cell) < 0;
            _depth[cell] = _sea[cell] ? -Ground(cell) : 0;
            _deep[cell] = _depth[cell] > _deepFrom;
            _east[cell] = _south[cell] = 0;
            _active[cell] = false;
        }
        _cells.Clear();
    }

    /// <summary>The ground of a cell moved: water stays on top of it.</summary>
    internal void GroundChanged(int cell)
    {
        if (_sea[cell])
        {
            // Land raised from the sea is land for good.
            if (Ground(cell) >= 0) { _sea[cell] = false; _depth[cell] = 0; }
            else _depth[cell] = -Ground(cell);
            UpdateDeep(cell);
        }
        Wake(cell);
        WakeAround(cell);
    }

    internal void AddSpring(int cell)
    {
        if (!_springs.Contains(cell)) _springs.Add(cell);
    }

    internal void ClearSprings() => _springs.Clear();

    private void Wake(int cell)
    {
        if (_active[cell] || _sea[cell]) return;
        _active[cell] = true;
        _cells.Add(cell);
    }

    private void WakeAround(int cell)
    {
        Wake(East(cell));
        Wake(West(cell));
        Wake(South(cell));
        Wake(North(cell));
    }

    private void UpdateDeep(int cell)
    {
        bool deep = _depth[cell] > (_deep[cell] ? _fordBelow : _deepFrom);
        if (deep == _deep[cell]) return;
        _deep[cell] = deep;
        _world.Changes.Add(cell);
    }

    internal void Step()
    {
        Ticks++;
        foreach (int spring in _springs)
        {
            Pour(spring);
            Pour(East(spring));
            Pour(West(spring));
            Pour(South(spring));
            Pour(North(spring));
        }
        if (_cells.Count == 0) return;

        foreach (int c in _cells)
        {
            UseEast(c);
            UseEast(West(c));
            UseSouth(c);
            UseSouth(North(c));
        }
        foreach (int a in _eastSides) Accelerate(a, East(a), ref _east[a]);
        foreach (int a in _southSides) Accelerate(a, South(a), ref _south[a]);

        // Nobody can give away more water than there is.
        foreach (int a in _eastSides) _east[a] = Limit(a, East(a), _east[a]);
        foreach (int a in _southSides) _south[a] = Limit(a, South(a), _south[a]);
        foreach (int a in _eastSides) Move(a, East(a), _east[a]);
        foreach (int a in _southSides) Move(a, South(a), _south[a]);
        foreach (int a in _eastSides) { _eastUsed[a] = false; _outflow[a] = _outflow[East(a)] = 0; }
        foreach (int a in _southSides) { _southUsed[a] = false; _outflow[a] = _outflow[South(a)] = 0; }
        _eastSides.Clear();
        _southSides.Clear();

        (_cells, _next) = (_next, _cells);
        _cells.Clear();
        foreach (int c in _next) _active[c] = false;
        foreach (int c in _next)
        {
            bool film = _depth[c] > 0 && _depth[c] < _film && !Fed(c)
                && !Feeds(East(c), c) && !Feeds(West(c), c) && !Feeds(South(c), c) && !Feeds(North(c), c);
            if (film && Ticks % _soakTicks == 0) _depth[c]--;
            UpdateDeep(c);
            bool moving = _east[c] != 0 || _south[c] != 0 || _east[West(c)] != 0 || _south[North(c)] != 0;
            if (!moving && !film) continue;
            Wake(c);
            if (_depth[c] > 0) WakeAround(c);
        }
    }

    /// <summary>
    /// A pool reaching up to a cell makes it part of the pool, not a film: soaking it would only
    /// make the pool refill it forever. A splash left above the pool does soak away.
    /// </summary>
    private bool Feeds(int pool, int cell) => _depth[pool] >= _film && Level(pool) >= Ground(cell);

    /// <summary>Running water is thin on a steep slope, but it only passes by: what soaks away is what stays behind.</summary>
    private bool Fed(int cell) =>
        _east[West(cell)] >= Fine || _east[cell] <= -Fine || _south[North(cell)] >= Fine || _south[cell] <= -Fine;

    private void Pour(int cell)
    {
        if (_sea[cell]) return;
        _depth[cell] += _springFlow;
        Wake(cell);
    }

    private void UseEast(int a)
    {
        if (_eastUsed[a]) return;
        _eastUsed[a] = true;
        _eastSides.Add(a);
    }

    private void UseSouth(int a)
    {
        if (_southUsed[a]) return;
        _southUsed[a] = true;
        _southSides.Add(a);
    }

    // The push grows with the difference in level and with the depth over the sill between the cells.
    private void Accelerate(int a, int b, ref int flow)
    {
        int groundA = Ground(a), groundB = Ground(b);
        int levelA = groundA + _depth[a], levelB = groundB + _depth[b];
        int over = Math.Max(levelA, levelB) - Math.Max(groundA, groundB);
        int drop = levelA - levelB;
        if (over <= 0 || (_sea[a] && _sea[b]) || (Math.Abs(drop) <= _still && Math.Abs(flow) < 2 * Fine))
        {
            flow = 0;
            return;
        }
        long kept = over < _shallow ? (long)_kept * (over + _softness) / (_shallow + _softness) : _kept;
        long pushed = flow * kept / 1000 + (long)drop * (over + _pushDepth) * Fine / _pushDivisor;
        long fastest = (long)over * _fastest;
        flow = (int)Math.Clamp(pushed, -fastest, fastest);
        if (flow > 0) _outflow[a] += flow;
        else _outflow[b] -= flow;
    }

    private int Limit(int a, int b, int flow)
    {
        int from = flow > 0 ? a : b;
        long available = (long)_depth[from] * Fine;
        return _sea[from] || _outflow[from] <= available ? flow : (int)(flow * available / _outflow[from]);
    }

    private void Move(int a, int b, int flow)
    {
        // Spread the fraction of a millimetre over the ticks: rounding it away would strand slow water.
        int phase = Ticks & (Fine - 1);
        long whole = Math.Abs((long)flow);
        int moved = (int)(whole * (phase + 1) / Fine - whole * phase / Fine);
        var (from, to) = flow > 0 ? (a, b) : (b, a);
        if (!_sea[from])
        {
            moved = Math.Min(moved, _depth[from]);
            _depth[from] -= moved;
        }
        if (!_sea[to]) _depth[to] += moved;
    }
}
