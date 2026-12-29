---
name: game-values
description: Fixed rule of Spiritseers about constants and balance. Read it BEFORE adding or changing any value (costs, times, speeds, damage, ranges, amounts, limits, chances, starting stock, map generation, camera, colours, keys, texts) and before creating buildings, units, resources, spells or visions.
---

# Logic in the code, values in the data files

The code holds logic only. **Every value lives in the JSON files in `data/`**: balance, constants, thresholds,
technical limits, camera, colours, keys and texts. Never write a number in the code "for now".

| File | What it holds | Read by |
|---|---|---|
| `buildings.json`, `sources.json`, `village.json`, `movement.json`, `water.json`, `map.json`, `engine.json` | The simulation | `Rules` in `src/Spiritseers.Simulation/Rules.cs` |
| `interface.json` | Camera, colours, keys, texts | `Look` in `game/Look.cs` |

Anything that changes a match belongs to the first group. Those files are part of the fingerprint that must be
the same on every computer; `interface.json` is not.

## What may stay in the code

Only definitions that are not choices: unit conversions (1 cell = 1024 units, 20 ticks per second), geometry
(a diagonal costs 1.4 sides), file format versions, limits of memory and data types. Everything else goes to
`data/`, and **when in doubt it goes to `data/`**.

## Adding a value

1. Add it to the right file, with a name that says its unit: `buildSeconds`, `bodyMillimetres`, `uphillSpeedPercent`.
2. Add a `required` property to the matching class. No default in the code: it would be a hidden second copy.
3. For the simulation, add its limits to `Rules.Check`: only what would break the game, not what would be unbalanced.
4. The simulation uses integers only, never `float` or `double`. Files give times in seconds; the class turns them
   into ticks in one place.
5. Add it to the frozen copy in `tests/Spiritseers.Simulation.Tests/data` as well.

New content is described by data. The code asks **what a thing can do** (`RaisesChildren`, `Stores`, `Digs`), never its id.

## Before calling it done

- Look for literal numbers and `const` in the code just written, and ask of each one whether it is a value.
- `RulesTests` fails when an unknown constant appears, but it cannot see a number written inside an expression.
- Tests use their own frozen copy of the data, so changing the balance never breaks them.

## Language

Texts shown to the player are values too: never in the code. They are in `interface.json` for now, and will move to one
file per language in `data/languages/`.

Everything in the repository is in English: code, comments, file names, data, texts, test names and commits.
