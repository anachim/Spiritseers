namespace Spiritseers.Simulation;

/// <summary>
/// The wrapping grid of heights and water. Heights are in decimetres and sea level is zero.
/// A cell is a point of the terrain mesh, so a position belongs to its nearest cell.
/// </summary>
public sealed class World
{
    /// <summary>Limits of what the types and the memory can hold.</summary>
    internal const int SmallestLog2 = ChunkShift + 1, LargestLog2 = 12;

    /// <summary>A diagonal is about 1.4 times a side: geometry, not balance.</summary>
    public const int StraightCost = 10, DiagonalCost = 14;

    internal const int ChunkShift = 4, ChunkSize = 1 << ChunkShift;

    /// <summary>The four straight neighbours come first, then the diagonals.</summary>
    internal static readonly (int X, int Z)[] Neighbours = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    private readonly int _log2, _gentle, _steepest, _uphill, _uphillDiagonal, _lowest, _highest;
    private readonly short[] _heights;
    private readonly bool[] _built;
    private readonly List<int> _changed = [];

    public World(int sizeLog2, Rules rules)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sizeLog2, SmallestLog2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sizeLog2, LargestLog2);
        _log2 = sizeLog2;
        Size = 1 << sizeLog2;
        _heights = new short[Size * Size];
        _built = new bool[Size * Size];
        Rules = rules;
        (_gentle, _steepest) = (rules.Movement.GentleClimbDecimetres, rules.Movement.SteepestClimbDecimetres);
        // A route weighs a climb by the time it takes.
        (_uphill, _uphillDiagonal) = (StraightCost * 100 / rules.Movement.UphillSpeedPercent, DiagonalCost * 100 / rules.Movement.UphillSpeedPercent);
        (_lowest, _highest) = (rules.Map.LowestDecimetres, rules.Map.HighestDecimetres);
        Water = new Water(this, rules.Water);
    }

    public Rules Rules { get; }
    public int Size { get; }
    public int SizeLog2 => _log2;
    public int CellCount => _heights.Length;
    internal int Chunks => Size >> ChunkShift;
    internal ReadOnlySpan<short> Heights => _heights;
    public Water Water { get; }

    /// <summary>Cells whose height changed, or where a ford opened or closed, since the list was last cleared.</summary>
    internal List<int> Changes => _changed;

    public int Index(int x, int z) => ((z & (Size - 1)) << _log2) | (x & (Size - 1));
    public int XOf(int index) => index & (Size - 1);
    public int ZOf(int index) => index >> _log2;
    internal int ChunkOf(int index) => (ZOf(index) >> ChunkShift) * Chunks + (XOf(index) >> ChunkShift);

    public int Height(int x, int z) => _heights[Index(x, z)];
    public bool IsWater(int x, int z) => Water.IsDeep(Index(x, z));
    public int Height(int index) => _heights[index];
    /// <summary>Water too deep to walk through.</summary>
    public bool IsWater(int index) => Water.IsDeep(index);

    public int CellAt(Point p) => Index((p.X + Fixed.One / 2) >> Fixed.Shift, (p.Z + Fixed.One / 2) >> Fixed.Shift);
    public Point CentreOf(int index) => Point.AtCell(XOf(index), ZOf(index));

    /// <summary>Nobody can stand here: deep water or a building.</summary>
    public bool IsBlocked(int index) => _built[index] || Water.IsDeep(index);

    internal void SetBuilt(int index, bool built)
    {
        if (_built[index] == built) return;
        _built[index] = built;
        _changed.Add(index);
    }

    public Point Wrap(int x, int z)
    {
        int mask = (Size << Fixed.Shift) - 1;
        return new Point(x & mask, z & mask);
    }

    /// <summary>Shortest way between two coordinates on the wrapping world, in fixed-point units.</summary>
    public int Delta(int from, int to)
    {
        int full = Size << Fixed.Shift, half = full / 2;
        return ((to - from + half) & (full - 1)) - half;
    }

    internal int CellDelta(int from, int to) => ((to - from + Size / 2) & (Size - 1)) - Size / 2;

    /// <summary>How many cells apart, counting a diagonal as one.</summary>
    public int Spacing(int a, int b) =>
        Math.Max(Math.Abs(CellDelta(XOf(a), XOf(b))), Math.Abs(CellDelta(ZOf(a), ZOf(b))));

    /// <summary>Straight distance between two cells, in fixed-point units.</summary>
    internal int Distance(int a, int b) =>
        Fixed.Length(CellDelta(XOf(a), XOf(b)) * Fixed.One, CellDelta(ZOf(a), ZOf(b)) * Fixed.One);

    /// <summary>All cells of the square around a centre, row by row.</summary>
    public IEnumerable<int> Square(int centre, int half)
    {
        for (int dz = -half; dz <= half; dz++)
        for (int dx = -half; dx <= half; dx++) yield return Index(XOf(centre) + dx, ZOf(centre) + dz);
    }

    /// <summary>Cost of walking to a neighbour, or zero when it cannot be reached directly.</summary>
    public int StepCost(int index, int direction)
    {
        var (dx, dz) = Neighbours[direction];
        int x = XOf(index), z = ZOf(index);
        int to = Index(x + dx, z + dz);
        if (direction < 4)
        {
            if (!Open(index, to)) return 0;
            return _heights[to] - _heights[index] > _gentle ? _uphill : StraightCost;
        }
        // A diagonal needs both ways around the corner, or bodies would clip through cliffs.
        int sideX = Index(x + dx, z), sideZ = Index(x, z + dz);
        if (!Open(index, sideX) || !Open(index, sideZ) || !Open(sideX, to) || !Open(sideZ, to)) return 0;
        return _heights[to] - _heights[index] > _gentle * 3 / 2 ? _uphillDiagonal : DiagonalCost;
    }

    /// <summary>Steep enough to slow people down.</summary>
    internal bool IsClimb(int from, int to) => _heights[to] - _heights[from] > _gentle;

    private bool Open(int a, int b) =>
        !IsBlocked(a) && !IsBlocked(b) && Math.Abs(_heights[a] - _heights[b]) <= _steepest;

    /// <summary>Raises or lowers a round area, strongest in the middle.</summary>
    public void Reshape(int centreX, int centreZ, int radius, int amount)
    {
        radius = Math.Clamp(radius, 1, Size / 4);
        for (int dz = -radius; dz <= radius; dz++)
        for (int dx = -radius; dx <= radius; dx++)
        {
            int left = radius * radius - dx * dx - dz * dz;
            if (left <= 0) continue;
            int index = Index(centreX + dx, centreZ + dz);
            SetHeight(index, (int)(_heights[index] + (long)amount * left / (radius * radius)));
        }
    }

    public void SetHeight(int index, int height)
    {
        height = Math.Clamp(height, _lowest, _highest);
        if (_heights[index] == height) return;
        _heights[index] = (short)height;
        _changed.Add(index);
        Water.GroundChanged(index);
    }

    /// <summary>Puts water in all low ground. Only for building a map.</summary>
    internal void FillLowGround()
    {
        Water.FillSea();
        _changed.Clear();
    }
}
