# Testing

How to check that the game works, and how fast it is.

## Commands

| What | Command |
|---|---|
| Tests of the simulation | `dotnet test` |
| Timings | `dotnet run -c Release --project tests/Spiritseers.Simulation.Bench` |
| Automatic test of the game | `bash .claude/skills/run-game/selftest.sh folder` |
| Links and shape of the wiki | `py .claude/skills/check-wiki/check.py` (`python3` outside Windows) |

The automatic test builds the game, plays it with simulated input, prints `ok` or `FAIL` for each check, saves
screenshots in the folder, and ends with an error code if something failed. It needs Godot in the home folder, or its
path in the `GODOT` variable.

## What the tests cover

| File | What it protects |
|---|---|
| `DeterminismTests` | Same result everywhere, checksums, replays, no forbidden types in the simulation |
| `RulesTests` | Valid data files, clear errors, no values hidden in the code |
| `WorldTests`, `WaterTests` | Borderless world, slopes, flowing water |
| `PathTests`, `MovementTests` | Routes, groups, ground that changes |
| `RampTests` | Where a ramp can be dug, and that it opens a way |
| `VillageTests` | Jobs, building, births, flags, stocks that always balance, and the same result everywhere for a village |

Tests use their own frozen copy of the data, in `tests/Spiritseers.Simulation.Tests/data`: changing the balance never
breaks them.

## Timings

With 2,000 units on a map of 512, on an RTX 4060 Laptop, 29 December 2026. A tick has 50 ms, 20 ticks per second.

| Scenario | Average | Worst |
|---|---|---|
| Everyone standing | 0.4 ms | 3 ms |
| Marching, 40 groups | 3 ms | 24 ms |
| Same, with the ground changing constantly | 6 ms | 15 ms |
| 40 groups, 3 rivers, constant dams and channels | 6 ms | 14 ms |
| Two working villages, 3 rivers | 2 ms | 10 ms |

- The first measurement showed peaks up to 69 ms because the PC was busy with other programs: the same code on an
  idle PC stays under 25 ms. Take timings with nothing else running.

**See also:** [Simulation](simulation.md), [Roadmap](../project/roadmap.md).
