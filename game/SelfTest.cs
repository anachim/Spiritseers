using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Spiritseers.Simulation;
using Resource = Spiritseers.Simulation.Resource;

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
            await Shot("g1-start");

            Check("all the water is drawn, sea included", game._ground.WronglyDrawn() == 0);

            int target = Enumerable.Range(0, units.Count).First(i => units.Owner(i) == Player && game._crowd.OnScreen(i, everywhere) != null);
            await Click(MouseButton.Left, game._crowd.OnScreen(target, everywhere)!.Value);
            Check("a click selects one person", game._crowd.Selected.SetEquals([target]));

            var size = game.GetViewport().GetVisibleRect().Size;
            var corner = new Vector2(20, 200);
            Move(corner); Button(MouseButton.Left, corner, true); await Frames(1);
            Move(size - corner, MouseButtonMask.Left); await Frames(2);
            Check("the selection box is visible while dragging", game._box.Visible);
            Button(MouseButton.Left, size - corner, false); await Frames(1);
            Check("a box selects a group", game._crowd.Selected.Count >= 3);
            Check("only your own people are selected", game._crowd.Selected.All(u => units.Owner(u) == Player));

            var group = game._crowd.Selected.ToArray();
            var aim = size * new Vector2(0.7f, 0.35f);
            var goal = game._planet.Wrap(game._planet.Focus + game._camera.Pick(aim)!.Value);
            float Away() => group.Average(u => game._planet.WrapDelta(game._match.PositionOf(u, game._planet) - goal).Length());
            float before = Away();
            await Click(MouseButton.Right, aim);
            await Seconds(1.5);
            await Shot("g2-marching");
            Check("a right click sends them there", Away() < before - 3);

            // The village, through the same buttons and clicks a player uses.
            var match = game._match.Match;
            var village = match.Villages[Player];
            Press(Look.Now.Keys.Home);
            await Seconds(1);
            Button Find(string name) => (Button)game._hud.FindChild(name, true, false);
            async Task Push(Button button) => await Click(MouseButton.Left, button.GetGlobalRect().GetCenter());
            await Push(Find("Free"));
            Check("the button selects who is free", game._crowd.Selected.Count == game._match.Match.Workers.Where((w, u) => units.Owner(u) == Player && w.IsFree).Count() && game._crowd.Selected.Count > 0);
            Vector2 ScreenOf(int c)
            {
                var place = new Vector2(match.World.XOf(c), match.World.ZOf(c));
                return game._camera.UnprojectPosition(game._planet.Bend(game._planet.WrapDelta(place - game._planet.Focus), game._planet.GroundAt(place)));
            }
            int SourceAtHand(string id) => match.Sources.All.Where(s => s.Type.Id == id && game.CellUnder(ScreenOf(s.Cell)) == s.Cell)
                .MinBy(s => match.World.Spacing(s.Cell, match.Buildings.All[Player].Cell))!.Cell;
            game._crowd.Selected.Clear();
            game._crowd.Selected.UnionWith([0, 1]);
            await Click(MouseButton.Right, ScreenOf(SourceAtHand("berries")));
            await Seconds(0.2);
            Check("a right click on berries gives a job", match.Workers[0].Job == Job.Food && match.Workers[1].Job == Job.Food);

            async Task<Building?> PlaceByMouse(string id)
            {
                Press(Look.Now.Buildings.First(b => b.Building == id).Key);
                var kind = match.Rules.Building(id);
                for (int ring = 5; ring < 20; ring++)
                    foreach (int c in match.World.Square(match.Buildings.All[Player].Cell, ring))
                    {
                        if (!match.Buildings.CanPlace(kind, c)) continue;
                        var place = new Vector2(match.World.XOf(c), match.World.ZOf(c));
                        var point = game._planet.Bend(game._planet.WrapDelta(place - game._planet.Focus), game._planet.GroundAt(place));
                        var screen = game._camera.UnprojectPosition(point);
                        if (screen.X < 600 || screen.X > size.X - 200 || screen.Y < 120 || screen.Y > size.Y - 120 || game.CellUnder(screen) != c) continue;
                        Move(screen);
                        await Frames(3);
                        await Shot($"g7-preview-{id}");
                        await Click(MouseButton.Left, screen);
                        await Seconds(0.2);
                        return match.Buildings.At(c);
                    }
                return null;
            }
            var house = await PlaceByMouse("house");
            var field = await PlaceByMouse("field");
            var shed = await PlaceByMouse("woodshed");
            Check("a house and a field are placed with the mouse", house is { IsSite: true } && field is { IsSite: true });
            game._crowd.Selected.Clear();
            await Click(MouseButton.Left, ScreenOf(house!.Cell));
            Check("a click selects a house", game._home == house);
            int wood = SourceAtHand("tree");
            await Click(MouseButton.Right, ScreenOf(wood));
            await Seconds(0.2);
            Check("a right click tells newborns where to go", house.Flag is { } first && match.Sources.At(first.Cell) != null);

            // Planted in advance, chosen by the house, moved, and one more taken away.
            int[] free = match.World.Square(match.Buildings.All[Player].Cell, 14).Where(c =>
                match.Buildings.CanPlace(match.Rules.Building("house"), c) && ScreenOf(c) is var at && game.CellUnder(at) == c
                && at.X > 200 && at.X < size.X - 200 && at.Y > 200 && at.Y < size.Y - 200).ToArray();
            Vector2 Cloth(int cell) => game.OnScreen(cell, game._scenery.FlagHeight * 0.85f)!.Value;
            int here = free[0], there = free[^1];
            Press(Look.Now.Keys.Flag);
            Move(ScreenOf(here));
            await Frames(3);
            await Shot("g7-preview-flag");
            await Click(MouseButton.Left, ScreenOf(here));
            await Seconds(0.2);
            Check("a flag is planted with the mouse", match.Flags.At(here, Player) is { } waiting && match.Flags.UsersOf(waiting) == 0);
            await Click(MouseButton.Left, ScreenOf(house.Cell));
            await Click(MouseButton.Right, Cloth(here));
            await Seconds(0.2);
            Check("a house chooses the flag that is clicked, and leaves the other", house.Flag?.Cell == here && match.Flags.All.Count == 1);
            await Click(MouseButton.Left, Cloth(here));
            Check("a click selects a flag", game._flag == house.Flag && game._home == null);
            await Click(MouseButton.Right, ScreenOf(there));
            await Seconds(0.2);
            Check("a right click moves the flag, and the house follows", house.Flag?.Cell == there && match.Flags.All.Count == 1);
            await Seconds(0.5);
            await Shot("g7-flag-moved");
            await Push(Find("Flag"));
            await Click(MouseButton.Left, ScreenOf(here));
            await Seconds(0.2);
            bool two = match.Flags.All.Count == 2;
            Press(Look.Now.Keys.Demolish);
            await Click(MouseButton.Left, Cloth(here));
            await Seconds(0.2);
            Check("a flag is taken away by demolishing it", two && match.Flags.All.Count == 1);

            // People waiting at a flag can still be selected one by one, from any distance.
            await Push(Find("Free"));
            int[] waitingThere = [.. game._crowd.Selected];
            await Click(MouseButton.Right, Cloth(there));
            for (int i = 0; i < 160; i++) game._match.Tick();
            var (spotNow, zoomNow) = (game._planet.Focus, game._camera.Zoom);
            var flagAt = new Vector2(match.World.XOf(there), match.World.ZOf(there));
            bool each = waitingThere.Length > 0;
            foreach (float far in new[] { zoomNow, 0.5f, 0.7f })
            {
                game._camera.JumpTo(flagAt, far);
                await Frames(3);
                foreach (int unit in waitingThere)
                {
                    await Click(MouseButton.Left, game._crowd.OnScreen(unit, everywhere)!.Value);
                    each &= game._flag == null && game._crowd.Selected.Count == 1;
                }
                await Shot($"g7-flag-people-{Mathf.RoundToInt(far * 100)}");
            }
            Check("a flag does not take the clicks meant for the people around it", each);
            game._camera.JumpTo(spotNow, zoomNow);
            await Frames(3);

            await Click(MouseButton.Left, Cloth(there));
            await Click(MouseButton.Right, ScreenOf(wood));
            await Seconds(0.5);
            Check("a flag moved to a tree means work", house.Flag is { } last && match.Sources.At(last.Cell) != null);
            await Shot("g7-flag");
            game._match.Speed = 4;
            await Seconds(5);
            await Shot("g8-site");
            for (int i = 0; i < 2500; i++) game._match.Tick();
            game._scenery.Refresh();
            await Frames(3);
            await Shot("g9-village");
            Check("all of them get built", house!.Done && field!.Done && shed is { Done: true });
            Check("and people are born", village.People > 5);
            GD.Print($"     after {match.Tick / 20} s: {village.People} people, {village.Stock(Resource.Food)} food, {village.Stock(Resource.Wood)} wood");
            game._match.Speed = 1;

            // A ramp in the nearest wall that shuts off some land.
            var ramp = match.Rules.Buildings.First(b => b.Digs != null);
            var area = match.World;
            int wall = -1, up = -1;
            for (int ring = 10; ring < 120 && wall < 0; ring++)
                foreach (int c in area.Square(match.Buildings.All[Player].Cell, ring).Where(c => area.Spacing(c, match.Buildings.All[Player].Cell) == ring))
                    if (match.CanBuild(Player, ramp, c) && Digging.Plan(area, ramp.Digs!, c) is { Rows: > 8 } way) { (wall, up) = (c, way.Top); break; }
            var foot = new Vector2(area.XOf(wall), area.ZOf(wall));
            var along = game._planet.WrapDelta(new Vector2(area.XOf(up), area.ZOf(up)) - foot);
            game._camera.JumpTo(foot + along / 2, 0.4f, Mathf.Atan2(along.X, -along.Y));
            await Frames(3);
            Press(Look.Now.Buildings.First(b => b.Building == ramp.Id).Key);
            Move(ScreenOf(wall));
            await Frames(3);
            await Shot("g8-preview-ramp");
            await Click(MouseButton.Left, ScreenOf(wall));
            await Seconds(0.2);
            var dig = match.Buildings.All[^1];
            Check("a ramp is placed with the mouse", dig is { IsSite: true, Digging: not null });
            game._match.Send(Command.Work(Player, Enumerable.Range(0, units.Count).Where(u => units.Owner(u) == Player), area.XOf(dig.Cell), area.ZOf(dig.Cell)));
            for (int i = 0; i < 6000 && dig.Digging!.Dug * 2 < dig.Digging.Rows; i++) game._match.Tick();
            game._ground.Refresh();
            game._scenery.Refresh();
            await Frames(3);
            await Shot("g8-ramp-half");
            for (int i = 0; i < 6000 && !dig.Gone; i++) game._match.Tick();
            Check("and it gets dug", dig is { Gone: true, Digging: { } done } && done.Dug == done.Rows);
            game._match.Send(Command.Move(Player, [0], area.XOf(up), area.ZOf(up)));
            for (int i = 0; i < 1200; i++) game._match.Tick();
            game._ground.Refresh();
            game._scenery.Refresh();
            await Frames(3);
            await Shot("g8-ramp");
            Check("people climb it to the top", area.Spacing(area.CellAt(units.Position(0)), up) <= 2);
            Press(Look.Now.Keys.Home);
            await Seconds(1.2);

            var focus = game._planet.Focus;
            Move(size / 2); Button(MouseButton.Right, size / 2, true);
            for (int i = 1; i <= 10; i++) { Move(size / 2 + new Vector2(i * 12, 0), MouseButtonMask.Right); await Frames(1); }
            Button(MouseButton.Right, size / 2 + new Vector2(120, 0), false); await Frames(2);
            Check("dragging with the right button moves the view", game._planet.WrapDelta(game._planet.Focus - focus).Length() > 2);

            float zoom = game._camera.Zoom;
            for (int i = 0; i < 12; i++) Button(MouseButton.WheelDown, size / 2, true);
            await Seconds(1.2);
            Check("the wheel zooms out to the planet", game._camera.Zoom > 0.95f && zoom < 0.5f);
            await Shot("g3-planet");

            Press(Look.Now.Keys.NextSpring);
            await Seconds(1.5);
            Check("J flies to a waterfall", game._camera.Zoom < 0.5f);
            await Shot("g4-waterfall");

            var world = game._match.Match.World;
            int spring = world.Water.Springs[0];
            var top = new Vector2(world.XOf(spring), world.ZOf(spring));
            var sea = Enumerable.Range(0, world.CellCount).Where(world.Water.IsSea)
                .Select(c => game._planet.WrapDelta(new Vector2(world.XOf(c), world.ZOf(c)) - top)).MinBy(d => d.Length());
            for (float far = 6; far < sea.Length(); far += 2)
            {
                var at = game._planet.Wrap(top + sea.Normalized() * far);
                game._match.Send(Command.Reshape(Player, Mathf.RoundToInt(at.X), Mathf.RoundToInt(at.Y), 5, -20));
            }
            for (int i = 0; i < 1200; i++) game._match.Tick();
            game._ground.Refresh();
            for (int view = 0; view < 2; view++)
            {
                game._camera.JumpTo(top + sea * 0.6f, 0.42f, Mathf.Atan2(-sea.X, sea.Y) + view * 1.2f);
                await Shot($"g6-channel-{view}");
            }

            Press(Look.Now.Keys.Home);
            await Seconds(1.2);
            Press(Look.Now.Keys.Brush);
            var spot = size * new Vector2(0.35f, 0.6f);
            Move(spot); await Frames(2);
            int cell = game._planet.CellAt(game._planet.Focus + game._camera.Pick(spot)!.Value);
            int height = game._match.Match.World.Height(cell);
            Button(MouseButton.Left, spot, true);
            await Seconds(1);
            Button(MouseButton.Left, spot, false);
            await Frames(2);
            Check("the brush raises the ground", game._match.Match.World.Height(cell) > height + 10);
            await Shot("g5-brush");
            Press(Look.Now.Keys.Brush);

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
