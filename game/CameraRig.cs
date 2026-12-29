using System;
using Godot;

namespace Spiritseers.Game;

/// <summary>One camera from village to whole planet: zoom also decides tilt and curvature.</summary>
public partial class CameraRig : Camera3D
{
    private readonly CameraLook _look = Look.Now.Camera;

    private PlanetView _planet = null!;
    private Godot.Environment _environment = null!;
    private DirectionalLight3D _sun = null!;
    private float _zoomGoal, _yaw, _yawGoal, _focusHeight;
    private Vector2 _pendingMove;

    public float Zoom { get; private set; }
    public bool EdgeScroll { get; set; }
    public float Distance => _look.NearDistance * Mathf.Pow(_planet.GlobeRadius * _look.FarGlobeRadii / _look.NearDistance, Zoom);

    private Vector2 Ahead => new(Mathf.Sin(_yaw), -Mathf.Cos(_yaw));
    private Vector2 Aside => new(Mathf.Cos(_yaw), Mathf.Sin(_yaw));

    public void Setup(PlanetView planet, Godot.Environment environment, DirectionalLight3D sun)
    {
        (_planet, _environment, _sun) = (planet, environment, sun);
        (Fov, Near, Far) = (_look.FieldOfView, _look.NearPlane, _look.FarPlane);
        Zoom = _zoomGoal = _look.StartZoom;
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

    public void ZoomBy(int steps) => _zoomGoal = Mathf.Clamp(_zoomGoal + steps * _look.ZoomStep, 0f, 1f);
    public void Turn(float radians) => _yawGoal += radians;
    public void FaceNorth() => _yawGoal = Mathf.Round(_yawGoal / Mathf.Tau) * Mathf.Tau;

    /// <summary>Moves the world so the ground under the pointer follows it.</summary>
    public void Drag(Vector2 from, Vector2 to)
    {
        _pendingMove = Vector2.Zero;
        if (OnSphere(from) is { } a && OnSphere(to) is { } b)
            _planet.Focus = _planet.Wrap(_planet.Focus + (a - b).LimitLength(_look.LongestDrag));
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
        var keys = Look.Now.Keys;
        var move = new Vector2(
            Pressed(keys.Right, Key.Right) - Pressed(keys.Left, Key.Left),
            Pressed(keys.Forward, Key.Up) - Pressed(keys.Back, Key.Down));
        if (EdgeScroll && GetWindow().HasFocus())
        {
            var m = GetViewport().GetMousePosition();
            var s = GetViewport().GetVisibleRect().Size;
            float edge = _look.EdgePixels;
            if (new Rect2(Vector2.Zero, s).HasPoint(m))
                move += new Vector2((m.X > s.X - edge ? 1 : 0) - (m.X < edge ? 1 : 0), (m.Y < edge ? 1 : 0) - (m.Y > s.Y - edge ? 1 : 0));
        }
        if (move != Vector2.Zero)
        {
            _pendingMove = Vector2.Zero;
            move = move.Normalized() * Math.Min(Distance * _look.MovePerDistance, _look.FastestMove) * dt;
            _planet.Focus += Aside * move.X + Ahead * move.Y;
        }
        _yawGoal += (Pressed(keys.TurnRight, Key.None) - Pressed(keys.TurnLeft, Key.None)) * _look.KeyTurn * dt;

        float ease = 1f - Mathf.Exp(-_look.Ease * dt);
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
        _planet.Radius = _planet.GlobeRadius * Mathf.Lerp(_look.NearRadius, 1f, Mathf.SmoothStep(0f, _look.GlobeZoom, Zoom));
        _focusHeight = Mathf.Lerp(_focusHeight, _planet.SurfaceAt(_planet.Focus), ease);

        float pitch = Mathf.DegToRad(Zoom < _look.MiddleZoom
            ? Mathf.Lerp(_look.NearPitch, _look.MiddlePitch, Zoom / _look.MiddleZoom)
            : Mathf.Lerp(_look.MiddlePitch, _look.FarPitch, Mathf.SmoothStep(_look.MiddleZoom, 1f, Zoom)));
        var ahead = new Vector3(Ahead.X, 0, Ahead.Y);
        var look = ahead * Mathf.Cos(pitch) + Vector3.Down * Mathf.Sin(pitch);
        var up = ahead * Mathf.Sin(pitch) + Vector3.Up * Mathf.Cos(pitch);
        // Far out, aim at the planet's centre instead of its surface so the globe sits mid-screen.
        var target = new Vector3(0, _focusHeight, 0)
            .Lerp(new Vector3(0, -_planet.Radius, 0), Mathf.SmoothStep(_look.CentreFromZoom, 1f, Zoom));
        var position = target - look * Distance;

        var (rel, altitude) = _planet.Unbend(position);
        float floor = _planet.SurfaceAt(_planet.Focus + rel) + _look.Clearance;
        if (altitude < floor) position = _planet.Bend(rel, floor);
        Transform = new Transform3D(new Basis(look.Cross(up), up, -look), position);

        float space = Mathf.SmoothStep(_look.SpaceFromZoom, _look.SpaceToZoom, Zoom);
        _environment.BackgroundColor = _look.Sky.Lerp(_look.Space, space);
        _sun.DirectionalShadowMaxDistance = Math.Clamp(Distance * _look.ShadowPerDistance, _look.NearestShadow, _look.FarthestShadow);

        RenderingServer.GlobalShaderParameterSet("planet_focus", _planet.Focus);
        RenderingServer.GlobalShaderParameterSet("planet_radius", _planet.Radius);
        RenderingServer.GlobalShaderParameterSet("world_size", (float)_planet.Size);
    }
}
