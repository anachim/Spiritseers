using System;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>
/// Shows the flat wrapping world as a planet. Everything drawn is bent around the point the camera looks at.
/// Must stay in sync with bend.gdshaderinc.
/// </summary>
public sealed class PlanetView(World world)
{
    /// <summary>Highest mountain, in metres.</summary>
    private readonly float _top = world.Rules.Map.HighestDecimetres / 10f;

    public int Size { get; } = world.Size;

    /// <summary>At this radius the visible hemisphere is exactly one world wide.</summary>
    public float GlobeRadius { get; } = world.Size / Mathf.Pi;

    public Vector2 Focus { get; set; }
    public float Radius { get; set; } = world.Size / Mathf.Pi;

    public Vector2 Wrap(Vector2 p) => new(Mathf.PosMod(p.X, Size), Mathf.PosMod(p.Y, Size));

    /// <summary>Shortest offset on the wrapping world.</summary>
    public Vector2 WrapDelta(Vector2 d) => Wrap(d + Vector2.One * (Size / 2f)) - Vector2.One * (Size / 2f);

    public int CellAt(Vector2 p) => world.Index(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Y));

    public float GroundAt(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.X), z = Mathf.FloorToInt(p.Y);
        return Blend(p, world.Height(x, z), world.Height(x + 1, z), world.Height(x, z + 1), world.Height(x + 1, z + 1)) / 10f;
    }

    /// <summary>What a ray meets: the water surface, or bare ground.</summary>
    public float SurfaceAt(Vector2 p)
    {
        float ground = GroundAt(p);
        int x = Mathf.FloorToInt(p.X), z = Mathf.FloorToInt(p.Y);
        var depths = world.Water.Depths;
        if ((depths[world.Index(x, z)] | depths[world.Index(x + 1, z)] | depths[world.Index(x, z + 1)] | depths[world.Index(x + 1, z + 1)]) == 0)
            return ground;
        return Math.Max(ground, Blend(p, WaterCorner(x, z), WaterCorner(x + 1, z), WaterCorner(x, z + 1), WaterCorner(x + 1, z + 1)));
    }

    /// <summary>Height for a unit's feet: people wade through fords and float in deep water.</summary>
    public float FootingAt(Vector2 p) => world.IsWater(CellAt(p)) ? SurfaceAt(p) : GroundAt(p);

    private static float Blend(Vector2 p, float a, float b, float c, float d)
    {
        float fx = p.X - Mathf.Floor(p.X), fz = p.Y - Mathf.Floor(p.Y);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
    }

    // Dry corners follow the same rule as the water shader.
    private float WaterCorner(int x, int z)
    {
        int here = world.Index(x, z);
        if (world.Water.Depths[here] > 0) return world.Water.Level(here) / 1000f;
        float best = -1000f;
        for (int dz = -1; dz <= 1; dz++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int near = world.Index(x + dx, z + dz);
            if (world.Water.Depths[near] > 0) best = Math.Max(best, world.Water.Level(near) / 1000f);
        }
        return Math.Min(best, world.Height(here) / 10f - 0.05f);
    }

    /// <summary>Offset from the focus plus altitude, to a point in the scene.</summary>
    public Vector3 Bend(Vector2 rel, float altitude)
    {
        float d = rel.Length();
        var u = d > 1e-4f ? rel / d : Vector2.Right;
        float a = d / Radius;
        return new Vector3(u.X * Mathf.Sin(a), Mathf.Cos(a), u.Y * Mathf.Sin(a)) * (Radius + altitude) - new Vector3(0, Radius, 0);
    }

    public (Vector2 Rel, float Altitude) Unbend(Vector3 p)
    {
        var v = p + new Vector3(0, Radius, 0);
        var flat = new Vector2(v.X, v.Z);
        float side = flat.Length();
        return (side > 1e-5f ? flat / side * (Mathf.Atan2(side, v.Y) * Radius) : Vector2.Zero, v.Length() - Radius);
    }

    /// <summary>First place a scene ray meets land or water, as an offset from the focus.</summary>
    public Vector2? Pick(Vector3 from, Vector3 dir)
    {
        // Nothing stands above the highest mountain, so start where the ray enters that shell.
        if (Sphere(from, dir, _top) is not { } entry) return null;
        float t = Math.Max(0f, entry), previous = t, end = t + Radius * 2;
        while (t < end)
        {
            float clearance = Clearance(from + dir * t);
            if (clearance <= 0)
            {
                for (int i = 0; i < 18; i++)
                {
                    float middle = (previous + t) / 2;
                    if (Clearance(from + dir * middle) <= 0) t = middle; else previous = middle;
                }
                return Unbend(from + dir * t).Rel;
            }
            if (clearance > _top * 2 && t > entry + Radius) return null;
            previous = t;
            t += Mathf.Max(0.15f, clearance * 0.35f);
        }
        return null;
    }

    /// <summary>Distance along a ray to a smooth sphere at some altitude, negative from inside it.</summary>
    public float? Sphere(Vector3 from, Vector3 dir, float altitude)
    {
        var o = from + new Vector3(0, Radius, 0);
        float r = Radius + altitude, b = o.Dot(dir), inside = b * b - o.LengthSquared() + r * r;
        return inside < 0 ? null : -b - Mathf.Sqrt(inside);
    }

    private float Clearance(Vector3 p)
    {
        var (rel, altitude) = Unbend(p);
        return altitude - SurfaceAt(Focus + rel);
    }
}
