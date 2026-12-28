using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Tappa0;

public partial class Main : Node3D
{
    // The shaders move every vertex, so the engine must not cull by the original bounds.
    public static readonly Aabb WholePlanet = new(new Vector3(-600, -900, -600), new Vector3(1200, 1200, 1200));

    private const float NearDistance = 18f;
    private const float FieldOfView = 45f;

    private readonly Planet _planet = new(7);
    private Camera3D _camera = null!;
    private DirectionalLight3D _sun = null!;
    private Godot.Environment _environment = null!;
    private ShaderMaterial _terrain = null!;
    private MultiMeshInstance3D _marker = null!;
    private Label _status = null!;
    private Label _help = null!;

    private float _zoom = 0.35f, _zoomGoal = 0.35f;
    private float _yaw, _yawGoal;
    private Vector2 _pendingMove;
    private float _focusHeight = 3.5f;
    private bool _edgeScroll, _border;

    public override void _Ready()
    {
        BuildScene();
        _planet.Focus = new Vector2(0, 0);
        UpdateView(1f);

        var args = OS.GetCmdlineUserArgs();
        int i = Array.IndexOf(args, "--selftest");
        int tools = Array.IndexOf(args, "--tools-test");
        if (tools >= 0) RunToolsTest(args[tools + 1]);
        if (i >= 0) RunSelfTest(args[i + 1], args.Contains("--mouse-only"));
    }

    private void BuildScene()
    {
        var heights = _heightTexture = ImageTexture.CreateFromImage(HeightImage());
        _wetTexture = ImageTexture.CreateFromImage(WetImage());

        // Wider than the world, so the mesh edge stays behind the horizon.
        int extent = Planet.Size * 6 / 10 / 4 * 4;
        _terrain = Material("terrain", heights);
        AddSurface(extent * 2, 1, _terrain);
        AddSurface(extent * 2, 1, Material("water", heights)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        var random = new Random(3);
        var trees = new List<Transform3D>();
        while (trees.Count < 5000)
        {
            var p = new Vector2(random.NextSingle(), random.NextSingle()) * Planet.Size;
            float h = _planet.HeightAt(p);
            float slope = Math.Abs(_planet.HeightAt(p + Vector2.Right) - h) + Math.Abs(_planet.HeightAt(p + Vector2.Down) - h);
            bool village = Planet.Villages.Any(v => Planet.WrapDelta(p - v).Length() < 32);
            bool clearing = Mathf.Sin(p.X * Mathf.Tau * 9 / Planet.Size) + Mathf.Sin(p.Y * Mathf.Tau * 7 / Planet.Size) < -0.2f;
            if (h is < 2f or > 17f || slope > 1.1f || village || clearing) continue;
            trees.Add(Place(p, random.NextSingle() * Mathf.Tau, 0.7f + random.NextSingle() * 0.6f));
        }
        AddPlaced(Props.Tree(), trees);

        var huts = new List<Transform3D>();
        var stones = new List<Transform3D>();
        foreach (var v in Planet.Villages)
        {
            stones.Add(Place(v, 0, 1));
            for (int k = 0; k < 16; k++)
            {
                float a = Mathf.Tau * k / 8 + (k < 8 ? 0 : 0.4f);
                huts.Add(Place(v + Vector2.FromAngle(a) * (k < 8 ? 13 : 24), random.NextSingle() * 6, 1));
            }
        }
        AddPlaced(Props.Hut(), huts);
        AddPlaced(Props.Obelisk(), stones);
        _marker = Props.Instances(Props.Marker(), [Transform3D.Identity], glow: true);
        _marker.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(_marker);

        _sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -38, 0),
            LightColor = new Color(1f, 0.95f, 0.85f),
            LightEnergy = 1.7f,
            ShadowEnabled = true,
        };
        AddChild(_sun);
        _environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.62f, 0.72f, 0.88f),
            AmbientLightEnergy = 0.55f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        AddChild(new WorldEnvironment { Environment = _environment });
        _camera = new Camera3D { Fov = FieldOfView, Near = 0.5f, Far = 2000f };
        AddChild(_camera);

        var ui = new CanvasLayer();
        AddChild(ui);
        _status = AddLabel(ui, new Vector2(16, 12));
        _help = AddLabel(ui, new Vector2(16, 44));
        _help.Text = """
            Rotella: zoom, dal villaggio al pianeta
            WASD o frecce: muovi
            Tasto destro trascinato: sposta o ruota il pianeta
            Q / E o tasto centrale trascinato: ruota la vista
            Doppio clic: scendi in quel punto
            N: torna a nord     V: vai al villaggio sul confine
            B: mostra il confine del mondo
            F: movimento ai bordi dello schermo
            F11: schermo intero     H: nascondi questo testo

            Clic o riquadro: seleziona     Clic destro: manda le unità
            U: 2.000 o 5.000 unità
            J: vai alla cascata
            K: crea una sorgente (Maiusc+K le toglie)
            T: pennello (clic alza, Maiusc+clic abbassa, Ctrl+rotella dimensione)
            """;
        BuildTools(ui);
    }

    private void AddPlaced(Mesh mesh, List<Transform3D> places)
    {
        var node = Props.Instances(mesh, places);
        AddChild(node);
        _placed.Add((node.Multimesh, places));
    }

    private ShaderMaterial Material(string shader, Texture2D heights)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader") };
        material.SetShaderParameter("heights", heights);
        material.SetShaderParameter("wet", _wetTexture);
        material.SetShaderParameter("wet_smooth", _wetTexture);
        return material;
    }

    private MeshInstance3D AddSurface(int size, int step, Material material)
    {
        var node = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(size, size), SubdivideWidth = size / step - 1, SubdivideDepth = size / step - 1 },
            MaterialOverride = material,
            CustomAabb = WholePlanet,
        };
        AddChild(node);
        return node;
    }

    private static Label AddLabel(CanvasLayer ui, Vector2 position)
    {
        var label = new Label { Position = position };
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        ui.AddChild(label);
        return label;
    }

    private Transform3D Place(Vector2 p, float turn, float scale)
    {
        p = Planet.Wrap(p);
        return new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * scale), new Vector3(p.X, _planet.HeightAt(p), p.Y));
    }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, 0.1f);
        var move = new Vector2(
            Axis(Key.D, Key.Right) - Axis(Key.A, Key.Left),
            Axis(Key.W, Key.Up) - Axis(Key.S, Key.Down));
        if (_edgeScroll && GetWindow().HasFocus())
        {
            var m = GetViewport().GetMousePosition();
            var s = GetViewport().GetVisibleRect().Size;
            if (m.X >= 0 && m.Y >= 0 && m.X <= s.X && m.Y <= s.Y)
                move += new Vector2((m.X > s.X - 6 ? 1 : 0) - (m.X < 6 ? 1 : 0), (m.Y < 6 ? 1 : 0) - (m.Y > s.Y - 6 ? 1 : 0));
        }
        if (move != Vector2.Zero)
        {
            _pendingMove = Vector2.Zero;
            move = move.Normalized() * Math.Min(Distance(_zoom) * 0.9f, 130f) * dt;
            _planet.Focus += Right * move.X + Forward * move.Y;
        }
        _yawGoal += (Axis(Key.E, Key.None) - Axis(Key.Q, Key.None)) * 1.8f * dt;

        float ease = 1f - Mathf.Exp(-7f * dt);
        var step = _pendingMove * ease;
        _pendingMove -= step;
        _planet.Focus = Planet.Wrap(_planet.Focus + step);
        _zoom = Mathf.Lerp(_zoom, _zoomGoal, ease);
        _yaw = Mathf.Lerp(_yaw, _yawGoal, ease);
        UpdateView(ease);

        ToolsProcess(dt);
        var hit = PickAt(GetViewport().GetMousePosition());
        _marker.Visible = hit.HasValue;
        if (hit is { } rel)
        {
            var p = Planet.Wrap(_planet.Focus + rel);
            float size = Math.Max(1f, Distance(_zoom) / 60f);
            _marker.Multimesh.SetInstanceTransform(0, new Transform3D(
                Basis.FromScale(Vector3.One * size), new Vector3(p.X, _planet.SurfaceAt(p), p.Y)));
        }
        _status.Text = $"{Engine.GetFramesPerSecond()} fps    centro {_planet.Focus.X:0}, {_planet.Focus.Y:0}    zoom {_zoom * 100:0}%" + ToolsStatus();
    }

    private static float Axis(Key a, Key b) =>
        Input.IsPhysicalKeyPressed(a) || (b != Key.None && Input.IsPhysicalKeyPressed(b)) ? 1f : 0f;

    private Vector2 Forward => new(Mathf.Sin(_yaw), -Mathf.Cos(_yaw));
    private Vector2 Right => new(Mathf.Cos(_yaw), Mathf.Sin(_yaw));

    // Zoom 0 is the village, zoom 1 the whole planet.
    private static float Distance(float zoom) =>
        NearDistance * Mathf.Pow(Planet.GlobeRadius * 3.3f / NearDistance, zoom);

    private void UpdateView(float ease)
    {
        _planet.Radius = Planet.GlobeRadius * Mathf.Lerp(1.5f, 1f, Mathf.SmoothStep(0f, 0.65f, _zoom));
        _focusHeight = Mathf.Lerp(_focusHeight, _planet.SurfaceAt(_planet.Focus), ease);

        float pitch = _zoom < 0.4f
            ? Mathf.Lerp(30f, 50f, _zoom / 0.4f)
            : Mathf.Lerp(50f, 90f, Mathf.SmoothStep(0.4f, 1f, _zoom));
        pitch = Mathf.DegToRad(pitch);
        var ahead = new Vector3(Forward.X, 0, Forward.Y);
        var look = ahead * Mathf.Cos(pitch) + Vector3.Down * Mathf.Sin(pitch);
        var up = ahead * Mathf.Sin(pitch) + Vector3.Up * Mathf.Cos(pitch);
        // Far out, aim at the planet's centre instead of its surface so the globe sits mid-screen.
        var target = new Vector3(0, _focusHeight, 0)
            .Lerp(new Vector3(0, -_planet.Radius, 0), Mathf.SmoothStep(0.5f, 1f, _zoom));
        var position = target - look * Distance(_zoom);

        var (rel, altitude) = _planet.Unbend(position);
        float floor = _planet.SurfaceAt(_planet.Focus + rel) + 3f;
        if (altitude < floor) position = _planet.Bend(rel, floor);
        _camera.Transform = new Transform3D(new Basis(look.Cross(up), up, -look), position);

        float space = Mathf.SmoothStep(0.45f, 0.85f, _zoom);
        _environment.BackgroundColor = new Color(0.55f, 0.72f, 0.88f).Lerp(new Color(0.015f, 0.02f, 0.05f), space);
        _sun.DirectionalShadowMaxDistance = Math.Clamp(Distance(_zoom) * 3f, 120f, 900f);

        RenderingServer.GlobalShaderParameterSet("planet_focus", _planet.Focus);
        RenderingServer.GlobalShaderParameterSet("planet_radius", _planet.Radius);
        RenderingServer.GlobalShaderParameterSet("world_size", (float)Planet.Size);
    }

    private Vector2? PickAt(Vector2 screen) =>
        _planet.Pick(_camera.ProjectRayOrigin(screen), _camera.ProjectRayNormal(screen));

    public override void _UnhandledInput(InputEvent e)
    {
        if (ToolsInput(e)) return;
        switch (e)
        {
            case InputEventMouseButton { Pressed: true } b:
                if (b.ButtonIndex == MouseButton.WheelUp) _zoomGoal = Math.Max(0f, _zoomGoal - 0.06f);
                if (b.ButtonIndex == MouseButton.WheelDown) _zoomGoal = Math.Min(1f, _zoomGoal + 0.06f);
                if (b is { ButtonIndex: MouseButton.Left, DoubleClick: true } && PickAt(b.Position) is { } hit)
                {
                    _pendingMove = hit;
                    _zoomGoal = Math.Min(_zoomGoal, 0.3f);
                }
                break;
            case InputEventMouseMotion m when m.ButtonMask.HasFlag(MouseButtonMask.Right):
                _pendingMove = Vector2.Zero;
                if (OnSphere(m.Position - m.Relative) is { } a && OnSphere(m.Position) is { } c)
                    _planet.Focus = Planet.Wrap(_planet.Focus + (a - c).LimitLength(40f));
                break;
            case InputEventMouseMotion m when m.ButtonMask.HasFlag(MouseButtonMask.Middle):
                _yawGoal += m.Relative.X * 0.006f;
                break;
            case InputEventKey { Pressed: true, Echo: false } k:
                switch (k.PhysicalKeycode)
                {
                    case Key.N: _yawGoal = Mathf.Round(_yawGoal / Mathf.Tau) * Mathf.Tau; break;
                    case Key.V: _pendingMove = Planet.WrapDelta(-_planet.Focus); break;
                    case Key.B: _border = !_border; _terrain.SetShaderParameter("show_border", _border); break;
                    case Key.F: _edgeScroll = !_edgeScroll; break;
                    case Key.H: _help.Visible = !_help.Visible; break;
                    case Key.F11:
                        GetWindow().Mode = GetWindow().Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
                        break;
                }
                break;
        }
    }

    // Smooth sphere at focus height: dragging over real terrain would jump at every hill.
    private Vector2? OnSphere(Vector2 screen)
    {
        var o = _camera.ProjectRayOrigin(screen) + new Vector3(0, _planet.Radius, 0);
        var d = _camera.ProjectRayNormal(screen);
        float r = _planet.Radius + _focusHeight, b = o.Dot(d), disc = b * b - o.LengthSquared() + r * r;
        if (disc < 0) return null;
        return _planet.Unbend(o + d * (-b - Mathf.Sqrt(disc)) - new Vector3(0, _planet.Radius, 0)).Rel;
    }

    private void SetView(Vector2 focus, float zoom, float yaw)
    {
        _planet.Focus = Planet.Wrap(focus);
        _zoom = _zoomGoal = zoom;
        _yaw = _yawGoal = yaw;
        _pendingMove = Vector2.Zero;
        UpdateView(1f);
    }

    private async void RunSelfTest(string folder, bool mouseOnly)
    {
        _crowd.Visible = false;
        SetProcess(false);
        _marker.Visible = false;
        _help.Visible = _status.Visible = false;
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        try
        {
            var random = new Random(11);
            var size = GetViewport().GetVisibleRect().Size;
            float highest = _planet.Heights.Max();
            int peak = Array.IndexOf(_planet.Heights, highest);
            var peakPosition = new Vector2(peak % Planet.Size, peak / Planet.Size);
            GD.Print($"heights {_planet.Heights.Min():0.0}..{highest:0.0}, land {_planet.Heights.Count(h => h > 0) * 100 / _planet.Heights.Length}%, peak {peakPosition}");

            // A pixel further than half a world from the focus would show terrain that is also visible elsewhere.
            float worst = 0; string where = "";
            double worstError = 0; int checkedPoints = 0;
            for (int z = 0; z <= (mouseOnly ? -1 : 20); z++)
            for (int view = 0; view < 12; view++)
            {
                var focus = view < 4 ? peakPosition : new Vector2(random.NextSingle(), random.NextSingle()) * Planet.Size;
                SetView(focus, z / 20f, view * Mathf.Tau / 4 + view / 4 * 0.5f);
                for (int s = 0; s < 150; s++)
                {
                    var screen = new Vector2(random.NextSingle() * size.X, random.NextSingle() * size.Y);
                    if (PickAt(screen) is not { } rel) continue;
                    float reach = Math.Max(Math.Abs(rel.X), Math.Abs(rel.Y));
                    if (reach > worst) { worst = reach; where = $"zoom {z * 5}% focus {_planet.Focus}"; }
                    var back = _camera.UnprojectPosition(_planet.Bend(rel, _planet.SurfaceAt(_planet.Focus + rel)));
                    worstError = Math.Max(worstError, back.DistanceTo(screen));
                    checkedPoints++;
                }
            }
            GD.Print($"farthest visible offset {worst:0.0} of {Planet.Size / 2} ({where})");
            GD.Print($"pick round trip: {checkedPoints} points, worst error {worstError:0.00} px");

            async System.Threading.Tasks.Task<Image> Shot(string? name)
            {
                for (int f = 0; f < 4; f++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var shot = GetViewport().GetTexture().GetImage();
                if (name != null) shot.SavePng($"{folder}/{name}.png");
                return shot;
            }

            // Crossing the border must change the picture no more than the same move inland.
            async System.Threading.Tasks.Task<double> Change(Vector2 a, Vector2 b, float zoom)
            {
                SetView(a, zoom, 0.5f); var first = await Shot(null);
                SetView(b, zoom, 0.5f); var second = await Shot(null);
                var x = first.GetData(); var y = second.GetData();
                double sum = 0;
                for (int i = 0; i < x.Length; i++) sum += Math.Abs(x[i] - y[i]);
                return sum / x.Length;
            }
            foreach (float zoom in mouseOnly ? [] : new[] { 0.1f, 0.5f, 1f })
                GD.Print($"border at zoom {zoom * 100:0}%: crossing {await Change(new(511.98f, 2.5f), new(0.02f, 2.5f), zoom):0.000}, inland {await Change(new(4.98f, 2.5f), new(5.02f, 2.5f), zoom):0.000}");

            // Compares the marker drawn by the GPU with the pixel that was picked on the CPU.
            // Trees and huts are hidden: they may legitimately stand in front of the marker.
            var props = GetChildren().OfType<MultiMeshInstance3D>().Where(m => m != _marker && m != _crowd).ToList();
            props.ForEach(m => m.Visible = false);
            var dot = Props.Instances(Props.Dot(), [Transform3D.Identity], glow: true);
            var overlay = (ShaderMaterial)dot.MaterialOverride;
            overlay.Shader = new Shader { Code = overlay.Shader.Code.Replace("world_vertex_coords", "world_vertex_coords, unshaded, depth_test_disabled") };
            overlay.RenderPriority = 10; // above the water, which is also transparent
            AddChild(dot);
            foreach (float zoom in new[] { 0.1f, 0.35f, 0.7f, 1f })
            {
                float worstGap = 0; int drawn = 0, tried = 0;
                for (int n = 0; n < 40; n++)
                {
                    SetView(new Vector2(random.NextSingle(), random.NextSingle()) * Planet.Size, zoom, n);
                    var screen = new Vector2(random.NextSingle() * size.X, random.NextSingle() * size.Y);
                    if (PickAt(screen) is not { } rel) continue;
                    tried++;
                    var p = Planet.Wrap(_planet.Focus + rel);
                    var at = new Vector3(p.X, _planet.SurfaceAt(p), p.Y);
                    float scale = _camera.Position.DistanceTo(_planet.Bend(rel, at.Y)) / 60f;
                    dot.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * scale * 0.25f), at));
                    var with = await Shot(null);
                    dot.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), at));
                    var without = await Shot(null);
                    var sum = Vector2.Zero; int lit = 0;
                    for (int y = Math.Max(0, (int)screen.Y - 60); y < Math.Min(with.GetHeight(), screen.Y + 60); y++)
                    for (int x = Math.Max(0, (int)screen.X - 60); x < Math.Min(with.GetWidth(), screen.X + 60); x++)
                    {
                        var c = with.GetPixel(x, y); var o = without.GetPixel(x, y);
                        if (c.R > 0.6f && c.G < 0.4f && c.B > 0.6f && o.G > c.G) { sum += new Vector2(x + 0.5f, y + 0.5f); lit++; }
                    }
                    if (lit == 0) { GD.Print($"  not seen: zoom {zoom}, screen {screen}, height {at.Y:0.0}"); continue; }
                    float gap = (sum / lit).DistanceTo(screen);
                    drawn++;
                    worstGap = Math.Max(worstGap, gap);
                }
                GD.Print($"marker at zoom {zoom * 100:0}%: seen {drawn}/{tried}, worst gap {worstGap:0.0} px");
            }
            dot.QueueFree();
            props.ForEach(m => m.Visible = true);
            if (mouseOnly) { GetTree().Quit(); return; }

            foreach (var (name, focus, zoom, yaw) in new (string, Vector2, float, float)[]
                     {
                         ("1-vicino", new(0, 0), 0.05f, 0.5f), ("2-medio", new(0, 0), 0.35f, 0.5f),
                         ("3-alto", new(0, 0), 0.6f, 0.5f), ("4-transizione", new(0, 0), 0.8f, 0.5f),
                         ("5-pianeta", new(0, 0), 1f, 0f), ("6-montagna", peakPosition + new Vector2(0, 30), 0.3f, 0f),
                     })
            {
                SetView(focus, zoom, yaw);
                await Shot(name);
                ulong start = Time.GetTicksUsec();
                for (int f = 0; f < 120; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GD.Print($"{name}: {120e6 / (Time.GetTicksUsec() - start):0} fps");
            }
            _terrain.SetShaderParameter("show_border", true);
            SetView(new Vector2(0, 0), 0.35f, 0.5f);
            await Shot("7-confine");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }
}
