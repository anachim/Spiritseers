# Log

Decisions, closed stages and checks of the wiki, oldest first. The format is in [wiki.md](wiki.md).

## [2026-12-28] decision | Godot with C#, and a separate simulation

No royalties, and the simulation does not depend on the engine: if the experiment had failed, it could have been
repeated in Unity without rewriting the rules. See [architecture](tech/architecture.md).

## [2026-12-28] stage | Stage 0 closed

The experiment confirmed Godot and the borderless planet. See [roadmap](project/roadmap.md).

## [2026-12-28] decision | Water is an amount per cell

Pools, rivers, lakes and waterfalls come from one rule. It uses integers only, so it can live in the simulation. See
[terrain](tech/terrain.md).

## [2026-12-28] stage | Stage 1 closed

Deterministic simulation, connected to Godot.

## [2026-12-29] decision | No value in the code

All the numbers of the village had been written in the code, although data files were planned. Now a test fails when an
unknown constant appears. See [values](tech/values.md).

## [2026-12-29] decision | The repository is in English

Code, data, texts, documents and commits.

## [2026-12-29] check | The peaks of a tick came from a busy PC

The first timings reached 69 ms. The same code, measured again on an idle PC, stays under 25 ms, so no work on
performance is needed before stage 6. See [testing](tech/testing.md).

## [2026-12-29] decision | PC only

An RTS is hard to play well with a controller. See [architecture](tech/architecture.md).

## [2026-12-29] decision | MIT licence

The simplest one. For now the game is made for fun: publishing it comes later, if it is liked.

## [2026-12-29] decision | Branches and issues

`develop` receives squashed `feature/` branches, `main` receives only releases, and an urgent fix is released from its own
branch without ever being merged. See [CONTRIBUTING.md](../CONTRIBUTING.md).

## [2026-12-29] decision | The documentation becomes a wiki

The design and the plan were two long documents. Small pages with an index let whoever works read only what is needed.
See [how this wiki works](wiki.md).

## [2026-12-29] decision | The repository is public

On [GitHub](https://github.com/anachim/Spiritseers), with `develop` and `main` protected: pull requests only, squash into
`develop` and merge commits into `main`. Work to do lives in the issues.

## [2026-12-29] decision | Skills and agents for the checks

The checks done by hand become skills, and two agents look at finished work without knowing the opinion of whoever did
it. See [skills and agents](tech/assistants.md).

## [2026-12-29] decision | Flags that buildings choose

Each house had its own hidden destination, so moving the work of ten houses took ten orders. Now many houses share a
flag, and soldiers will use them too. The wiki said "No banners", which was a wrong summary: banners in the style of
Kainga were only not useful at that moment. See [control](game/control.md).

## [2026-12-30] decision | A ramp is dug, not built

It cuts a way into the mountain and never works as a bridge, so the raft keeps its purpose. It is placed like any other
building, with one click. See [world](game/world.md).
