# Simulation

How a match advances, and why it gives the same result on every computer. Code: `src/Spiritseers.Simulation`.

## Rules of the simulation

- Integers or fixed point only, never `float` or `double`.
- Randomness only from the generator seeded with the match.
- No dependence on clocks, frame rate or undefined iteration order.
- A periodic checksum of the state, to discover desyncs at once.
- All distances go through functions that know the borderless world.

## One tick

`Match.Step` always does the same things in the same order:

1. commands, in the order received
2. water
3. once a second, the digging and the check of the ground under the buildings
4. the village: sources grow back, people work, children are born
5. movement

Whoever changes this order changes every match and every replay.

## Main types

| Type | What it does |
|---|---|
| `Match` | Holds the whole state and advances it |
| `Command` | What a player asked for |
| `World` | The wrapping grid of heights, distances and the cost of a step |
| `Units` | Everyone alive, by column. The index is a unit's identity |
| `Labour`, `Worker` | Carry out the jobs: gather, carry, build, look after a house |
| `Village`, `Buildings`, `Sources` | Stock, buildings, and what can be gathered |
| `Digging` | The way a ramp cuts into a slope: where it goes, and how the ground follows the work |
| `Flags` | Where the people coming out of buildings go |
| `Rules` | Every value, read from `data/` |

People and lists are always processed in index order, and a building that is gone keeps its place in the list, so
indices never move.

## Checksum and replays

- `Match.Checksum` is a digest of the whole state. **Any new state must be added to it**, or a desync there would go
  unnoticed.
- `Replay` stores the setup and the commands, with a checksum every second. Playing it again stops at the first one
  that differs.
- A replay carries the fingerprint of the values: with different data files it is refused.
- When the format of a replay or of a command changes, the version in `Replay` goes up.

**See also:** [Values](values.md), [Testing](testing.md), [Architecture](architecture.md).
