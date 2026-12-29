---
name: check-wiki
description: Check that the Spiritseers wiki in docs/ is sound, with no broken links, orphan pages, contradictions, or statements the code no longer respects. Use it after editing any page, before a pull request that touches the wiki, and in full before every release.
---

# Checking the wiki

The rules of the wiki are in [docs/wiki.md](../../../docs/wiki.md).

## Always: the mechanical part

```
py .claude/skills/check-wiki/check.py
```

Outside Windows, `python3` instead of `py`. It checks links, index, shape and length of the pages, and format of the
log. It cannot tell whether what is written is true.

## After a change: the pages it touches

1. List what the branch changed: `git diff develop...HEAD --stat`, plus work not committed yet.
2. For each rule, name, command or number that changed, search all of `docs/`, `README.md`, `CONTRIBUTING.md` and
   `.claude/` for the old one, not only the page you expect.
3. If something was decided, check that `docs/log.md` says it, with its reason.

## Before a release: everything

Read every page, and look for:

- **Contradictions** between pages. One of the two is wrong: the log and the code usually say which.
- **Statements the code no longer respects**: types, files, options, the order of a tick, commands.
- **Numbers** that disagree with `data/`. A page may give the idea, but `data/` holds the value.
- **[P] rules** that the roadmap calls done but the code does not have, or the other way round.
- **Open points** already settled, and roadmap states that are out of date.

Fix what is certain. Ask the user about anything that is a choice about the game: never settle a contradiction between
two rules by picking one. At the end add a `check` entry to the log, only for a full check.
