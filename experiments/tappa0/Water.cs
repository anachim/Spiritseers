using System;
using System.Collections.Generic;

namespace Tappa0;

/// <summary>
/// Water as an amount per cell, in whole millimetres, moving through the sides that touch lower water.
/// Integers only, so the same code could run in the real simulation.
/// </summary>
public sealed class Water
{
    public const float TickSeconds = 0.05f;
    private const int Size = Planet.Size;

    // Flows are kept in finer steps than water, or gentle currents would round down to nothing.
    private const int Fine = 256;

    /// <summary>Millimetres per tick on each of a spring's five cells: three cubic metres per second in all.</summary>
    public const int SpringFlow = 30;

    private readonly Planet _planet;
    private readonly int[] _ground = new int[Size * Size];
    private readonly bool[] _sea = new bool[Size * Size];
    private readonly int[] _east = new int[Size * Size], _south = new int[Size * Size], _outflow = new int[Size * Size];
    private readonly bool[] _active = new bool[Size * Size], _eastUsed = new bool[Size * Size], _southUsed = new bool[Size * Size];
    private List<int> _cells = [], _next = [];
    private readonly List<int> _eastSides = [], _southSides = [], _springs = [];
    private int _tick;

    /// <summary>Depth in millimetres.</summary>
    public readonly int[] Depth = new int[Size * Size];

    public Water(Planet planet)
    {
        _planet = planet;
        for (int i = 0; i < Depth.Length; i++)
        {
            _ground[i] = (int)MathF.Round(planet.Heights[i] * 1000);
            _sea[i] = _ground[i] < 0;
            Depth[i] = _sea[i] ? -_ground[i] : 0;
        }
    }

    public int ActiveCells => _cells.Count;
    public IReadOnlyList<int> Springs => _springs;
    public bool IsSea(int cell) => _sea[cell];
    public float Level(int cell) => (_ground[cell] + Depth[cell]) / 1000f;

    private static int East(int c) => (c & ~(Size - 1)) | ((c + 1) & (Size - 1));
    private static int West(int c) => (c & ~(Size - 1)) | ((c - 1) & (Size - 1));
    private static int South(int c) => (c + Size) & (Size * Size - 1);
    private static int North(int c) => (c - Size) & (Size * Size - 1);

    /// <summary>The ground of a cell changed: its water, if any, stays on top of it.</summary>
    public void GroundChanged(int cell)
    {
        _ground[cell] = (int)MathF.Round(_planet.Heights[cell] * 1000);
        if (_sea[cell])
        {
            // The sea is endless. Land raised from it is land for good.
            if (_ground[cell] >= 0) { _sea[cell] = false; Depth[cell] = 0; }
            else Depth[cell] = -_ground[cell];
        }
        Wake(cell);
        Wake(East(cell)); Wake(West(cell)); Wake(South(cell)); Wake(North(cell));
    }

    public void AddSpring(int cell) { _springs.Add(cell); Wake(cell); }
    public void ClearSprings() => _springs.Clear();

    private void Wake(int cell)
    {
        if (_active[cell] || _sea[cell]) return;
        _active[cell] = true;
        _cells.Add(cell);
    }

    /// <summary>Advances one tick. Returns whether anything is still moving.</summary>
    public bool Step()
    {
        _tick++;
        foreach (int s in _springs)
        {
            foreach (int c in new[] { s, East(s), West(s), South(s), North(s) })
            {
                if (_sea[c]) continue;
                Depth[c] += SpringFlow;
                Wake(c);
            }
        }
        if (_cells.Count == 0) return false;

        foreach (int c in _cells)
        {
            UseEast(c); UseEast(West(c));
            UseSouth(c); UseSouth(North(c));
        }
        foreach (int a in _eastSides) Accelerate(a, East(a), ref _east[a]);
        foreach (int a in _southSides) Accelerate(a, South(a), ref _south[a]);

        // Nobody can give away more water than there is.
        foreach (int a in _eastSides) _east[a] = Limit(a, East(a), _east[a]);
        foreach (int a in _southSides) _south[a] = Limit(a, South(a), _south[a]);
        foreach (int a in _eastSides) { Move(a, East(a), _east[a]); _eastUsed[a] = false; }
        foreach (int a in _southSides) { Move(a, South(a), _south[a]); _southUsed[a] = false; }
        foreach (int a in _eastSides) { _outflow[a] = 0; _outflow[East(a)] = 0; }
        foreach (int a in _southSides) { _outflow[a] = 0; _outflow[South(a)] = 0; }
        _eastSides.Clear();
        _southSides.Clear();

        (_cells, _next) = (_next, _cells);
        _cells.Clear();
        foreach (int c in _next) _active[c] = false;
        foreach (int c in _next)
        {
            // Thin films soak into the ground, or every slope would stay wet forever.
            // The edge of a pool is not a film: soaking it would keep the pool moving to refill it.
            bool film = Depth[c] is > 0 and < 25
                && Depth[East(c)] < 25 && Depth[West(c)] < 25 && Depth[South(c)] < 25 && Depth[North(c)] < 25;
            if (film && _tick % 4 == 0) Depth[c]--;
            bool moving = _east[c] != 0 || _south[c] != 0 || _east[West(c)] != 0 || _south[North(c)] != 0;
            if (!moving && !film) continue;
            Wake(c);
            if (Depth[c] == 0) continue;
            Wake(East(c)); Wake(West(c)); Wake(South(c)); Wake(North(c));
        }
        return true;

        void UseEast(int a) { if (!_eastUsed[a]) { _eastUsed[a] = true; _eastSides.Add(a); } }
        void UseSouth(int a) { if (!_southUsed[a]) { _southUsed[a] = true; _southSides.Add(a); } }
    }

    // Shallow water: the push grows with the difference in level and with the depth over the sill.
    private void Accelerate(int a, int b, ref int flow)
    {
        int levelA = _ground[a] + Depth[a], levelB = _ground[b] + Depth[b];
        int over = Math.Max(levelA, levelB) - Math.Max(_ground[a], _ground[b]);
        if (over <= 0 || (_sea[a] && _sea[b])) { flow = 0; return; }
        int drop = levelA - levelB;
        if (Math.Abs(drop) <= 2 && Math.Abs(flow) < 2 * Fine) { flow = 0; return; }
        long pushed = flow * 985L / 1000 + (long)drop * (over + 400) * Fine / 40000;
        int fastest = over * (Fine / 3);
        flow = (int)Math.Clamp(pushed, -fastest, fastest);
        if (flow > 0) _outflow[a] += flow; else _outflow[b] -= flow;
    }

    private int Limit(int a, int b, int flow)
    {
        int from = flow > 0 ? a : b;
        return _sea[from] || _outflow[from] <= (long)Depth[from] * Fine ? flow : (int)((long)flow * Depth[from] * Fine / _outflow[from]);
    }

    private void Move(int a, int b, int flow)
    {
        flow /= Fine;
        if (!_sea[a]) Depth[a] -= flow;
        if (!_sea[b]) Depth[b] += flow;
    }
}
