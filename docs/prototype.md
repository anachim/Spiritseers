# Prototype plan

The rules are in [design.md](design.md). This is the order in which to build them.

**The question to answer:** is choosing between teaching and binding fun, and does it lead to different matches?

## Content

| In | Out |
|---|---|
| Bear and Otter, 2 levels, 12 visions | Other spirits, third level, manifestation |
| 5 base spells, charge system | |
| Food, wood, stone, mana | Materials and combinations |
| Warrior, Slinger, Priest, tower | Special units |
| Succession, Wanderers | Different starting sets |
| Borderless world, changeable terrain, fog | Automatic opening of the paths |
| 1v1 against a simple AI and over the network | Teams, more than 2 players |
| Victory by elimination | Other victories |
| Values in external files | Mods, mod.io |

Placeholder graphics: simple shapes and clear colours.

## Structure

```
Spiritseers/
  docs/                      documents
  data/                      every value: balance, limits, camera, colours, keys, texts
  src/Spiritseers.Simulation rules of the game, without depending on Godot
  tests/                     tests of the simulation
  game/                      Godot project: graphics, input, interface, network
  experiments/               throwaway code
```

## Stages

A stage is closed only when all its checks are met.

### 0. Technical experiment

Throwaway code, to confirm Godot and the planet.

- [x] Crossing the border of the world shows no jumps
- [x] Zoom goes from the village to the whole planet without breaks or duplicates
- [x] A click selects the right object at every zoom, even near the horizon
- [x] A brush raises and lowers the ground in real time
- [x] 2,000 moving units stay smooth (goal: 60 fps on the development PC)

If a check fails, the same test is repeated in Unity before going on.

**Outcome (28 December 2026): passed, we go on with Godot.** The code is in `experiments/stage0`. Measured on an
RTX 4060 Laptop, at 1600x900, with placeholder graphics.

- The units of the test move in a straight line: the cost of real routes is to be measured in stage 1.
- With a world of 512 metres and mountains of 32, duplicates stay hidden with a margin of about 5 metres. Higher
  mountains need a larger world.
- Selecting overlapping units from the whole-planet view can be ambiguous.
- The camera is to be reviewed once there are final models.

### 1. Foundation of the simulation

- [x] Borderless grid, integer heights, slopes, connected water
- [x] Movement and routes, recomputed only where the ground changes
- [x] Same commands and same seed give the same checksum, tick by tick
- [x] A recorded match can be watched again
- [x] Flowing water: rivers, high lakes, waterfalls, dams and fords
- [x] Connected to Godot in the `game` folder

**Outcome (28 December 2026): passed.** 73 tests, same result in Debug and Release. Time per tick (50 ms
available, 20 ticks per second), with 2,000 units on a map of 512. Measured again on 29 December, on an idle PC:

| Scenario | Average | Worst |
|---|---|---|
| Everyone standing | 0.4 ms | 3 ms |
| Marching, 40 groups | 3 ms | 24 ms |
| Same, with the ground changing constantly | 6 ms | 15 ms |
| 40 groups, 3 rivers, constant dams and channels | 6 ms | 14 ms |
| Two working villages, 3 rivers | 2 ms | 10 ms |

- The first measurement showed peaks up to 69 ms because the PC was busy with other programs: the same code on an
  idle PC stays under 25 ms. Take timings with nothing else running.
- Verified on one PC only: the test on different computers comes with stage 6.
- Maps are provisional: fair starts and spirits come with stage 5.
- Whoever is flooded swims ashore. The rules on drowning come with stage 4.

Commands: `dotnet test` for the tests, `dotnet run -c Release --project tests/Spiritseers.Simulation.Bench` for
the timings. Automatic test of the game, from the `game` folder: Godot with `--path . -- --selftest folder`.

### 2. Village

- [x] Gathering, carrying, building, fields
- [x] Direct orders, building sites that call idle people, rally point of the houses
- [x] Births from food brought home, general and specialised stores
- [x] All values in `data/`, never in the code (the rule is in `CLAUDE.md`)
- [ ] Ramp and raft

One trip carries **1 unit**, so a price is simply the number of trips. Stone can be gathered, but has no use yet:
towers and walls will need it.

### 3. Spiritseer and spirits

- [ ] Village shrine, visits to the places, totems, Harmony, prayer
- [ ] Charges and 5 base spells
- [ ] Choice of visions, 24 effects, Rite of Rethinking
- [ ] Succession and Wanderers

### 4. Combat and fog

- [ ] Three military units, effects of terrain, tower
- [ ] Chant, conversion and contest between Priests
- [ ] Fog with its three options

### 5. Complete match

- [ ] Map generator with a checker, tested on 1,000 seeds
- [ ] Simple AI, able to expand and attack
- [ ] Victory and defeat
- [ ] Test: it is possible to win without taking visions

### 6. Network

- [ ] 1v1 between two PCs in lockstep
- [ ] Detection of desyncs
- [ ] A 30-minute match ends without a desync

### Later: localisation

- [ ] One file per language in `data/languages/` (`en.json`, `it.json`...), English as the reference; the code only
  knows the names of the texts
- [ ] Choice of language in the game, and a check for missing texts

Today all texts are in the `texts`, `resources` and `buildings` sections of `data/interface.json`.

### 7. Playtests

At least 10 matches, with different people. What to observe:

- how often each vision is taken, taught and bound
- whether anyone felt blocked, and why
- whether staying at the base and expanding are both winning strategies
- whether whoever takes the lead becomes unreachable
- whether players want another match

## Before starting

- [x] Install Godot, the **.NET** version (the standard one does not support C#)
- [x] Create the git repository
