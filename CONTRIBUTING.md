# Working on Spiritseers

These rules are for everyone who works on the project, people and AI assistants alike.

## Branches

| Branch | What it holds | Starts from | Goes into |
|---|---|---|---|
| `develop` | Daily work. It can be unstable, but it builds and the tests pass | - | `main`, at a release |
| `main` | Stable, playable versions only | `develop` | - |
| `feature/<name>` | One long or risky piece of work, such as `feature/ramp` | `develop` | `develop` |
| `fix/<name>` | An urgent fix to a released version | `main` | `main` and `develop` |

- Everything starts from `develop`, the default branch. Small changes can be committed there directly.
- Nobody commits directly to `main`: it only receives releases and urgent fixes.
- `main` is created from `develop` at the first stable release. Until then it does not exist.
- Feature branches are squashed into `develop` (`git merge --squash`): one feature, one commit. Then the branch is
  deleted.
- Fixes are squashed into `main`, then `main` is merged into `develop`, so the fix is in both.
- Between `develop` and `main`, in both directions, always a merge commit (`git merge --no-ff`), never a squash.
  Otherwise the two branches lose their common history and every later release brings false conflicts.
- The history of `develop` and `main` is never rewritten once it has been shared.

## Releases

A release is made when a stage of [docs/prototype.md](docs/prototype.md) is closed, or when a version is worth
playing.

1. On `develop`, all the tests pass and the automatic test of the game succeeds.
2. Merge `develop` into `main` with `git merge --no-ff`.
3. Tag the commit on `main`. During the prototype the version is `v0.<stage>.<fix>`: closing stage 2 gives `v0.2.0`,
   an urgent fix to it gives `v0.2.1`.

## Commits

- In English, with a title that says what changes ("Add the ramp"), and the reason in the body when it is not obvious.
- One commit, one topic.
- `dotnet test` passes before every commit that touches code or data.
- No passwords, keys or personal data. Use the anonymous address that GitHub gives you as the commit email.

## Code

- Logic in the code, values in `data/`: see the [game-values](.claude/skills/game-values/SKILL.md) rule.
- Everything in the repository is written in English.

## Licence

The project is under the [MIT licence](LICENSE), and so is every contribution.
