using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Spiritseers.Simulation;

namespace Spiritseers.Game;

public partial class Main
{
    /// <summary>Plays the real game through real input events. Run with: -- --selftest folder</summary>
    private static class SelfTest
    {
        public static async void Run(Main game, string folder)
        {
            try
            {
                bool ok = await Play(game, folder);
                game.GetTree().Quit(ok ? 0 : 1);
            }
            catch (Exception error)
            {
                GD.PrintErr(error);
                game.GetTree().Quit(1);
            }
        }

        private static async Task<bool> Play(Main game, string folder)
        {
            bool all = true;
            void Check(string what, bool ok) { GD.Print($"{(ok ? "ok  " : "FAIL")} {what}"); all &= ok; }
            async Task Frames(int count) { for (int i = 0; i < count; i++) await game.ToSignal(game.GetTree(), SceneTree.SignalName.ProcessFrame); }
            async Task Seconds(double time) => await game.ToSignal(game.GetTree().CreateTimer(time), SceneTreeTimer.SignalName.Timeout);
            async Task Shot(string name)
            {
                await Frames(2);
                await game.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                game.GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
            }
            void Send(InputEvent e) => game.GetViewport().PushInput(e, true);
            void Move(Vector2 to, MouseButtonMask held = 0) => Send(new InputEventMouseMotion { Position = to, Relative = to - game._mouse, ButtonMask = held });
            void Button(MouseButton button, Vector2 at, bool down) => Send(new InputEventMouseButton { ButtonIndex = button, Position = at, Pressed = down });
            void Press(Key key) => Send(new InputEventKey { PhysicalKeycode = key, Pressed = true });
            async Task Click(MouseButton button, Vector2 at) { Move(at); Button(button, at, true); await Frames(1); Button(button, at, false); await Frames(2); }

            var units = game._match.Match.Units;
            var everywhere = new Rect2(-1e6f, -1e6f, 2e6f, 2e6f);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            await Seconds(0.5);
            await Shot("g1-inizio");

            Check("all the water is drawn, sea included", game._ground.WronglyDrawn() == 0);

            int target = Enumerable.Range(0, units.Count).First(i => units.Owner(i) == Player && game._crowd.OnScreen(i, everywhere) != null);
            await Click(MouseButton.Left, game._crowd.OnScreen(target, everywhere)!.Value);
            Check("a click selects one person", game._crowd.Selected.SetEquals([target]));

            var size = game.GetViewport().GetVisibleRect().Size;
            var corner = new Vector2(20, 20);
            Move(corner); Button(MouseButton.Left, corner, true); await Frames(1);
            Move(size - corner, MouseButtonMask.Left); await Frames(2);
            Check("the selection box is visible while dragging", game._box.Visible);
            Button(MouseButton.Left, size - corner, false); await Frames(1);
            Check("a box selects a group", game._crowd.Selected.Count > 5);
            Check("only your own people are selected", game._crowd.Selected.All(u => units.Owner(u) == Player));

            var group = game._crowd.Selected.ToArray();
            var aim = size * new Vector2(0.7f, 0.35f);
            var goal = game._planet.Wrap(game._planet.Focus + game._camera.Pick(aim)!.Value);
            float Away() => group.Average(u => game._planet.WrapDelta(game._match.PositionOf(u, game._planet) - goal).Length());
            float before = Away();
            await Click(MouseButton.Right, aim);
            await Seconds(1.5);
            await Shot("g2-in-marcia");
            Check("a right click sends them there", Away() < before - 3);

            var focus = game._planet.Focus;
            Move(size / 2); Button(MouseButton.Right, size / 2, true);
            for (int i = 1; i <= 10; i++) { Move(size / 2 + new Vector2(i * 12, 0), MouseButtonMask.Right); await Frames(1); }
            Button(MouseButton.Right, size / 2 + new Vector2(120, 0), false); await Frames(2);
            Check("dragging with the right button moves the view", game._planet.WrapDelta(game._planet.Focus - focus).Length() > 2);

            float zoom = game._camera.Zoom;
            for (int i = 0; i < 12; i++) Button(MouseButton.WheelDown, size / 2, true);
            await Seconds(1.2);
            Check("the wheel zooms out to the planet", game._camera.Zoom > 0.95f && zoom < 0.5f);
            await Shot("g3-pianeta");

            Press(Key.J);
            await Seconds(1.5);
            Check("J flies to a waterfall", game._camera.Zoom < 0.5f);
            await Shot("g4-cascata");

            var world = game._match.Match.World;
            int spring = world.Water.Springs[0];
            var top = new Vector2(world.XOf(spring), world.ZOf(spring));
            var sea = Enumerable.Range(0, world.CellCount).Where(world.Water.IsSea)
                .Select(c => game._planet.WrapDelta(new Vector2(world.XOf(c), world.ZOf(c)) - top)).MinBy(d => d.Length());
            for (float along = 6; along < sea.Length(); along += 2)
            {
                var at = game._planet.Wrap(top + sea.Normalized() * along);
                game._match.Send(Command.Reshape(Player, Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y), 5, -20));
            }
            for (int i = 0; i < 1200; i++) game._match.Tick();
            game._ground.Refresh();
            for (int view = 0; view < 2; view++)
            {
                game._camera.JumpTo(top + sea * 0.6f, 0.42f, Mathf.Atan2(-sea.X, sea.Y) + view * 1.2f);
                await Shot($"g6-canale-{view}");
            }

            Press(Key.Space);
            await Seconds(1.2);
            Press(Key.T);
            var spot = size * new Vector2(0.35f, 0.6f);
            Move(spot); await Frames(2);
            int cell = game._planet.CellAt(game._planet.Focus + game._camera.Pick(spot)!.Value);
            int height = game._match.Match.World.Height(cell);
            Button(MouseButton.Left, spot, true);
            await Seconds(1);
            Button(MouseButton.Left, spot, false);
            await Frames(2);
            Check("the brush raises the ground", game._match.Match.World.Height(cell) > height + 10);
            await Shot("g5-pennello");
            Press(Key.T);

            Check("the water is still drawn right after the changes", game._ground.WronglyDrawn() == 0);

            var times = new List<double>();
            for (int i = 0; i < 600; i++)
            {
                long start = Stopwatch.GetTimestamp();
                await Frames(1);
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            times.Sort();
            GD.Print($"     {units.Count} people: {1000 / times.Average():0} fps average, slowest 1% {times[594]:0.0} ms, simulation {game._match.TickMilliseconds:0.0} ms per tick");

            // What was just played must play back to the very same state.
            Check("the recorded match replays exactly", game._match.Recording.Play().Checksum() == game._match.Match.Checksum());
            return all;
        }
    }
}
