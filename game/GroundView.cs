using System;
using System.Runtime.InteropServices;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>Draws land and water from two textures read from the simulation.</summary>
public partial class GroundView : Node3D
{
    // The shaders move every vertex, so the engine must not cull by the original bounds.
    public static readonly Aabb Everywhere = new(new Vector3(-600, -900, -600), new Vector3(1200, 1200, 1200));

    private World _world = null!;
    private ImageTexture _heights = null!, _water = null!;
    private ShaderMaterial _land = null!;
    private float[] _heightPixels = [], _waterPixels = [];

    public void Setup(World world)
    {
        _world = world;
        _heightPixels = new float[world.CellCount];
        _waterPixels = new float[world.CellCount * 2];
        ReadHeights();
        ReadWater();
        _heights = ImageTexture.CreateFromImage(ToImage(_heightPixels, Image.Format.Rf));
        _water = ImageTexture.CreateFromImage(ToImage(_waterPixels, Image.Format.Rgf));

        // Wider than the world, so the mesh edge stays behind the horizon.
        int side = world.Size * 6 / 5 / 8 * 8;
        _land = AddSurface(side, "terrain", GeometryInstance3D.ShadowCastingSetting.On);
        AddSurface(side, "water", GeometryInstance3D.ShadowCastingSetting.Off);
    }

    private ShaderMaterial AddSurface(int side, string shader, GeometryInstance3D.ShadowCastingSetting shadow)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader") };
        material.SetShaderParameter("heights", _heights);
        material.SetShaderParameter("wet", _water);
        material.SetShaderParameter("wet_smooth", _water);
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(side, side), SubdivideWidth = side - 1, SubdivideDepth = side - 1 },
            MaterialOverride = material,
            CustomAabb = Everywhere,
            CastShadow = shadow,
        });
        return material;
    }

    /// <summary>Copies the state after a tick. Untouched textures are not sent again.</summary>
    public void Refresh()
    {
        if (ReadHeights()) _heights.Update(ToImage(_heightPixels, Image.Format.Rf));
        if (ReadWater()) _water.Update(ToImage(_waterPixels, Image.Format.Rgf));
    }

    /// <summary>Outlines a round area on the ground, or hides it when the radius is zero.</summary>
    public void ShowRing(Vector2 centre, float radius) =>
        _land.SetShaderParameter("brush", new Vector3(centre.X, centre.Y, radius));

    /// <summary>Cells whose water on the graphics card differs from the simulation.</summary>
    public int WronglyDrawn()
    {
        var drawn = MemoryMarshal.Cast<byte, float>(_water.GetImage().GetData());
        int wrong = 0;
        for (int i = 0; i < _world.CellCount; i++)
            if (drawn[i * 2 + 1] > 0.5f != _world.Water.Depths[i] > 0) wrong++;
        return wrong;
    }

    private bool ReadHeights()
    {
        bool changed = false;
        for (int i = 0; i < _heightPixels.Length; i++)
        {
            float height = _world.Height(i) / 10f;
            if (_heightPixels[i] == height) continue;
            _heightPixels[i] = height;
            changed = true;
        }
        return changed;
    }

    private bool ReadWater()
    {
        bool changed = false;
        var depths = _world.Water.Depths;
        for (int i = 0; i < depths.Length; i++)
        {
            bool wet = depths[i] > 0;
            float flag = wet ? 1f : 0f;
            float level = wet ? _world.Height(i) / 10f + depths[i] / 1000f : -1000f;
            // The sea lies at exactly zero, like a blank texture, so the level alone cannot tell.
            if (_waterPixels[i * 2] == level && _waterPixels[i * 2 + 1] == flag) continue;
            _waterPixels[i * 2] = level;
            _waterPixels[i * 2 + 1] = flag;
            changed = true;
        }
        return changed;
    }

    private Image ToImage(float[] pixels, Image.Format format) =>
        Image.CreateFromData(_world.Size, _world.Size, false, format, MemoryMarshal.AsBytes(pixels.AsSpan()).ToArray());
}
