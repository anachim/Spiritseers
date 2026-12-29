using System;
using System.Collections.Generic;
using Godot;

namespace Spiritseers.Game;

/// <summary>Draws every unit in one call and answers which ones are under the pointer.</summary>
public partial class CrowdView : MultiMeshInstance3D
{
    private readonly PeopleLook _look = Look.Now.People;

    private MatchRunner _match = null!;
    private PlanetView _planet = null!;
    private CameraRig _camera = null!;
    private float[] _buffer = [];
    private readonly MultiMesh _loads = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true };

    public HashSet<int> Selected { get; } = [];

    private float BodyScale => Math.Max(1f, _camera.Distance / _look.GrowFromDistance);

    public void Setup(MatchRunner match, PlanetView planet, CameraRig camera)
    {
        (_match, _planet, _camera) = (match, planet, camera);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = PlaceholderMesh.Person(),
        };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/props.gdshader") };
        CustomAabb = GroundView.Everywhere;
        _loads.Mesh = PlaceholderMesh.Bundle();
        AddChild(new MultiMeshInstance3D { Multimesh = _loads, MaterialOverride = MaterialOverride, CustomAabb = CustomAabb });
    }

    public void Draw(float dt)
    {
        int count = _match.Match.Units.Count;
        if (Multimesh.InstanceCount != count)
        {
            Multimesh.InstanceCount = count;
            _buffer = new float[count * 16];
        }
        float ease = Math.Min(1f, dt * _look.TurnEase);
        for (int i = 0, o = 0; i < count; i++, o += 16)
        {
            var p = _match.PositionOf(i, _planet);
            float heading = _match.HeadingOf(i, _planet, ease), c = Mathf.Cos(heading), s = Mathf.Sin(heading);
            var color = Selected.Contains(i) ? _look.Selected : _look.Tribes[_match.Match.Units.Owner(i) % _look.Tribes.Length];
            Span<float> row = _buffer.AsSpan(o, 16);
            row[0] = c; row[1] = 0; row[2] = s; row[3] = p.X;
            row[4] = 0; row[5] = 1; row[6] = 0; row[7] = _planet.FootingAt(p);
            row[8] = -s; row[9] = 0; row[10] = c; row[11] = p.Y;
            row[12] = color.R; row[13] = color.G; row[14] = color.B; row[15] = 1;
        }
        if (count > 0) Multimesh.Buffer = _buffer;
        DrawLoads();
        ((ShaderMaterial)MaterialOverride).SetShaderParameter("size", BodyScale);
    }

    private void DrawLoads()
    {
        var workers = _match.Match.Workers;
        var carrying = new List<int>();
        for (int i = 0; i < workers.Count; i++) if (workers[i].Load > 0) carrying.Add(i);
        if (_loads.InstanceCount != carrying.Count) _loads.InstanceCount = carrying.Count;
        if (carrying.Count == 0) return;
        var rows = new float[carrying.Count * 16];
        for (int n = 0; n < carrying.Count; n++)
        {
            // Same place and turn as the person, coloured by what they carry.
            _buffer.AsSpan(carrying[n] * 16, 12).CopyTo(rows.AsSpan(n * 16));
            var color = Look.Now.Of(workers[carrying[n]].Carried).LoadColor;
            (rows[n * 16 + 12], rows[n * 16 + 13], rows[n * 16 + 14], rows[n * 16 + 15]) = (color.R, color.G, color.B, 1);
        }
        _loads.Buffer = rows;
    }

    /// <summary>Screen position of a unit, or null when it is off the area or behind the land.</summary>
    public Vector2? OnScreen(int unit, Rect2 area)
    {
        var place = _match.PositionOf(unit, _planet);
        var point = _planet.Bend(_planet.WrapDelta(place - _planet.Focus), _planet.FootingAt(place) + _look.MiddleHeight * BodyScale);
        if (_camera.IsPositionBehind(point)) return null;
        var screen = _camera.UnprojectPosition(point);
        if (!area.HasPoint(screen)) return null;
        if (_camera.Pick(screen) is { } hit)
        {
            var land = _planet.Bend(hit, _planet.SurfaceAt(_planet.Focus + hit));
            if (land.DistanceTo(_camera.Position) < point.DistanceTo(_camera.Position) - _look.HiddenMargin * BodyScale) return null;
        }
        return screen;
    }

    /// <summary>Selects who is under the pointer. Returns how many pixels away they are, or the largest number for nobody.</summary>
    public float SelectAt(Vector2 screen, int player)
    {
        float reach = _look.ClickReach;
        float viewHeight = GetViewport().GetVisibleRect().Size.Y, bestGap = float.MaxValue;
        int best = -1;
        var area = new Rect2(screen - Vector2.One * reach, Vector2.One * reach * 2);
        foreach (int unit in OwnedBy(player))
        {
            if (OnScreen(unit, area) is not { } at) continue;
            var place = _match.PositionOf(unit, _planet);
            float away = _camera.Position.DistanceTo(_planet.Bend(_planet.WrapDelta(place - _planet.Focus), _planet.FootingAt(place)));
            float body = _look.MiddleHeight * BodyScale / away * viewHeight / (2 * Mathf.Tan(Mathf.DegToRad(_camera.Fov / 2)));
            float gap = at.DistanceTo(screen);
            // Never ask for more precision than a comfortable click.
            if (gap >= Math.Max(_look.SmallestClick, body) || gap >= bestGap) continue;
            (bestGap, best) = (gap, unit);
        }
        Selected.Clear();
        if (best >= 0) Selected.Add(best);
        return bestGap;
    }

    public void SelectInside(Rect2 area, int player)
    {
        Selected.Clear();
        foreach (int unit in OwnedBy(player))
            if (OnScreen(unit, area) != null) Selected.Add(unit);
    }

    private IEnumerable<int> OwnedBy(int player)
    {
        for (int i = 0; i < _match.Match.Units.Count; i++)
            if (_match.Match.Units.Owner(i) == player) yield return i;
    }
}
