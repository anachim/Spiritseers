using System;
using Godot;

namespace Tappa0;

/// <summary>Throwaway crowd: straight-line movement with obstacle dodging, no real pathfinding.</summary>
public sealed class Units
{
    private const float Speed = 4f;
    private const int CellSize = 2, Cells = Planet.Size / CellSize;
    private static readonly float[] Detours = [0f, 0.6f, -0.6f, 1.2f, -1.2f, 2f, -2f];

    private readonly Planet _planet;
    private readonly Random _random = new(5);
    private readonly Vector2[] _target;
    private readonly float[] _heading, _patience;
    private readonly bool[] _ordered;
    private readonly int[] _next, _first = new int[Cells * Cells];

    public readonly Vector2[] Position;
    public readonly bool[] Selected;
    public readonly float[] Buffer;
    public int Count;

    public Units(Planet planet, int capacity)
    {
        _planet = planet;
        Position = new Vector2[capacity];
        Selected = new bool[capacity];
        Buffer = new float[capacity * 16];
        _target = new Vector2[capacity];
        _heading = new float[capacity];
        _patience = new float[capacity];
        _ordered = new bool[capacity];
        _next = new int[capacity];
        for (int i = 0; i < capacity; i++)
        {
            do Position[i] = new Vector2(_random.NextSingle(), _random.NextSingle()) * Planet.Size;
            while (!Walkable(Position[i]));
            Wander(i);
        }
    }

    public bool Walkable(Vector2 p)
    {
        float h = _planet.HeightAt(p);
        return _planet.DepthAt(p) < 0.4f
               && Math.Abs(_planet.HeightAt(p + Vector2.Right) - h) < 1.1f
               && Math.Abs(_planet.HeightAt(p + Vector2.Down) - h) < 1.1f;
    }

    public void Order(Vector2 goal)
    {
        int n = 0;
        for (int i = 0; i < Count; i++)
        {
            if (!Selected[i]) continue;
            // Sunflower layout: an even disc for any group size.
            _target[i] = Planet.Wrap(goal + Vector2.FromAngle(n * 2.39996f) * (1.0f * Mathf.Sqrt(n)));
            _ordered[i] = true;
            n++;
        }
    }

    private void Wander(int i)
    {
        _target[i] = Planet.Wrap(Position[i] + Vector2.FromAngle(_random.NextSingle() * Mathf.Tau) * (15 + _random.NextSingle() * 50));
        _patience[i] = 20f;
        _ordered[i] = false;
    }

    public void Step(float dt)
    {
        Array.Fill(_first, -1);
        for (int i = 0; i < Count; i++)
        {
            int cell = CellOf(Position[i], 0, 0);
            _next[i] = _first[cell];
            _first[cell] = i;
        }
        for (int i = 0; i < Count; i++)
        {
            var p = Position[i];
            var way = Planet.WrapDelta(_target[i] - p);
            float left = way.Length();
            _patience[i] -= dt;
            if (!_ordered[i] && (left < 1.5f || _patience[i] < 0)) { Wander(i); continue; }

            var push = Vector2.Zero;
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                for (int j = _first[CellOf(p, dx, dz)]; j >= 0; j = _next[j])
                {
                    if (j == i) continue;
                    var apart = Planet.WrapDelta(p - Position[j]);
                    float d = apart.Length();
                    if (d is < 0.9f and > 0.001f) push += apart / d * (0.9f - d);
                }

            bool walking = left > 0.4f;
            var wish = (walking ? way / left : Vector2.Zero) + push * 1.5f;
            if (wish.LengthSquared() < 0.01f) continue;
            wish = wish.Normalized();
            float pace = Speed * (walking ? 1f : 0.4f) * dt;
            // Someone caught by rising water or a new cliff must be able to leave it.
            bool trapped = !Walkable(p);
            foreach (float turn in Detours)
            {
                var way2 = wish.Rotated(turn);
                if (!trapped && !(Walkable(p + way2 * 0.8f) && Walkable(p + way2 * pace))) continue;
                Position[i] = Planet.Wrap(p + way2 * pace);
                if (walking) _heading[i] = Mathf.LerpAngle(_heading[i], Mathf.Atan2(way2.X, way2.Y), Math.Min(1f, dt * 8));
                break;
            }
        }
    }

    private static int CellOf(Vector2 p, int dx, int dz) =>
        Mathf.PosMod((int)(p.Y / CellSize) + dz, Cells) * Cells + Mathf.PosMod((int)(p.X / CellSize) + dx, Cells);

    public void FillBuffer()
    {
        for (int i = 0, o = 0; i < Count; i++, o += 16)
        {
            float c = Mathf.Cos(_heading[i]), s = Mathf.Sin(_heading[i]);
            Buffer[o] = c; Buffer[o + 1] = 0; Buffer[o + 2] = s; Buffer[o + 3] = Position[i].X;
            Buffer[o + 4] = 0; Buffer[o + 5] = 1; Buffer[o + 6] = 0; Buffer[o + 7] = (_planet.DepthAt(Position[i]) < 0.4f ? _planet.HeightAt(Position[i]) : _planet.SurfaceAt(Position[i]));
            Buffer[o + 8] = -s; Buffer[o + 9] = 0; Buffer[o + 10] = c; Buffer[o + 11] = Position[i].Y;
            var color = Selected[i] ? new Color(1f, 0.9f, 0.2f) : i % 2 == 0 ? new Color(0.2f, 0.45f, 0.95f) : new Color(0.9f, 0.25f, 0.2f);
            Buffer[o + 12] = color.R; Buffer[o + 13] = color.G; Buffer[o + 14] = color.B; Buffer[o + 15] = 1;
        }
    }
}
