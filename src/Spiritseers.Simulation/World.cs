namespace Spiritseers.Simulation;

/// <summary>
/// The wrapping grid of heights and water. Heights are in decimetres and sea level is zero.
/// A cell is a point of the terrain mesh, so a position belongs to its nearest cell.
/// </summary>
public sealed class World
{
    public const int MinHeight = -100, MaxHeight = 320;

    /// <summary>Largest climb per cell that costs nothing extra.</summary>
    public const int GentleClimb = 4;

    /// <summary>Largest height difference per cell that can be walked.</summary>
    public const int SteepestClimb = 10;

    public const int StraightCost = 10, DiagonalCost = 14;

    internal const int ChunkShift = 4, ChunkSize = 1 << ChunkShift;

    /// <summary>The four straight neighbours come first, then the diagonals.</summary>
    internal static readonly (int X, int Z)[] Neighbours = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    private readonly int _log2;
    private readonly short[] _heights;
    private readonly bool[] _water;
    private readonly List<int> _changed = [];
    private readonly List<int> _front = [];

    /// <summary>When each cell joined the water front, or -1 when it is not part of it.</summary>
    private readonly int[] _frontSince;
    private int _waterClock;

    public World(int sizeLog2)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sizeLog2, ChunkShift + 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sizeLog2, 12);
        _log2 = sizeLog2;
        Size = 1 << sizeLog2;
        _heights = new short[Size * Size];
        _water = new bool[Size * Size];
        _frontSince = new int[Size * Size];
        Array.Fill(_frontSince, -1);
    }

    public int Size { get; }
    public int SizeLog2 => _log2;
    public int CellCount => _heights.Length;
    internal int Chunks => Size >> ChunkShift;
    internal ReadOnlySpan<short> Heights => _heights;
    internal ReadOnlySpan<bool> Water => _water;
    internal IReadOnlyList<int> WaterFront => _front;
    internal int WaterAge(int cell) => _waterClock - _frontSince[cell];

    /// <summary>Cells whose height or water changed since the last <see cref="TakeChanges"/>.</summary>
    internal List<int> Changes => _changed;

    public int Index(int x, int z) => ((z & (Size - 1)) << _log2) | (x & (Size - 1));
    public int XOf(int index) => index & (Size - 1);
    public int ZOf(int index) => index >> _log2;
    internal int ChunkOf(int index) => (ZOf(index) >> ChunkShift) * Chunks + (XOf(index) >> ChunkShift);

    public int Height(int x, int z) => _heights[Index(x, z)];
    public bool IsWater(int x, int z) => _water[Index(x, z)];
    public int Height(int index) => _heights[index];
    public bool IsWater(int index) => _water[index];

    public int CellAt(Point p) => Index((p.X + Fixed.One / 2) >> Fixed.Shift, (p.Z + Fixed.One / 2) >> Fixed.Shift);
    public Point CentreOf(int index) => Point.AtCell(XOf(index), ZOf(index));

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

    /// <summary>Cost of walking to a neighbour, or zero when it cannot be reached directly.</summary>
    public int StepCost(int index, int direction)
    {
        var (dx, dz) = Neighbours[direction];
        int x = XOf(index), z = ZOf(index);
        int to = Index(x + dx, z + dz);
        if (direction < 4)
        {
            if (!Open(index, to)) return 0;
            return _heights[to] - _heights[index] > GentleClimb ? StraightCost * 2 : StraightCost;
        }
        // A diagonal needs both ways around the corner, or bodies would clip through cliffs.
        int sideX = Index(x + dx, z), sideZ = Index(x, z + dz);
        if (!Open(index, sideX) || !Open(index, sideZ) || !Open(sideX, to) || !Open(sideZ, to)) return 0;
        return _heights[to] - _heights[index] > GentleClimb * 3 / 2 ? DiagonalCost * 2 : DiagonalCost;
    }

    private bool Open(int a, int b) =>
        !_water[a] && !_water[b] && Math.Abs(_heights[a] - _heights[b]) <= SteepestClimb;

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
        height = Math.Clamp(height, MinHeight, MaxHeight);
        if (_heights[index] == height) return;
        _heights[index] = (short)height;
        _changed.Add(index);
        if (height >= 0) _water[index] = false;
        else if (!_water[index])
        {
            // New low ground: any water already next to it starts moving again.
            foreach (var (dx, dz) in Neighbours)
            {
                int near = Index(XOf(index) + dx, ZOf(index) + dz);
                if (_water[near]) JoinFront(near);
            }
        }
    }

    private void JoinFront(int cell)
    {
        if (_frontSince[cell] >= 0) return;
        _frontSince[cell] = _waterClock;
        _front.Add(cell);
    }

    /// <summary>
    /// Ticks water needs to enter a cell. The sea has one level, so the drop is how deep the ground lies:
    /// from about 1.4 metres per second in a scrape to 5 in a channel six metres deep.
    /// </summary>
    internal static int FloodDelay(int height) => Math.Clamp(14 + height / 6, 4, 14);

    /// <summary>Advances the water by one tick into the low ground it touches.</summary>
    internal void SpreadWater()
    {
        if (_front.Count == 0) return;
        _waterClock++;
        int before = _front.Count, kept = 0;
        for (int i = 0; i < before; i++)
        {
            int cell = _front[i];
            bool more = false;
            if (_water[cell])
                foreach (var (dx, dz) in Neighbours)
                {
                    int near = Index(XOf(cell) + dx, ZOf(cell) + dz);
                    if (_water[near] || _heights[near] >= 0) continue;
                    if (WaterAge(cell) < FloodDelay(_heights[near])) { more = true; continue; }
                    _water[near] = true;
                    _changed.Add(near);
                    JoinFront(near);
                }
            if (more) _front[kept++] = cell;
            else _frontSince[cell] = -1;
        }
        _front.RemoveRange(kept, before - kept);
    }

    /// <summary>Puts water in all low ground. Only for building a map.</summary>
    internal void FillLowGround()
    {
        for (int i = 0; i < _heights.Length; i++) _water[i] = _heights[i] < 0;
        foreach (int cell in _front) _frontSince[cell] = -1;
        _front.Clear();
        _changed.Clear();
    }
}
