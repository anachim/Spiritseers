# Architecture

The main technical choices, how the repository is divided, and how one moment of the game flows through it.

## Choices

- **Engine: Godot with C#.** MIT licence, no royalties. Confirmed by the stage 0 experiment.
- **Separate simulation**: a C# library that does not depend on Godot and is tested on its own.
- **Deterministic lockstep multiplayer**: only commands travel over the network.
- **External data**: logic and values are kept apart. All values, spirits, visions, units and buildings live in
  data files. The base game is itself a mod.

## Structure

```
Spiritseers/
  docs/                      this wiki
  data/                      every value: balance, limits, camera, colours, keys, texts
  src/Spiritseers.Simulation rules of the game, without depending on Godot
  tests/                     tests of the simulation
  game/                      Godot project: graphics, input, interface, network
  experiments/               throwaway code
  .claude/                   skills and agents for AI assistants
```

## From a click to the screen

1. `Main` turns the player's input into a `Command`: move, work, build and so on.
2. `MatchRunner` collects the commands and runs the simulation at its fixed pace, whatever the frame rate.
3. `Match.Step` applies the commands and advances the state by one tick.
4. The views read the state and draw it, blending the last two ticks so that movement looks smooth.

The arrow goes one way only: the simulation never knows that Godot exists, and the views never change its state. The
only way to change a match is a command, which is also the only thing that will travel over the network.

## Mods [G]

| Level | Content | Allowed |
|---|---|---|
| **Data** | Spirits, visions, units, balance | Yes, if approved |
| **Maps and graphics** | Maps, models, sounds | Yes, if approved |
| **Scripts** | New rules and modes | Yes, in a sandbox |

Planned distribution through **mod.io**, and possibly Steam Workshop. Terms, costs and Godot support are still to
be checked. The lobby checks that everyone has the same mods.

## Platforms

PC only, with mouse and keyboard. No consoles: an RTS is hard to play well with a controller.

**See also:** [Simulation](simulation.md), [Terrain, water and routes](terrain.md), [Godot side](godot.md), [Values](values.md).
