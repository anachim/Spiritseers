# Working on Spiritseers

These rules are for everyone who works on the project, people and AI assistants alike.

## Branches

| Branch | What it holds | Starts from | Goes into |
|---|---|---|---|
| `develop` | Finished pieces of work. It can be unstable, but it builds and the tests pass | - | `main`, at a release |
| `main` | Stable versions only | `develop` | - |
| `feature/<issue>-<name>` | A change with an issue, such as `feature/12-ramp` for issue #12 | `develop` | `develop` |
| `feature/<name>` | A change without an issue, such as `feature/typos-in-design` | `develop` | `develop` |
| `fix/v<version>` | Urgent fixes to a released version, such as `fix/v0.2` | `main` | Nothing |

- `develop`, the default branch, is reached only by pull requests from `feature/` branches, **squashed**: one branch,
  one commit. Then the branch is deleted.
- `main` is reached only by pull requests from `develop`, with a **merge commit**, never a squash. It never goes back
  into `develop`. It is created from `develop` at the first stable release; until then it does not exist.
- An urgent fix is quick and minimal, and is released from its own branch, which is never merged anywhere. The proper
  solution is written separately, on a `feature/` branch, with care and with a test that reproduces the problem.
- A `fix/` branch stays until the next version reaches `main`, then it is deleted: the tags keep its commits.
- The history of `develop` and `main` is never rewritten once it has been shared.

## Issues

A change needs a GitHub issue, opened before its branch, when **at least one** of these is true:

1. It changes the game: it adds or modifies a rule, a building, a unit, a spell or a command.
2. Something has to be decided before starting, and the decision must be written down.
3. It does not fit in one working session.
4. It is a bug in a released version: the issue links the quick fix to the proper solution.

In short: if you have to explain what to do before doing it, open an issue. Adjusting a value, fixing typos, updating
documents and tidying the code do not need one. If a change turns out to be bigger than expected, open the issue then
and mention it in the pull request.

## Releases

A release is made when a stage of [the roadmap](docs/project/roadmap.md) is closed, or when a version is worth
playing.

1. The wiki has been checked, as described in [docs/wiki.md](docs/wiki.md).
2. Every problem patched on a `fix/` branch has its proper solution on `develop`, or no longer exists there: otherwise
   the bug comes back.
3. On `develop`, all the tests pass and the automatic test of the game succeeds.
4. Open a pull request from `develop` to `main` and merge it with a merge commit.
5. Tag the commit on `main`. During the prototype the version is `v0.<stage>.<fix>`: closing stage 2 gives `v0.2.0`.
6. Delete the `fix/` branches of the previous version.

An urgent fix to `v0.2.0` is tagged `v0.2.1` on `fix/v0.2`, after the same tests. The latest version is therefore the
highest tag, not always the tip of `main`.

## Commits

- In English, with a title that says what changes ("Add the ramp"), and the reason in the body when it is not obvious.
- One commit, one topic.
- The pull request that completes an issue, and its squashed commit, end with `Closes #12`: GitHub closes the issue
  when they reach `develop`. A quick fix on a `fix/` branch writes `Refs #12` instead, because the proper solution is
  still to come.
- `dotnet test` passes before every commit that touches code or data.
- No passwords, keys or personal data. The repository is public and so is the email of each commit: to keep yours
  private, use the anonymous address that GitHub gives you.

## Code

- Logic in the code, values in `data/`: see the [game-values](.claude/skills/game-values/SKILL.md) rule.
- Everything in the repository is written in English.
- A change updates the [wiki](docs/index.md) in the same branch.

## Licence

The project is under the [MIT licence](LICENSE), and so is every contribution.
