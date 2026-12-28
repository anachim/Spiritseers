using System;
using System.Linq;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>Builds the match and turns the player's input into camera moves and commands.</summary>
public partial class Main : Node3D
{
    private const int Player = 0;
    private const float ClickSlack = 6f;

    private MatchRunner _match = null!;
    private PlanetView _planet = null!;
    private CameraRig _camera = null!;
    private GroundView _ground = null!;
    private CrowdView _crowd = null!;
    private ColorRect _box = null!;
    private Label _status = null!, _help = null!;
    private Vector2 _leftStart, _rightStart, _mouse;
    private bool _leftHeld, _brush;
    private int _brushRadius = 8;

    public override void _Ready()
    {
        var setup = new MatchSetup((ulong)ReadNumber("--seed", 7), 9, ReadNumber("--units", 40), 3);
        _match = new MatchRunner(setup);
        _planet = new PlanetView(_match.Match.World);

        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.62f, 0.72f, 0.88f),
            AmbientLightEnergy = 0.55f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -38, 0),
            LightColor = new Color(1f, 0.95f, 0.85f),
            LightEnergy = 1.7f,
            ShadowEnabled = true,
        };
        AddChild(new WorldEnvironment { Environment = environment });
        AddChild(sun);
        AddChild(_camera = new CameraRig());
        AddChild(_ground = new GroundView());
        AddChild(_crowd = new CrowdView());
        _camera.Setup(_planet, environment, sun);
        _ground.Setup(_match.Match.World);
        _crowd.Setup(_match, _planet, _camera);
        _camera.JumpTo(Home, 0.35f);
        BuildHud();

        var args = OS.GetCmdlineUserArgs();
        if (Array.IndexOf(args, "--selftest") is >= 0 and var at) SelfTest.Run(this, args[at + 1]);
    }

    private static int ReadNumber(string name, int normal)
    {
        var args = OS.GetCmdlineUserArgs();
        int at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int value) ? value : normal;
    }

    private Vector2 Home => _match.PositionOf(Player, _planet);

    private void BuildHud()
    {
        var hud = new CanvasLayer();
        AddChild(hud);
        _box = new ColorRect { Color = new Color(1f, 0.9f, 0.2f, 0.2f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        hud.AddChild(_box);
        _status = AddLabel(new Vector2(16, 12));
        _help = AddLabel(new Vector2(16, 44));
        _help.Text = """
            Clic o riquadro: seleziona le tue persone (blu)
            Clic destro: mandale in quel punto
            Rotella: zoom, dal villaggio al pianeta
            WASD, frecce o tasto destro trascinato: sposta la vista
            Q / E o tasto centrale trascinato: ruota     N: torna a nord
            Spazio: torna alle tue persone     Doppio clic: scendi in quel punto

            Strumenti di prova
            T: pennello (clic alza, Maiusc+clic abbassa, Ctrl+rotella dimensione)
            K: crea una sorgente     J: vai alla prossima cascata

            F: movimento ai bordi     F11: schermo intero     H: nascondi questo testo
            """;

        Label AddLabel(Vector2 position)
        {
            var label = new Label { Position = position };
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            label.AddThemeConstantOverride("outline_size", 6);
            hud.AddChild(label);
            return label;
        }
    }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, 0.1f);
        _camera.Advance(dt);
        UseBrush();
        if (_match.Advance(delta) > 0) _ground.Refresh();
        _crowd.Draw(dt);

        bool boxing = _leftHeld && !_brush && _mouse.DistanceTo(_leftStart) > ClickSlack;
        _box.Visible = boxing;
        if (boxing)
        {
            var area = new Rect2(_leftStart, _mouse - _leftStart).Abs();
            (_box.Position, _box.Size) = (area.Position, area.Size);
        }
        var match = _match.Match;
        _status.Text = $"{Engine.GetFramesPerSecond()} fps    tempo {match.Tick / Match.TicksPerSecond / 60}:{match.Tick / Match.TicksPerSecond % 60:00}"
            + $"    persone {match.Units.Count}    selezionate {_crowd.Selected.Count}    simulazione {_match.TickMilliseconds:0.0} ms"
            + (_brush ? $"    PENNELLO {_brushRadius} m" : "");
    }

    private int _brushTick = -1;

    private void UseBrush()
    {
        if (!_brush || _camera.Pick(_mouse) is not { } hit)
        {
            _ground.ShowRing(Vector2.Zero, 0);
            return;
        }
        var at = _planet.Wrap(_planet.Focus + hit);
        _ground.ShowRing(at, _brushRadius);
        // One edit per tick: frames come faster than the match.
        if (!_leftHeld || _brushTick == _match.Match.Tick) return;
        _brushTick = _match.Match.Tick;
        _match.Send(Command.Reshape(Player, Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y), _brushRadius, Input.IsKeyPressed(Key.Shift) ? -5 : 5));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseMotion motion:
                _mouse = motion.Position;
                if (motion.ButtonMask.HasFlag(MouseButtonMask.Right)) _camera.Drag(motion.Position - motion.Relative, motion.Position);
                else if (motion.ButtonMask.HasFlag(MouseButtonMask.Middle)) _camera.Turn(motion.Relative.X * 0.006f);
                break;
            case InputEventMouseButton button:
                _mouse = button.Position;
                OnButton(button);
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                OnKey(key.PhysicalKeycode);
                break;
        }
    }

    private void OnButton(InputEventMouseButton button)
    {
        switch (button.ButtonIndex)
        {
            case MouseButton.WheelUp or MouseButton.WheelDown when button.Pressed:
                int step = button.ButtonIndex == MouseButton.WheelUp ? -1 : 1;
                if (_brush && button.CtrlPressed) _brushRadius = Math.Clamp(_brushRadius - step * 2, 4, 30);
                else _camera.ZoomBy(step);
                break;
            case MouseButton.Left when button.Pressed:
                _leftHeld = true;
                _leftStart = button.Position;
                if (button.DoubleClick && !_brush && _camera.Pick(button.Position) is { } place)
                    _camera.GlideTo(_planet.Focus + place, 0.3f);
                break;
            case MouseButton.Left when _leftHeld:
                _leftHeld = false;
                if (_brush) break;
                if (button.Position.DistanceTo(_leftStart) > ClickSlack)
                    _crowd.SelectInside(new Rect2(_leftStart, button.Position - _leftStart).Abs(), Player);
                else _crowd.SelectAt(button.Position, Player);
                break;
            case MouseButton.Right when button.Pressed:
                _rightStart = button.Position;
                break;
            case MouseButton.Right:
                if (button.Position.DistanceTo(_rightStart) > ClickSlack || _crowd.Selected.Count == 0) break;
                if (_camera.Pick(button.Position) is not { } goal) break;
                var cell = _planet.Wrap(_planet.Focus + goal);
                _match.Send(Command.Move(Player, _crowd.Selected.Order(), Mathf.RoundToInt(cell.X), Mathf.RoundToInt(cell.Y)));
                break;
        }
    }

    private int _nextSpring;

    private void OnKey(Key key)
    {
        switch (key)
        {
            case Key.N: _camera.FaceNorth(); break;
            case Key.Space: _camera.GlideTo(Home, 0.35f); break;
            case Key.F: _camera.EdgeScroll = !_camera.EdgeScroll; break;
            case Key.H: _help.Visible = !_help.Visible; break;
            case Key.T: _brush = !_brush; break;
            case Key.K when _camera.Pick(_mouse) is { } hit:
                var spot = _planet.Wrap(_planet.Focus + hit);
                _match.Send(Command.Spring(Player, Mathf.RoundToInt(spot.X), Mathf.RoundToInt(spot.Y)));
                break;
            case Key.J when _match.Match.World.Water.Springs.Count > 0:
                var world = _match.Match.World;
                int spring = world.Water.Springs[_nextSpring++ % world.Water.Springs.Count];
                _camera.GlideTo(new Vector2(world.XOf(spring), world.ZOf(spring)), 0.45f);
                break;
            case Key.F11:
                var window = GetWindow();
                window.Mode = window.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
                break;
        }
    }
}
