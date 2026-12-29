# Terrain, water and routes

How the code handles ground that changes, water that flows, and people who must find their way. The rules are in [world](../game/world.md).

## Ground

- Heights are integers in decimetres and the sea is at zero. The world wraps: distances always go through `World`.
- A diagonal step needs both ways around the corner to be free, or people would cut through cliffs.
- Every change of ground or ford ends up in `World.Changes`, which movement reads to update only what is affected.

## Water

- `Water` keeps an amount per cell, in millimetres, which flows towards lower neighbours. Pools, rivers, high lakes and
  waterfalls all come from this one rule.
- Only active cells are computed: still water costs nothing.
- The sea is separate: it neither rises nor empties. Land raised from the sea is land for good.

## Routes

- `RegionMap` divides the world into chunks, and each chunk into areas that can be crossed on foot. It answers "can I
  get there" quickly and rebuilds only the chunks that changed.
- Groups use `PathFinder`: first over the regions, then a `FlowField` inside the chosen corridor, shared by the group.
- One person alone, such as a worker, uses `LocalPath`, for short trips.
- Routes are worked out a few per tick, so many orders together do not stop the game.
- A goal out of reach becomes the nearest place that can be reached, and is tried again if the ground changes.

**See also:** [World](../game/world.md), [Simulation](simulation.md).
