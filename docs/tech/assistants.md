# Skills and agents

What AI assistants find ready in `.claude/`, and when each one is used. A skill is a procedure to follow; an agent is a
fresh pair of eyes that did not do the work.

| Name | Kind | When |
|---|---|---|
| `game-values` | Skill | Before adding or changing a value, or creating new content |
| `run-game` | Skill | To see a change in the real game, and before a pull request that touches it |
| `check-wiki` | Skill | After editing the wiki, and in full before a release |
| `qa` | Agent | When a change to the game is finished, before its pull request |
| `simulation-reviewer` | Agent | Before a pull request that touches `src/Spiritseers.Simulation` |

- Both agents only report. They get the request or the branch, **never the opinion of whoever did the work**, and they
  try things in a throwaway copy.
- Small changes, such as documents or a single value, do not need an agent.
- The scripts of the skills also work by hand: see [testing](testing.md).
- A new skill or agent is tried on a real case before it is merged, and is added to this table.

**See also:** [Testing](testing.md), [Simulation](simulation.md), [How this wiki works](../wiki.md).
