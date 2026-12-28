using System;
using Godot;

namespace Spiritseers.Game;

/// <summary>One camera from village to whole planet: zoom also decides tilt and curvature.</summary>
public partial class CameraRig : Camera3D
{
    private const float NearDistance = 18f;
    private const float ZoomStep = 0.06f;

    private PlanetView _planet = null!;
    private Godot.Environment _environment = null!;
    private DirectionalLight3D _sun = null!;
    private float _zoomGoal = 0.35f, _yaw, _yawGoal, _focusHeight;
    private Vector2 _pendingMove;

    public float Zoom { get; private set; } = 0.35f;
    public bool EdgeScroll { get; set; }
    public float Distance => NearDistance * Mathf.Pow(_planet.GlobeRadius * 3.3f / NearDistance, Zoom);

    private Vector2 Ahead => new(Mathf.Sin(_yaw), -Mathf.Cos(_yaw));
    private Vector2 Aside => new(Mathf.Cos(_yaw), Mathf.Sin(_yaw));

    public void Setup(PlanetView planet, Godot.Environment environment, DirectionalLight3D sun)
    {
        (_planet, _environment, _sun) = (planet, environment, sun);
        (Fov, Near, Far) = (45f, 0.5f, 2000f);
        Place(1f);
    }

    public void JumpTo(Vector2 place, float zoom, float yaw = 0)
    {
        _planet.Focus = _planet.Wrap(place);
        Zoom = _zoomGoal = zoom;
        _yaw = _yawGoal = yaw;
        _pendingMove = Vector2.Zero;
        Place(1f);
    }

    public void GlideTo(Vector2 place, float? zoom = null)
    {
        _pendingMove = _planet.WrapDelta(place - _planet.Focus);
        if (zoom is { } goal) _zoomGoal = Math.Min(_zoomGoal, goal);
    }

    public void ZoomBy(int steps) => _zoomGoal = Mathf.Clamp(_zoomGoal + steps * ZoomStep, 0f, 1f);
    public void Turn(float radians) => _yawGoal += radians;
    public void FaceNorth() => _yawGoal = Mathf.Round(_yawGoal / Mathf.Tau) * Mathf.Tau;

    /// <summary>Moves the world so the ground under the pointer follows it.</summary>
    public void Drag(Vector2 from, Vector2 to)
    {
        _pendingMove = Vector2.Zero;
        if (OnSphere(from) is { } a && OnSphere(to) is { } b)
            _planet.Focus = _planet.Wrap(_planet.Focus + (a - b).LimitLength(40f));
    }

    public Vector2? Pick(Vector2 screen) => _planet.Pick(ProjectRayOrigin(screen), ProjectRayNormal(screen));

    // A smooth sphere at focus height: dragging over real terrain would jump at every hill.
    private Vector2? OnSphere(Vector2 screen)
    {
        var from = ProjectRayOrigin(screen);
        var dir = ProjectRayNormal(screen);
        return _planet.Sphere(from, dir, _focusHeight) is { } t ? _planet.Unbend(from + dir * t).Rel : null;
    }

    public void Advance(float dt)
    {
        var move = new Vector2(
            Pressed(Key.D, Key.Right) - Pressed(Key.A, Key.Left),
            Pressed(Key.W, Key.Up) - Pressed(Key.S, Key.Down));
        if (EdgeScroll && GetWindow().HasFocus())
        {
            var m = GetViewport().GetMousePosition();
            var s = GetViewport().GetVisibleRect().Size;
            if (new Rect2(Vector2.Zero, s).HasPoint(m))
                move += new Vector2((m.X > s.X - 6 ? 1 : 0) - (m.X < 6 ? 1 : 0), (m.Y < 6 ? 1 : 0) - (m.Y > s.Y - 6 ? 1 : 0));
        }
        if (move != Vector2.Zero)
        {
            _pendingMove = Vector2.Zero;
            move = move.Normalized() * Math.Min(Distance * 0.9f, 130f) * dt;
            _planet.Focus += Aside * move.X + Ahead * move.Y;
        }
        _yawGoal += (Pressed(Key.E, Key.None) - Pressed(Key.Q, Key.None)) * 1.8f * dt;

        float ease = 1f - Mathf.Exp(-7f * dt);
        var step = _pendingMove * ease;
        _pendingMove -= step;
        _planet.Focus = _planet.Wrap(_planet.Focus + step);
        Zoom = Mathf.Lerp(Zoom, _zoomGoal, ease);
        _yaw = Mathf.Lerp(_yaw, _yawGoal, ease);
        Place(ease);
    }

    private static float Pressed(Key a, Key b) =>
        Input.IsPhysicalKeyPressed(a) || (b != Key.None && Input.IsPhysicalKeyPressed(b)) ? 1f : 0f;

    private void Place(float ease)
    {
        // Less curved up close, a full globe from afar.
        _planet.Radius = _planet.GlobeRadius * Mathf.Lerp(1.5f, 1f, Mathf.SmoothStep(0f, 0.65f, Zoom));
        _focusHeight = Mathf.Lerp(_focusHeight, _planet.SurfaceAt(_planet.Focus), ease);

        float pitch = Mathf.DegToRad(Zoom < 0.4f
            ? Mathf.Lerp(30f, 50f, Zoom / 0.4f)
            : Mathf.Lerp(50f, 90f, Mathf.SmoothStep(0.4f, 1f, Zoom)));
        var ahead = new Vector3(Ahead.X, 0, Ahead.Y);
        var look = ahead * Mathf.Cos(pitch) + Vector3.Down * Mathf.Sin(pitch);
        var up = ahead * Mathf.Sin(pitch) + Vector3.Up * Mathf.Cos(pitch);
        // Far out, aim at the planet's centre instead of its surface so the globe sits mid-screen.
        var target = new Vector3(0, _focusHeight, 0)
            .Lerp(new Vector3(0, -_planet.Radius, 0), Mathf.SmoothStep(0.5f, 1f, Zoom));
        var position = target - look * Distance;

        var (rel, altitude) = _planet.Unbend(position);
        float floor = _planet.SurfaceAt(_planet.Focus + rel) + 3f;
        if (altitude < floor) position = _planet.Bend(rel, floor);
        Transform = new Transform3D(new Basis(look.Cross(up), up, -look), position);

        float space = Mathf.SmoothStep(0.45f, 0.85f, Zoom);
        _environment.BackgroundColor = new Color(0.55f, 0.72f, 0.88f).Lerp(new Color(0.015f, 0.02f, 0.05f), space);
        _sun.DirectionalShadowMaxDistance = Math.Clamp(Distance * 3f, 120f, 900f);

        RenderingServer.GlobalShaderParameterSet("planet_focus", _planet.Focus);
        RenderingServer.GlobalShaderParameterSet("planet_radius", _planet.Radius);
        RenderingServer.GlobalShaderParameterSet("world_size", (float)_planet.Size);
    }
}
