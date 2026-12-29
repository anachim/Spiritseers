# Godot side

What the `game` folder does: input, camera, drawing and interface. It never decides the rules.

## Main types

| Type | What it does |
|---|---|
| `Main` | Builds the match and turns input into camera moves and commands |
| `MatchRunner` | Runs the simulation at its pace and records the match |
| `PlanetView` | Shows the flat world as a planet, bent around the focused point |
| `CameraRig` | The camera: zoom also decides tilt and curvature |
| `GroundView` | Land and water, from textures read from the simulation |
| `CrowdView` | All the people in one draw call, and which one is under the pointer |
| `SceneryView` | Trees, berries, rocks and buildings |
| `Hud` | Stocks, buildings and hints |
| `Look` | Camera, colours, keys and texts, from `data/interface.json` |
| `SelfTest` | Plays the game on its own, for the automatic test |

`PlanetView` and `shaders/bend.gdshaderinc` do the same calculation, one in C# and one on the graphics card: **they
must be changed together**, or clicks no longer match what is seen.

## Running it

It needs the **.NET** version of Godot: the standard one does not support C#.

Options, after `--`: `--seed <number>`, `--units <number>`, `--selftest <folder>`.

**See also:** [Camera](../game/camera.md), [Testing](testing.md), [Architecture](architecture.md).
