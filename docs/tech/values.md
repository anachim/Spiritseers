# Values

Why no value is ever in the code, and where each one is.

The code holds the logic, `data/` holds every value. It serves balance, which changes without touching the code, and
mods, since the base game is itself a mod.

The full rule, with the list of the files and the steps to add a value, is in the
[game-values](../../.claude/skills/game-values/SKILL.md) skill. It is kept there only, so that there are never two
versions of it.

- A missing, unknown or duplicate value is an error at startup that names the file: there are no hidden defaults.
- `Rules.Fingerprint` is a digest of the values that change a match. Two computers must have the same one to play
  together. It is computed on the values, so spaces and line endings do not count.
- `interface.json` is not part of it: colours and keys may differ between players.
- The numbers in this wiki are starting values to explain a rule. **When they differ from `data/`, `data/` is right.**

**See also:** [Simulation](simulation.md), [Mods](architecture.md).
