using System;
using System.Collections.Generic;
using Godot;

namespace Spiritseers.Game;

/// <summary>Draws every unit in one call and answers which ones are under the pointer.</summary>
public partial class CrowdView : MultiMeshInstance3D
{
    private const float Middle = 0.9f;
    private static readonly Color[] Tribes = [new(0.2f, 0.45f, 0.95f), new(0.9f, 0.25f, 0.2f)];

    private MatchRunner _match = null!;
    private PlanetView _planet = null!;
    private CameraRig _camera = null!;
    private float[] _buffer = [];

    public HashSet<int> Selected { get; } = [];

    // Seen from orbit a person would be about one pixel, so they grow with distance.
    private float BodyScale => Math.Max(1f, _camera.Distance / 200f);

    public void Setup(MatchRunner match, PlanetView planet, CameraRig camera)
    {
        (_match, _planet, _camera) = (match, planet, camera);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = PlaceholderMesh.Person(),
        };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/props.gdshader") };
        CustomAabb = GroundView.Everywhere;
    }

    public void Draw(float dt)
    {
        int count = _match.Match.Units.Count;
        if (Multimesh.InstanceCount != count)
        {
            Multimesh.InstanceCount = count;
            _buffer = new float[count * 16];
        }
        float ease = Math.Min(1f, dt * 10);
        for (int i = 0, o = 0; i < count; i++, o += 16)
        {
            var p = _match.PositionOf(i, _planet);
            float heading = _match.HeadingOf(i, _planet, ease), c = Mathf.Cos(heading), s = Mathf.Sin(heading);
            var color = Selected.Contains(i) ? new Color(1f, 0.9f, 0.2f) : Tribes[_match.Match.Units.Owner(i) % Tribes.Length];
            Span<float> row = _buffer.AsSpan(o, 16);
            row[0] = c; row[1] = 0; row[2] = s; row[3] = p.X;
            row[4] = 0; row[5] = 1; row[6] = 0; row[7] = _planet.FootingAt(p);
            row[8] = -s; row[9] = 0; row[10] = c; row[11] = p.Y;
            row[12] = color.R; row[13] = color.G; row[14] = color.B; row[15] = 1;
        }
        if (count > 0) Multimesh.Buffer = _buffer;
        ((ShaderMaterial)MaterialOverride).SetShaderParameter("size", BodyScale);
    }

    /// <summary>Screen position of a unit, or null when it is off the area or behind the land.</summary>
    public Vector2? OnScreen(int unit, Rect2 area)
    {
        var place = _match.PositionOf(unit, _planet);
        var point = _planet.Bend(_planet.WrapDelta(place - _planet.Focus), _planet.FootingAt(place) + Middle * BodyScale);
        if (_camera.IsPositionBehind(point)) return null;
        var screen = _camera.UnprojectPosition(point);
        if (!area.HasPoint(screen)) return null;
        if (_camera.Pick(screen) is { } hit)
        {
            var land = _planet.Bend(hit, _planet.SurfaceAt(_planet.Focus + hit));
            if (land.DistanceTo(_camera.Position) < point.DistanceTo(_camera.Position) - 1.5f * BodyScale) return null;
        }
        return screen;
    }

    public void SelectAt(Vector2 screen, int player)
    {
        const float Reach = 60f;
        float viewHeight = GetViewport().GetVisibleRect().Size.Y, bestGap = float.MaxValue;
        int best = -1;
        var area = new Rect2(screen - Vector2.One * Reach, Vector2.One * Reach * 2);
        foreach (int unit in OwnedBy(player))
        {
            if (OnScreen(unit, area) is not { } at) continue;
            var place = _match.PositionOf(unit, _planet);
            float away = _camera.Position.DistanceTo(_planet.Bend(_planet.WrapDelta(place - _planet.Focus), _planet.FootingAt(place)));
            float body = Middle * BodyScale / away * viewHeight / (2 * Mathf.Tan(Mathf.DegToRad(_camera.Fov / 2)));
            float gap = at.DistanceTo(screen);
            // Never ask for more precision than a comfortable click.
            if (gap >= Math.Max(10f, body) || gap >= bestGap) continue;
            (bestGap, best) = (gap, unit);
        }
        Selected.Clear();
        if (best >= 0) Selected.Add(best);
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
