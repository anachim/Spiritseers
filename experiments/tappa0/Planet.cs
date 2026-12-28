using System;
using System.Collections.Generic;
using Godot;

namespace Tappa0;

/// <summary>Flat wrapping world plus the bend that shows it as a planet.</summary>
public sealed class Planet
{
    public const int Size = 512;

    /// <summary>At this radius the visible hemisphere is exactly one world wide.</summary>
    public const float GlobeRadius = Size / Mathf.Pi;

    public readonly float[] Heights = new float[Size * Size];

    /// <summary>255 where water stands. Low ground stays dry until water can reach it.</summary>
    public readonly byte[] Wet = new byte[Size * Size];

    public Vector2 Focus;
    public float Radius = GlobeRadius;

    public static readonly Vector2[] Villages = [new(0, 0), new(256, 256)];

    public Planet(int seed)
    {
        for (int z = 0; z < Size; z++)
        for (int x = 0; x < Size; x++)
        {
            float land = Fbm(x, z, 4, 5, seed);
            float ridge = 1f - Mathf.Abs(Fbm(x, z, 6, 4, seed + 77)) * 3.2f;
            float h = land * 34f + 2.5f;
            h += Mathf.Max(0f, ridge) * Mathf.SmoothStep(3f, 11f, h) * 17f;
            foreach (var v in Villages)
            {
                float d = WrapDelta(new Vector2(x, z) - v).Length();
                h = Mathf.Lerp(3.5f, h, Mathf.SmoothStep(30f, 75f, d));
            }
            Heights[z * Size + x] = Mathf.Clamp(h, -10f, 32f);
        }
        for (int i = 0; i < Wet.Length; i++) Wet[i] = Heights[i] < 0 ? (byte)255 : (byte)0;
    }

    public static Vector2 Wrap(Vector2 p) => new(Mathf.PosMod(p.X, Size), Mathf.PosMod(p.Y, Size));

    /// <summary>Shortest offset on the wrapping world.</summary>
    public static Vector2 WrapDelta(Vector2 d) =>
        Wrap(d + new Vector2(Size / 2f, Size / 2f)) - new Vector2(Size / 2f, Size / 2f);

    public float HeightAt(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.X), z = Mathf.FloorToInt(p.Y);
        float fx = p.X - x, fz = p.Y - z;
        return Mathf.Lerp(
            Mathf.Lerp(Cell(x, z), Cell(x + 1, z), fx),
            Mathf.Lerp(Cell(x, z + 1), Cell(x + 1, z + 1), fx), fz);
    }

    private static int Index(int x, int z) => Mathf.PosMod(z, Size) * Size + Mathf.PosMod(x, Size);

    /// <summary>Water level where there is water, bare ground elsewhere.</summary>
    public float SurfaceAt(Vector2 p) => IsWet(p) ? Math.Max(0f, HeightAt(p)) : HeightAt(p);

    /// <summary>True next to any wet cell, matching how the water shader blends the mask.</summary>
    public bool IsWet(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.X), z = Mathf.FloorToInt(p.Y);
        return (Wet[Index(x, z)] | Wet[Index(x + 1, z)] | Wet[Index(x, z + 1)] | Wet[Index(x + 1, z + 1)]) != 0;
    }

    /// <summary>After the ground changed around a point: dries raised cells and lets water spread into low ones.</summary>
    public void Flow(Vector2 centre, int radius)
    {
        var open = new Queue<(int X, int Z)>();
        int cx = Mathf.FloorToInt(centre.X), cz = Mathf.FloorToInt(centre.Y);
        for (int z = cz - radius - 1; z <= cz + radius + 1; z++)
        for (int x = cx - radius - 1; x <= cx + radius + 1; x++)
        {
            int i = Index(x, z);
            if (Heights[i] >= 0) Wet[i] = 0;
            else if (Wet[i] != 0) open.Enqueue((x, z));
        }
        while (open.TryDequeue(out var c))
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int i = Index(c.X + dx, c.Z + dz);
                if (Wet[i] != 0 || Heights[i] >= 0) continue;
                Wet[i] = 255;
                open.Enqueue((c.X + dx, c.Z + dz));
            }
    }

    private float Cell(int x, int z) => Heights[Mathf.PosMod(z, Size) * Size + Mathf.PosMod(x, Size)];

    /// <summary>Offset from the focus plus altitude, to a point in the rendered scene.</summary>
    public Vector3 Bend(Vector2 rel, float altitude)
    {
        float d = rel.Length();
        var u = d > 1e-4f ? rel / d : Vector2.Right;
        float a = d / Radius;
        return new Vector3(u.X * Mathf.Sin(a), Mathf.Cos(a), u.Y * Mathf.Sin(a)) * (Radius + altitude)
               - new Vector3(0, Radius, 0);
    }

    public (Vector2 Rel, float Altitude) Unbend(Vector3 p)
    {
        var v = p + new Vector3(0, Radius, 0);
        float r = v.Length();
        var flat = new Vector2(v.X, v.Z);
        float side = flat.Length();
        float a = Mathf.Atan2(side, v.Y);
        return (side > 1e-5f ? flat / side * (a * Radius) : Vector2.Zero, r - Radius);
    }

    /// <summary>Walks a scene ray until it meets land or sea. Returns the offset from the focus.</summary>
    public Vector2? Pick(Vector3 from, Vector3 dir)
    {
        float max = from.DistanceTo(new Vector3(0, -Radius, 0)) + Radius;
        float t = 0, previous = 0;
        while (t < max)
        {
            if (Clearance(from + dir * t) <= 0)
            {
                for (int i = 0; i < 18; i++)
                {
                    float mid = (previous + t) / 2;
                    if (Clearance(from + dir * mid) <= 0) t = mid; else previous = mid;
                }
                return Unbend(from + dir * t).Rel;
            }
            previous = t;
            t += Mathf.Max(0.15f, Clearance(from + dir * t) * 0.35f);
        }
        return null;
    }

    private float Clearance(Vector3 p)
    {
        var (rel, altitude) = Unbend(p);
        return altitude - SurfaceAt(Focus + rel);
    }

    private static float Fbm(float x, float z, int cells, int octaves, int seed)
    {
        float sum = 0, amp = 1, total = 0;
        for (int o = 0; o < octaves; o++, cells *= 2, amp *= 0.5f)
        {
            sum += Perlin(x * cells / Size, z * cells / Size, cells, seed + o * 1013) * amp;
            total += amp;
        }
        return sum / total * 1.6f;
    }

    /// <summary>Gradient noise whose lattice wraps, so the terrain has no seam.</summary>
    private static float Perlin(float x, float z, int period, int seed)
    {
        int xi = Mathf.FloorToInt(x), zi = Mathf.FloorToInt(z);
        float fx = x - xi, fz = z - zi;
        float G(int cx, int cz, float dx, float dz)
        {
            uint h = (uint)(Mathf.PosMod(cx, period) * 374761393 + Mathf.PosMod(cz, period) * 668265263 + seed * 144269);
            h = (h ^ (h >> 13)) * 1274126177u;
            float a = (h ^ (h >> 16)) % 4096 / 4096f * Mathf.Tau;
            return Mathf.Cos(a) * dx + Mathf.Sin(a) * dz;
        }
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        return Mathf.Lerp(
            Mathf.Lerp(G(xi, zi, fx, fz), G(xi + 1, zi, fx - 1, fz), u),
            Mathf.Lerp(G(xi, zi + 1, fx, fz - 1), G(xi + 1, zi + 1, fx - 1, fz - 1), u), v);
    }
}
