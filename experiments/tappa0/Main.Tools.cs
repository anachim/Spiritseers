using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Tappa0;

/// <summary>Terrain brush, crowd, selection and orders.</summary>
public partial class Main
{
    private const int MaxUnits = 5000;
    private const float UnitMiddle = 0.9f;

    private readonly List<(MultiMesh Set, List<Transform3D> Places)> _placed = [];
    private ImageTexture _heightTexture = null!;
    private ImageTexture _wetTexture = null!;
    private Units _units = null!;
    private MultiMeshInstance3D _crowd = null!;
    private ColorRect _box = null!;
    private bool _brush;
    private float _brushRadius = 10f;
    private Vector2 _leftStart, _rightStart;
    private bool _leftHeld;
    private double _stepTime;

    // Seen from orbit a person would be about one pixel, so they grow with distance.
    private float UnitSize => Math.Max(1f, Distance(_zoom) / 200f);

    private void BuildTools(CanvasLayer ui)
    {
        _units = new Units(_planet, MaxUnits) { Count = 2000 };
        _crowd = Props.Instances(Props.Person(), []);
        _crowd.Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = Props.Person(),
            InstanceCount = MaxUnits,
        };
        AddChild(_crowd);
        _box = new ColorRect { Color = new Color(1f, 0.9f, 0.2f, 0.2f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        ui.AddChild(_box);
        DrawUnits();
    }

    private void DrawUnits()
    {
        _units.FillBuffer();
        _crowd.Multimesh.Buffer = _units.Buffer;
        _crowd.Multimesh.VisibleInstanceCount = _units.Count;
        ((ShaderMaterial)_crowd.MaterialOverride).SetShaderParameter("size", UnitSize);
    }

    private void ToolsProcess(float dt)
    {
        long start = Stopwatch.GetTimestamp();
        _units.Step(dt);
        _stepTime = Mathf.Lerp(_stepTime, Stopwatch.GetElapsedTime(start).TotalMilliseconds, 0.05);
        DrawUnits();

        var ring = Vector3.Zero;
        var mouse = GetViewport().GetMousePosition();
        if (_brush && PickAt(mouse) is { } hit)
        {
            var at = Planet.Wrap(_planet.Focus + hit);
            ring = new Vector3(at.X, at.Y, _brushRadius);
            if (_leftHeld) Paint(at, (Input.IsKeyPressed(Key.Shift) ? -9f : 9f) * dt);
        }
        _terrain.SetShaderParameter("brush", ring);
        _box.Visible = !_brush && _leftHeld && mouse.DistanceTo(_leftStart) > 6;
        var area = new Rect2(_leftStart, mouse - _leftStart).Abs();
        _box.Position = area.Position;
        _box.Size = area.Size;
    }

    private string ToolsStatus() =>
        $"    unità {_units.Count} ({_stepTime:0.0} ms)    selezionate {_units.Selected.Count(s => s)}"
        + (_brush ? $"    PENNELLO {_brushRadius:0} m" : "");

    private void Paint(Vector2 centre, float amount)
    {
        int r = Mathf.CeilToInt(_brushRadius);
        for (int dz = -r; dz <= r; dz++)
        for (int dx = -r; dx <= r; dx++)
        {
            int x = Mathf.FloorToInt(centre.X) + dx, z = Mathf.FloorToInt(centre.Y) + dz;
            float d = new Vector2(x, z).DistanceTo(centre) / _brushRadius;
            if (d >= 1) continue;
            ref float h = ref _planet.Heights[Mathf.PosMod(z, Planet.Size) * Planet.Size + Mathf.PosMod(x, Planet.Size)];
            h = Mathf.Clamp(h + amount * (1 - Mathf.SmoothStep(0f, 1f, d)), -10f, 32f);
        }
        _planet.Flow(centre, r);
        _heightTexture.Update(HeightImage());
        _wetTexture.Update(WetImage());
        foreach (var (set, places) in _placed)
            for (int i = 0; i < places.Count; i++)
            {
                var o = places[i].Origin;
                var p = new Vector2(o.X, o.Z);
                if (Planet.WrapDelta(p - centre).Length() > _brushRadius + 1) continue;
                places[i] = new Transform3D(places[i].Basis, new Vector3(o.X, _planet.HeightAt(p), o.Z));
                set.SetInstanceTransform(i, places[i]);
            }
    }

    private Image WetImage() => Image.CreateFromData(Planet.Size, Planet.Size, false, Image.Format.R8, _planet.Wet);

    private Image HeightImage() => Image.CreateFromData(Planet.Size, Planet.Size, false, Image.Format.Rf,
        System.Runtime.InteropServices.MemoryMarshal.AsBytes(_planet.Heights.AsSpan()).ToArray());

    /// <summary>Screen position of a unit, or null when it is behind the camera, the horizon or a hill.</summary>
    private Vector2? UnitOnScreen(int i, Rect2 within)
    {
        var rel = Planet.WrapDelta(_units.Position[i] - _planet.Focus);
        float ground = _planet.SurfaceAt(_units.Position[i]);
        var point = _planet.Bend(rel, ground + UnitMiddle * UnitSize);
        if (_camera.IsPositionBehind(point)) return null;
        var screen = _camera.UnprojectPosition(point);
        if (!within.HasPoint(screen)) return null;
        if (PickAt(screen) is { } hit)
        {
            var land = _planet.Bend(hit, _planet.SurfaceAt(_planet.Focus + hit));
            if (land.DistanceTo(_camera.Position) < point.DistanceTo(_camera.Position) - 1.5f * UnitSize) return null;
        }
        return screen;
    }

    private int UnitAt(Vector2 mouse)
    {
        // Tolerance: half a body, and never less than a comfortable click.
        const float Reach = 60f;
        int best = -1;
        float bestGap = float.MaxValue;
        for (int i = 0; i < _units.Count; i++)
        {
            if (UnitOnScreen(i, new Rect2(mouse - Vector2.One * Reach, Vector2.One * Reach * 2)) is not { } at) continue;
            var rel = Planet.WrapDelta(_units.Position[i] - _planet.Focus);
            float away = _camera.Position.DistanceTo(_planet.Bend(rel, _planet.HeightAt(_units.Position[i])));
            float body = UnitMiddle * UnitSize / away * GetViewport().GetVisibleRect().Size.Y / (2 * Mathf.Tan(Mathf.DegToRad(FieldOfView / 2)));
            float gap = at.DistanceTo(mouse);
            if (gap < Math.Max(10f, body) && gap < bestGap) { bestGap = gap; best = i; }
        }
        return best;
    }

    private bool ToolsInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.T }:
                _brush = !_brush;
                return true;
            case InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.U }:
                _units.Count = _units.Count == 2000 ? MaxUnits : 2000;
                return true;
            case InputEventMouseButton { Pressed: true, CtrlPressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel when _brush:
                _brushRadius = Mathf.Clamp(_brushRadius + (wheel.ButtonIndex == MouseButton.WheelUp ? 2 : -2), 4, 30);
                return true;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } left:
                _leftHeld = left.Pressed;
                if (left.Pressed) { _leftStart = left.Position; return _brush; }
                if (!_brush) Select(left.Position);
                return true;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } right:
                if (right.Pressed) _rightStart = right.Position;
                else if (right.Position.DistanceTo(_rightStart) < 5 && PickAt(right.Position) is { } goal)
                    _units.Order(Planet.Wrap(_planet.Focus + goal));
                return true;
            default:
                return false;
        }
    }

    private void Select(Vector2 end)
    {
        Array.Fill(_units.Selected, false);
        if (end.DistanceTo(_leftStart) > 6)
        {
            var area = new Rect2(_leftStart, end - _leftStart).Abs();
            for (int i = 0; i < _units.Count; i++)
                _units.Selected[i] = UnitOnScreen(i, area) != null;
        }
        else if (UnitAt(end) is >= 0 and var one) _units.Selected[one] = true;
    }

    private async Task WaterTest(string folder)
    {
        async Task Shot(string name)
        {
            DrawUnits();
            for (int f = 0; f < 4; f++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        }
        void Check(string what, bool ok) => GD.Print($"{(ok ? "ok  " : "FAIL")} {what}");
        var pit = new Vector2(20, 500);
        // Nearest open water to the pit, wherever the generator put it.
        var sea = Enumerable.Range(0, _planet.Wet.Length).Where(i => _planet.Heights[i] < -2)
            .Select(i => new Vector2(i % Planet.Size, i / Planet.Size))
            .MinBy(p => Planet.WrapDelta(p - pit).Length());
        var way = Planet.WrapDelta(sea - pit);
        SetView(pit + way * 0.4f, 0.42f, 0.5f);

        _brushRadius = 10;
        for (int k = 0; k < 40; k++) Paint(pit, -0.2f);
        Check("an isolated pit below sea level stays dry", _planet.HeightAt(pit) < -2 && !_planet.IsWet(pit));
        Check("people can walk in the dry pit", _units.Walkable(pit));
        await Shot("11-buca-asciutta");

        _brushRadius = 5;
        for (float t = 0; t < way.Length(); t += 1.5f)
            for (int k = 0; k < 40 && _planet.HeightAt(pit + way.Normalized() * t) > -1.5f; k++)
                Paint(Planet.Wrap(pit + way.Normalized() * t), -0.4f);
        Check("a channel to the sea floods it", _planet.IsWet(pit));
        Check("people cannot walk there any more", !_units.Walkable(pit));
        await Shot("12-canale");

        int wetBefore = _planet.Wet.Count(w => w != 0);
        var middle = Planet.Wrap(pit + way * 0.5f);
        _brushRadius = 8;
        for (int k = 0; k < 30; k++) Paint(middle, 0.3f);
        Check("a dam dries only the ground it raises", !_planet.IsWet(middle) && _planet.IsWet(pit) && _planet.Wet.Count(w => w != 0) < wetBefore);
        await Shot("13-diga");
    }

    private async void RunToolsTest(string folder)
    {
        try
        {
            SetProcess(false);
            _help.Visible = _status.Visible = _marker.Visible = false;
            if (OS.GetCmdlineUserArgs().Contains("--water-only"))
            {
                await WaterTest(folder);
                GetTree().Quit();
                return;
            }
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            async Task<Image> Shot(string? name = null)
            {
                for (int f = 0; f < 4; f++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var shot = GetViewport().GetTexture().GetImage();
                if (name != null) shot.SavePng($"{folder}/{name}.png");
                return shot;
            }

            // Click the pixels where the GPU really drew one unit, found by blinking its colour.
            var random = new Random(21);
            foreach (float zoom in OS.GetCmdlineUserArgs().Contains("--perf-only") ? [] : new[] { 0.1f, 0.35f, 0.7f, 1f })
            {
                int right = 0, wrong = 0, hidden = 0, far = 0, farRight = 0;
                for (int n = 0; n < 60; n++)
                {
                    int i = random.Next(_units.Count);
                    // Off-centre on purpose, up to the horizon.
                    float reach = Mathf.Lerp(25f, 200f, zoom) * random.NextSingle();
                    SetView(_units.Position[i] + Vector2.FromAngle(random.NextSingle() * Mathf.Tau) * reach, zoom, n);
                    Array.Fill(_units.Selected, false);
                    DrawUnits();
                    var off = await Shot();
                    _units.Selected[i] = true;
                    DrawUnits();
                    var on = await Shot();
                    var sum = Vector2.Zero; int lit = 0;
                    byte[] a = off.GetData(), b = on.GetData();
                    int width = on.GetWidth(), size = b.Length / (width * on.GetHeight());
                    for (int k = 0; k < b.Length; k += size)
                    {
                        // Blue or red turning yellow: water ripples never change this much.
                        if (Math.Abs(a[k] - b[k]) + Math.Abs(a[k + 1] - b[k + 1]) + Math.Abs(a[k + 2] - b[k + 2]) < 150) continue;
                        sum += new Vector2(k / size % width + 0.5f, k / size / width + 0.5f); lit++;
                    }
                    if (lit < 6) { hidden++; continue; }
                    int got = UnitAt(sum / lit);
                    bool ok = got == i;
                    if (!ok)
                    {
                        string Where(int u) => u < 0 ? "none" : UnitOnScreen(u, new Rect2(-9999, -9999, 99999, 99999)) is { } s ? $"{s.DistanceTo(sum / lit):0.0} px away" : "judged hidden";
                        GD.Print($"  wrong: zoom {zoom}, {lit} px lit, angle {Mathf.RadToDeg(reach / _planet.Radius):0}, wanted {Where(i)}, got {Where(got)}");
                    }
                    if (ok) right++; else wrong++;
                    if (reach / _planet.Radius > 0.7f) { far++; if (ok) farRight++; }
                }
                GD.Print($"select at zoom {zoom * 100:0}%: right {right}, wrong {wrong}, not visible {hidden}; towards the horizon {farRight}/{far}");
            }
            if (OS.GetCmdlineUserArgs().Contains("--select-only")) { GetTree().Quit(); return; }
            Array.Fill(_units.Selected, false);

            async Task Measure(string label, Action<float>? work = null)
            {
                var frames = new List<double>();
                long last = Stopwatch.GetTimestamp();
                for (int f = 0; f < 700; f++)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    double ms = Stopwatch.GetElapsedTime(last).TotalMilliseconds;
                    last = Stopwatch.GetTimestamp();
                    if (f > 100) frames.Add(ms);
                    work?.Invoke((float)ms / 1000f);
                }
                frames.Sort();
                GD.Print($"{label}: {1000 / frames.Average():0} fps average, slowest 1% {frames[frames.Count * 99 / 100]:0.0} ms, worst {frames[^1]:0.0} ms, crowd step {_stepTime:0.00} ms");
            }

            SetProcess(true);
            foreach (int count in new[] { 2000, 5000 })
            {
                _units.Count = count;
                foreach (float zoom in new[] { 0.35f, 1f })
                {
                    SetView(Vector2.Zero, zoom, 0.5f);
                    await Measure($"{count} units, zoom {zoom * 100:0}%");
                }
            }
            _units.Count = 2000;

            int blocked = Enumerable.Range(0, _units.Count).Count(i => !_units.Walkable(_units.Position[i]));
            GD.Print($"units standing in water or on cliffs: {blocked}");

            // A crowd ordered across the border must arrive.
            int[] group = Enumerable.Range(0, _units.Count).OrderBy(i => Planet.WrapDelta(_units.Position[i] - new Vector2(20, 0)).Length()).Take(60).ToArray();
            foreach (int i in group) _units.Selected[i] = true;
            var goal = new Vector2(Planet.Size - 25, 0);
            _units.Order(goal);
            SetProcess(false);
            for (int s = 0; s < 60 * 60; s++) _units.Step(1 / 60f);
            GD.Print($"crossing the border: {group.Count(i => Planet.WrapDelta(_units.Position[i] - goal).Length() < 14)}/60 arrived");
            SetView(goal, 0.3f, 0.5f); DrawUnits(); await Shot("8-unita");
            SetView(goal, 1f, 0f); DrawUnits(); await Shot("9-unita-pianeta");

            SetProcess(true);
            SetView(Vector2.Zero, 0.4f, 0.5f);
            var hill = new Vector2(505, 25); var pit = new Vector2(25, 505);
            float before = _planet.HeightAt(hill);
            _brushRadius = 14;
            await Measure("painting every frame", dt => { Paint(hill, 4f * dt); Paint(pit, -4f * dt); });
            GD.Print($"brush raised the hill from {before:0.0} to {_planet.HeightAt(hill):0.0} and dug the pit to {_planet.HeightAt(pit):0.0}");
            SetProcess(false);
            for (int k = 0; k < 40; k++) { Paint(hill, 0.4f); Paint(pit, -0.25f); }
            DrawUnits(); _status.Visible = _help.Visible = _marker.Visible = false;
            await Shot("10-pennello");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            GetTree().Quit(1);
        }
    }
}
