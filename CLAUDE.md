# Spiritseers: Rise of the Tribes

## Fixed rules

- **Logic and values are kept apart.** The code holds logic only. Every value (constants, balance, times,
  thresholds, limits, colours, keys, texts) lives in the configuration files in `data/`. Never write a number in
  the code "for now". Before adding or changing a value, or creating buildings, units, resources, spells or
  visions, use the `game-values` skill.
- **Everything is written in English**: code, comments, file names, configuration, in-game texts, commits.
  Documents, skills and agents too. Only the conversation with the user stays in Italian.
- **Branches, releases and commits follow `CONTRIBUTING.md`.** Never commit directly to `develop` or `main`: every
  change goes through a `feature/` branch and a pull request. Read it before creating a branch, committing, merging or
  releasing.

## Documents

- `CONTRIBUTING.md`: branches, releases and commits.
- `docs/design.md`: the rules of the game.
- `docs/prototype.md`: the plan and the state of the work.
