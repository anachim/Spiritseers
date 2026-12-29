# How this wiki works

The wiki is the shared memory of the project, for people and AI assistants. It follows the
[LLM wiki](https://gist.github.com/karpathy/442a6bf555914893e9891c11519de94f) idea: small linked pages, kept up to date
by the assistant while working, instead of long documents read from start to end. The sources are the decisions of the
team and the code.

## Rules

- **One fact, one place.** Everywhere else there is a link. If two pages disagree, one of them is wrong: fix it.
- **One page, one topic**, short enough to be read whole. Past about 120 lines, consider splitting it.
- Every page starts with a title and one sentence that says what it answers, and ends with **See also**.
- Every page is listed in [index.md](index.md).
- Pages say **how things are now**. How we got there goes in the [log](log.md), and is not repeated in the pages.
- Rules of the game keep their marks: [P], [G], [?].
- What the code already says clearly is not copied here. The wiki explains the why and how the parts fit together.
- Only what was decided or verified. A proposal goes in [open points](project/open-points.md), marked as such.

## What to do when

**Answering a question or starting a task.** Read `index.md`, then only the pages it points to. If the answer took
real work to find, add it to the right page.

**Something is decided or changes.** In the same branch as the change:

1. update every page it touches, not only the main one
2. update `index.md` if a page was added, removed or renamed
3. add a line to `log.md` if it is a decision, with its reason

**Checking the wiki**, before every release. Look for contradictions between pages, statements the code no longer
respects, broken links, pages missing from the index, and open points already settled. The `check-wiki` skill does the
mechanical part with a script.

## Log entries

Newest at the bottom, never rewritten: a decision that is overturned gets a new entry. Each one starts with
`## [YYYY-MM-DD] kind | Title`, where the kind is `decision`, `stage` or `check`. The latest are listed by
`grep "^## \[" docs/log.md | tail`.
