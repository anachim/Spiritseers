# The world

The borderless planet, its ground and water, and why nobody is ever blocked.

## Shape [P]

A single planet **without borders**: leaving from the east means coming back from the west, and the same from
north to south.

In the simulation it is a flat grid with its sides joined. The planet is a visual effect: the part of the world
around the focused point is drawn and bent into a sphere. Towards the edge of the disc shapes look slightly
distorted.

## Terrain [P]

A height map with **integer** values, about one metre per cell.

| Slope | Movement | Building |
|---|---|---|
| **Gentle** | Normal | Yes |
| **Medium** | Slow uphill | Only with terraces |
| **Steep** | Impossible on foot | No |

- The sea has a fixed level and never runs out. All other water is an **amount per cell** that flows downwards: a
  pit floods **only if it is connected to water**, and it fills from the bottom.
- Water runs faster the greater the drop and the depth. For 30 metres of channel: about 20 seconds at half a
  metre deep, 6 at three metres, 5 at six metres. A person takes 7 or 8.
- **Springs** in the mountains create rivers, high lakes and waterfalls, without separate rules.
- The ground soaks up only thin films of water, and slowly: a river loses about 10% along its descent.
- A dam holds back water, which builds up and then spills over at the lowest point.
- Up to about 40 cm of water can be **forded**; beyond that there is no crossing on foot.
- When the ground under a building changes, small variations have no effect, medium ones damage it, large ones
  bring it down.
- Units slide down slopes that are too steep.
- No caves or overhangs. Bridges are special objects.

## Never blocked [P]

Everyone, from the first minute, can:

- **dig a ramp** in any slope (1-2 minutes with 5 workers)
- **build a raft**, slow, for the Spiritseer and a few companions
- farm simple fields, build palisades and towers, train the three military units

Balance test: **a player without visions must still be able to win**, with more effort.

**Rite of summoning. [?]** At the shrine, with a lot of mana, a spirit is called without reaching it. It is the
last resort when the enemy guards the places with troops.

**See also:** [Terrain, water and routes in the code](../tech/terrain.md), [Camera](camera.md), [Map generation](map-generation.md).
