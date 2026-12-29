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

- **dig a ramp** up a slope (1-2 minutes with 5 workers), as explained below
- **build a raft**, slow, for the Spiritseer and a few companions
- farm simple fields, build palisades and towers, train the three military units

Balance test: **a player without visions must still be able to win**, with more effort.

## Ramp [P]

A way cut into a mountain, towards the top. **It is not a bridge**: it only takes ground away, and never crosses a gap
or deep water.

- It is chosen among the buildings and placed with one click on the slope, or just in front of it. It turns by itself
  towards the climb, and the preview shows the whole way.
- It is refused where people could walk up already, where nobody can get to its foot, where it would come out over a
  drop, under or beside a building, and when it would be too long.
- It costs only work, so that whoever is shut in without trees can still get out. [?]
- A site calls idle people like any other. They go up as they dig, and the ground opens row by row.
- While it is being dug, earth put back on the way is taken away again. If the way is broken, by a hole or by water,
  the site disappears and another one can be started.
- Once finished it is only ground: everyone can walk on it, enemies too, and nobody owns it. Stopped halfway, what was
  dug stays.

## Rites

**Rite of summoning. [?]** At the shrine, with a lot of mana, a spirit is called without reaching it. It is the
last resort when the enemy guards the places with troops.

**See also:** [Terrain, water and routes in the code](../tech/terrain.md), [Camera](camera.md), [Map generation](map-generation.md).
