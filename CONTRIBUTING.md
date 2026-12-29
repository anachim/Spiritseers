# Working on Spiritseers

These rules are for everyone who works on the project, people and AI assistants alike.

## Branches

| Branch | What it holds | Starts from | Goes into |
|---|---|---|---|
| `develop` | Finished pieces of work. It can be unstable, but it builds and the tests pass | - | `main`, at a release |
| `main` | Stable versions, and only merges from `develop` | `develop` | - |
| `feature/<issue>-<name>` | The work of one GitHub issue, such as `feature/12-ramp` for issue #12 | `develop` | `develop` |
| `chore/<name>` | A small change without an issue, such as `chore/typos-in-design` | `develop` | `develop` |
| `fix/v<version>` | Urgent fixes to a released version, such as `fix/v0.2` | The tag of that version | Nothing |

- Everything starts from `develop`, the default branch, but nobody commits to it directly: every change, even the
  smallest, goes through a branch.
- Every feature has a GitHub issue, opened before its branch. Small changes do not need one and use `chore/`.
- `main` only receives releases from `develop`: no direct commits and no fixes.
- `main` is created from `develop` at the first stable release. Until then it does not exist.
- `feature/` and `chore/` branches are squashed into `develop` (`git merge --squash`): one branch, one commit. Then the
  branch is deleted.
- An urgent fix is quick and minimal, and is released from its own branch, which is never merged anywhere. The proper
  solution is written separately on `develop`, with care and with a test that reproduces the problem.
- A `fix/` branch stays until the next version reaches `main`, then it is deleted: the tags keep its commits.
- `develop` goes into `main` with a merge commit (`git merge --no-ff`), never a squash, and `main` never goes back into
  `develop`.
- The history of `develop` and `main` is never rewritten once it has been shared.

## Releases

A release is made when a stage of [docs/prototype.md](docs/prototype.md) is closed, or when a version is worth
playing.

1. Every problem patched on a `fix/` branch has its proper solution on `develop`, or no longer exists there: otherwise
   the bug comes back.
2. On `develop`, all the tests pass and the automatic test of the game succeeds.
3. Merge `develop` into `main` with `git merge --no-ff`.
4. Tag the commit on `main`. During the prototype the version is `v0.<stage>.<fix>`: closing stage 2 gives `v0.2.0`.
5. Delete the `fix/` branches of the previous version.

An urgent fix to `v0.2.0` is tagged `v0.2.1` on `fix/v0.2`, after the same tests. The latest version is therefore the
highest tag, not always the tip of `main`.

## Commits

- In English, with a title that says what changes ("Add the ramp"), and the reason in the body when it is not obvious.
- One commit, one topic.
- The commit that completes an issue ends its body with `Closes #12`: GitHub closes the issue when the commit reaches
  `develop`. A quick fix on a `fix/` branch writes `Refs #12` instead, because the proper solution is still to come.
- `dotnet test` passes before every commit that touches code or data.
- No passwords, keys or personal data. Use the anonymous address that GitHub gives you as the commit email.

## Code

- Logic in the code, values in `data/`: see the [game-values](.claude/skills/game-values/SKILL.md) rule.
- Everything in the repository is written in English.

## Licence

The project is under the [MIT licence](LICENSE), and so is every contribution.
