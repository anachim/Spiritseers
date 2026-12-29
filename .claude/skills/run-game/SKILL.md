---
name: run-game
description: Build and run Spiritseers in Godot, run its automatic test, and take screenshots of the real game. Use it to see a change working, to check the game before a pull request or a release, or when asked to run, try or show the game.
---

# Running the game

## Automatic test

It plays the real game with simulated mouse and keyboard, and takes about a minute:

```
bash .claude/skills/run-game/selftest.sh <folder outside the repository>
```

- The last line is `RESULT:`, and the exit code is 0 only if every check passed and Godot reported no errors.
- Godot is taken from the `GODOT` variable, or searched for in the home folder. It must be the **.NET** version.
- It opens a window on the user's screen. Run one at a time.
- Its frame rate and tick times mean something only on an idle PC.

**Then open the screenshots and look at them.** The checks do not notice a wrong colour, a floating building or a
text that does not fit.

| Screenshot | What it shows |
|---|---|
| `g1-start`, `g2-marching` | The start, and a group on the move |
| `g7-preview-*`, `g7-flag*` | Placing buildings and flags, and a flag that was moved |
| `g8-site`, `g9-village` | Building sites, then the finished village |
| `g8-preview-ramp`, `g8-ramp-half`, `g8-ramp` | A ramp: planned, half dug, and finished with people on top |
| `g3-planet`, `g4-waterfall` | The view from afar, and a waterfall |
| `g6-channel-*`, `g5-brush` | A river along a dug channel, and raised ground |

## Trying something the test does not cover

The game is driven from `game/SelfTest.cs`, with its helpers `Click`, `Press`, `Move`, `Shot` and `Check`.

- **A new feature** gets its own checks and screenshot there, in the same branch.
- **A one-off attempt** goes in a throwaway copy, which also includes work not committed yet. From the root of
  the project, with `COPY` set to the full path of a new folder outside it:

```
mkdir -p "$COPY" && git ls-files -co --exclude-standard -z | xargs -0 cp --parents -t "$COPY"
```

Edit `SelfTest.cs` in the copy, then run the `selftest.sh` of the copy: it builds and runs the copy it belongs to.

- For an attempt, replace what `Play` does after its helpers, which are local functions. An unused one stops the build.
- To let time pass quickly, call `game._match.Tick()` in a loop (20 ticks are one second), then
  `game._scenery.Refresh()` before a screenshot.
- A key held down, such as Shift during a click, needs `Input.ParseInputEvent`: `Press` only sends a single key press.
- The script closes the game after 180 seconds: split longer attempts.

## Playing by hand

`dotnet build game`, then Godot with `--path game`. Options go after `--`: `--seed <number>`, `--units <number>`.
