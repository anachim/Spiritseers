using System;
using System.Linq;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

/// <summary>Builds the match and turns the player's input into camera moves and commands.</summary>
public partial class Main : Node3D
{
    /// <summary>Who sits at this computer.</summary>
    private static int Player => 0;

    private readonly ControlLook _controls = Look.Now.Controls;

    private MatchRunner _match = null!;
    private PlanetView _planet = null!;
    private CameraRig _camera = null!;
    private GroundView _ground = null!;
    private CrowdView _crowd = null!;
    private ColorRect _box = null!;
    private Hud _hud = null!;
    private SceneryView _scenery = null!;
    private BuildingType? _placing;
    private bool _demolishing, _planting;
    private int _sceneryTick;
    private Building? _home;
    private Flag? _flag;
    private Vector2 _leftStart, _rightStart, _mouse;
    private bool _leftHeld, _brush;
    private int _brushRadius = Look.Now.Controls.BrushRadius;

    public override void _Ready()
    {
        var (look, rules) = (Look.Now, Rules.Load(Look.DataFolder));
        var setup = new MatchSetup((ulong)ReadNumber("--seed", look.Match.Seed), rules.Map.SizeLog2, ReadNumber("--units", rules.Village.StartPeople), rules.Map.Springs, true);
        _match = new MatchRunner(setup, rules);
        _planet = new PlanetView(_match.Match.World);

        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = look.Light.Ambient,
            AmbientLightEnergy = look.Light.AmbientEnergy,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(look.Light.SunPitch, look.Light.SunYaw, 0),
            LightColor = look.Light.Sun,
            LightEnergy = look.Light.SunEnergy,
            ShadowEnabled = true,
        };
        AddChild(new WorldEnvironment { Environment = environment });
        AddChild(sun);
        AddChild(_camera = new CameraRig());
        AddChild(_ground = new GroundView());
        AddChild(_crowd = new CrowdView());
        AddChild(_scenery = new SceneryView());
        _camera.Setup(_planet, environment, sun);
        _ground.Setup(_match.Match.World);
        _crowd.Setup(_match, _planet, _camera);
        _scenery.Setup(_match.Match, _planet);
        _camera.JumpTo(Home, look.Camera.HomeZoom);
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

    /// <summary>The first store still standing, or the first person.</summary>
    private Vector2 Home
    {
        get
        {
            var world = _match.Match.World;
            var depot = _match.Match.Buildings.All.FirstOrDefault(b => b.Owner == Player && b.Type.Stores.Count > 0 && !b.Gone);
            return depot == null ? _match.PositionOf(0, _planet) : new Vector2(world.XOf(depot.Cell), world.ZOf(depot.Cell) + Look.Now.Camera.HomeOffset);
        }
    }

    private void BuildHud()
    {
        AddChild(_hud = new Hud());
        _box = new ColorRect { Color = new Color(Look.Now.Hud.Box, Look.Now.Hud.BoxOpacity), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hud.AddChild(_box);
        _hud.Setup(_match.Match.Rules);
        _hud.FreeChosen += SelectFree;
        _hud.BuildChosen += StartPlacing;
        _hud.DemolishChosen += () => SetMode(null, !_demolishing);
        _hud.FlagChosen += () => SetMode(null, false, planting: !_planting);
    }

    private void SelectFree()
    {
        SetMode(null, false);
        (_home, _flag) = (null, null);
        _crowd.Selected.Clear();
        var match = _match.Match;
        for (int i = 0; i < match.Units.Count; i++)
            if (match.Units.Owner(i) == Player && match.Workers[i].IsFree) _crowd.Selected.Add(i);
    }

    /// <summary>What the next click would do, in one line.</summary>
    private string Hint()
    {
        var texts = Look.Now.Texts;
        if (_brush) return string.Format(texts.HintBrush, _brushRadius);
        if (_demolishing) return texts.HintDemolish;
        if (_placing != null) return _placing.Digs == null ? texts.HintPlace : texts.HintDig;
        if (_planting) return texts.HintPlant;
        if (_flag != null) return string.Format(texts.HintFlag, _match.Match.Flags.UsersOf(_flag));
        if (_home != null) return _home.Flag == null ? texts.HintHouse : texts.HintHouseSet;
        int count = _crowd.Selected.Count;
        if (count == 0) return "";
        return count == 1 ? texts.HintOnePerson : string.Format(texts.HintPeople, count);
    }

    private void StartPlacing(BuildingType kind) => SetMode(_placing == kind ? null : kind, false);

    private void SetMode(BuildingType? placing, bool demolishing, bool brush = false, bool planting = false) =>
        (_placing, _demolishing, _brush, _planting) = (placing, demolishing, brush, planting);

    private int? CellUnder(Vector2 screen) => _camera.Pick(screen) is { } hit ? _planet.CellAt(_planet.Focus + hit) : null;

    /// <summary>Screen position of a point above a cell, or null when it is behind the land.</summary>
    private Vector2? OnScreen(int cell, float above)
    {
        var world = _match.Match.World;
        var place = new Vector2(world.XOf(cell), world.ZOf(cell));
        var point = _planet.Bend(_planet.WrapDelta(place - _planet.Focus), _planet.GroundAt(place) + above);
        if (_camera.IsPositionBehind(point)) return null;
        var screen = _camera.UnprojectPosition(point);
        if (_camera.Pick(screen) is not { } hit) return screen;
        var land = _planet.Bend(hit, _planet.SurfaceAt(_planet.Focus + hit));
        return land.DistanceTo(_camera.Position) < point.DistanceTo(_camera.Position) ? null : screen;
    }

    /// <summary>The player's flag under the pointer. Only its upper half counts: people stand around the foot.</summary>
    private Flag? FlagUnder(Vector2 screen, float within = float.MaxValue)
    {
        float top = _scenery.FlagHeight;
        Flag? best = null;
        float nearest = within;
        foreach (var flag in _match.Match.Flags.All)
        {
            if (flag.Owner != Player || OnScreen(flag.Cell, top) is not { } high || OnScreen(flag.Cell, top / 2) is not { } low) continue;
            float gap = Geometry2D.GetClosestPointToSegment(screen, low, high).DistanceTo(screen);
            // From afar the reach shrinks with the flag, or it would cover everything around it.
            if (gap < Math.Min(_controls.FlagReach, low.DistanceTo(high)) && gap < nearest) (best, nearest) = (flag, gap);
        }
        return best;
    }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, 0.1f);
        _camera.Advance(dt);
        UseBrush();
        if (_match.Advance(delta) > 0)
        {
            _ground.Refresh();
            if (_match.Match.Tick >= _sceneryTick)
            {
                _scenery.Refresh();
                _sceneryTick = _match.Match.Tick + Look.Now.Scenery.RefreshTicks;
            }
        }
        _scenery.ShowGhostFlag(_planting && CellUnder(_mouse) is { } aim ? Target(aim) : null);
        _scenery.ShowGhost(_placing, _placing != null && CellUnder(_mouse) is { } spot ? spot : 0, Player);
        _crowd.Draw(dt);

        if (_home is { Gone: true }) _home = null;
        if (_flag != null && !_match.Match.Flags.All.Contains(_flag)) _flag = null;
        ShowFlags();
        if (_home != null && !_brush) _ground.ShowRing(new Vector2(_match.Match.World.XOf(_home.Cell), _match.Match.World.ZOf(_home.Cell)), Look.Now.Scenery.HomeRing);
        bool boxing = _leftHeld && !Busy && _mouse.DistanceTo(_leftStart) > _controls.ClickSlack;
        _box.Visible = boxing;
        if (boxing)
        {
            var area = new Rect2(_leftStart, _mouse - _leftStart).Abs();
            (_box.Position, _box.Size) = (area.Position, area.Size);
        }
        var match = _match.Match;
        _hud.Refresh(match, Player, string.Format(Look.Now.Texts.Status, Engine.GetFramesPerSecond(), match.Tick / Match.TicksPerSecond / 60,
            match.Tick / Match.TicksPerSecond % 60, _crowd.Selected.Count, _match.TickMilliseconds, _match.Speed), Hint(), _placing, _demolishing, _planting);
    }

    private void ShowFlags()
    {
        var chosen = _flag ?? _home?.Flag;
        bool changed = chosen != _scenery.Chosen;
        _scenery.Chosen = chosen;
        if (changed) _scenery.Refresh();
        _scenery.ShowFlags(Player);
    }

    /// <summary>The left button is doing something else than selecting.</summary>
    private bool Busy => _brush || _placing != null || _demolishing || _planting;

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
        _match.Send(Command.Reshape(Player, Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y), _brushRadius, Input.IsKeyPressed(Key.Shift) ? -_controls.BrushStrength : _controls.BrushStrength));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseMotion motion:
                _mouse = motion.Position;
                if (motion.ButtonMask.HasFlag(MouseButtonMask.Right)) _camera.Drag(motion.Position - motion.Relative, motion.Position);
                else if (motion.ButtonMask.HasFlag(MouseButtonMask.Middle)) _camera.Turn(motion.Relative.X * Look.Now.Camera.MouseTurn);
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
                if (_brush && button.CtrlPressed) _brushRadius = Math.Clamp(_brushRadius - step * _controls.BrushStep, _controls.SmallestBrush, _controls.LargestBrush);
                else _camera.ZoomBy(step);
                break;
            case MouseButton.Left when button.Pressed:
                _leftHeld = true;
                _leftStart = button.Position;
                if (button.DoubleClick && !Busy && _camera.Pick(button.Position) is { } place)
                    _camera.GlideTo(_planet.Focus + place, Look.Now.Camera.DoubleClickZoom);
                break;
            case MouseButton.Left when _leftHeld:
                _leftHeld = false;
                if (Busy)
                {
                    UseTool(button);
                    break;
                }
                (_home, _flag) = (null, null);
                if (button.Position.DistanceTo(_leftStart) > _controls.ClickSlack)
                    _crowd.SelectInside(new Rect2(_leftStart, button.Position - _leftStart).Abs(), Player);
                else
                {
                    // People gather around flags: whichever is closer to the pointer is taken.
                    _flag = FlagUnder(button.Position, _crowd.SelectAt(button.Position, Player));
                    if (_flag != null) _crowd.Selected.Clear();
                    if (_flag == null && _crowd.Selected.Count == 0 && CellUnder(button.Position) is { } cell
                        && _match.Match.Buildings.At(cell) is { Type.SendsPeople: true } home && home.Owner == Player) _home = home;
                }
                break;
            case MouseButton.Right when button.Pressed:
                _rightStart = button.Position;
                break;
            case MouseButton.Right:
                if (button.Position.DistanceTo(_rightStart) > _controls.ClickSlack) break;
                if (Busy) SetMode(null, false);
                else Order(button.Position);
                break;
        }
    }

    private void UseTool(InputEventMouseButton button)
    {
        if (_brush) return;
        var match = _match.Match;
        if (_demolishing && FlagUnder(button.Position) is { } flag)
        {
            _match.Send(Command.MoveFlag(Player, match.World.XOf(flag.Cell), match.World.ZOf(flag.Cell), -1));
            SetMode(null, false);
            return;
        }
        if (CellUnder(button.Position) is not { } cell) return;
        int x = match.World.XOf(cell), z = match.World.ZOf(cell);
        if (_demolishing)
        {
            _match.Send(Command.Demolish(Player, x, z));
            SetMode(null, false);
        }
        else if (_planting)
        {
            int spot = Target(cell);
            _match.Send(Command.PlantFlag(Player, match.World.XOf(spot), match.World.ZOf(spot)));
            if (!button.ShiftPressed) SetMode(null, false);
        }
        else if (_placing is { } kind && match.CanBuild(Player, kind, cell))
        {
            _match.Send(Command.Build(Player, kind, x, z));
            // Shift keeps placing the same building.
            if (!button.ShiftPressed) SetMode(null, false);
        }
    }

    /// <summary>The cell meant by a click on this one: the resource beside it, unless one of the player's buildings is there.</summary>
    private int Target(int cell)
    {
        var match = _match.Match;
        if (HasWork(match.Buildings.At(cell))) return cell;
        // One cell of tolerance: trunks and bushes are small targets.
        return match.World.Square(cell, 1).OrderBy(c => c == cell ? 0 : 1).FirstOrDefault(c => match.Sources.At(c) != null, cell);
    }

    private static bool HasWork(Building? building) =>
        building?.Owner == Player && (building.IsSite || building.Type.IsFarmed || building.Type.RaisesChildren);

    /// <summary>
    /// Gives the selected people, house or flag what was clicked: work or a place to go, a flag to choose, a place to stand.
    /// </summary>
    private void Order(Vector2 screen)
    {
        if (_crowd.Selected.Count == 0 && _home == null && _flag == null) return;
        var match = _match.Match;
        var flag = _flag == null ? FlagUnder(screen) : null;
        if ((flag?.Cell ?? CellUnder(screen)) is not { } cell) return;
        int goal = flag?.Cell ?? Target(cell);
        if (_flag != null)
        {
            _match.Send(Command.MoveFlag(Player, match.World.XOf(_flag.Cell), match.World.ZOf(_flag.Cell), goal));
            return;
        }
        if (_home != null)
        {
            // Pointing at the house itself keeps its people here. Shift gives the same flag to every house.
            int target = flag == null && match.Buildings.At(cell) == _home ? -1 : goal;
            foreach (var home in match.Buildings.All)
                if (!home.Gone && home.Owner == Player && home.Type.SendsPeople && (home == _home || Input.IsKeyPressed(Key.Shift)))
                    _match.Send(Command.ChooseFlag(Player, match.World.XOf(home.Cell), match.World.ZOf(home.Cell), target));
            return;
        }
        int x = match.World.XOf(goal), z = match.World.ZOf(goal);
        var people = _crowd.Selected.Order();
        _match.Send(HasWork(match.Buildings.At(goal)) || match.Sources.At(goal) != null ? Command.Work(Player, people, x, z) : Command.Move(Player, people, x, z));
    }

    private int _nextSpring;

    private void OnKey(Key key)
    {
        foreach (var entry in Look.Now.Buildings)
            if (key == entry.Key && _match.Match.Rules.Buildings.FirstOrDefault(b => b.Id == entry.Building) is { } type) StartPlacing(type);
        var keys = Look.Now.Keys;
        if (key == keys.North) _camera.FaceNorth();
        else if (key == keys.Home) _camera.GlideTo(Home, Look.Now.Camera.HomeZoom);
        else if (key == keys.EdgeScroll) _camera.EdgeScroll = !_camera.EdgeScroll;
        else if (key == keys.Help) _hud.ToggleHelp();
        else if (key == keys.Brush) SetMode(null, false, !_brush);
        else if (key == keys.Demolish) SetMode(null, !_demolishing);
        else if (key == keys.Flag) SetMode(null, false, planting: !_planting);
        else if (key == keys.Idle) SelectFree();
        else if (key == keys.Speed) _match.Speed = _match.Speed == 1 ? Look.Now.Match.FastSpeed : 1;
        else if (key == keys.Cancel)
        {
            if (!Busy)
            {
                (_home, _flag) = (null, null);
                _crowd.Selected.Clear();
            }
            SetMode(null, false);
        }
        else if (key == keys.Spring && _camera.Pick(_mouse) is { } hit)
        {
            var spot = _planet.Wrap(_planet.Focus + hit);
            _match.Send(Command.Spring(Player, Mathf.RoundToInt(spot.X), Mathf.RoundToInt(spot.Y)));
        }
        else if (key == keys.NextSpring && _match.Match.World.Water.Springs.Count > 0)
        {
            var world = _match.Match.World;
            int spring = world.Water.Springs[_nextSpring++ % world.Water.Springs.Count];
            _camera.GlideTo(new Vector2(world.XOf(spring), world.ZOf(spring)), Look.Now.Camera.SpringZoom);
        }
        else if (key == keys.Fullscreen)
        {
            var window = GetWindow();
            window.Mode = window.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
        }
    }
}
