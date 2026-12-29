# Spiritseers: Rise of the Tribes

Design document. Last updated: 29 December 2026.

An RTS where every tribe is led by a **Spiritseer**, who joins the shaman of *Populous: The Beginning* and
the thinker of *Kainga*. They meet the spirits, receive visions from them, and decide whether to **teach** each
vision to the tribe (technology) or **bind** it to themselves (spell).

**How to read this document**

- **[P]** is part of the prototype. **[G]** comes with the full game.
- **[?]** is a choice never explicitly confirmed: it holds until we change it.
- All **numbers** are starting values to try out, not decisions. The real ones live in `data/`.

## 1. Principles

When a new rule is in doubt, it is checked against these five points.

1. **Slow down yes, block never.** Barriers, wrong choices and partial defeats cost time and resources, never
   the chance to play.
2. **The luck of the seed does not decide the match.** Everything needed is guaranteed to everyone.
3. **The Spiritseer is in one place only.** Exploring means not defending, fighting means not meditating.
4. **Simple base, variety from the spirits.** Complexity arrives a little at a time.
5. **One rule for many cases.** If a mechanic needs exceptions, it must be simplified.

## 2. The Spiritseer [P]

- There is one per tribe, controlled directly.
- They visit sacred places, meditate at the village shrine, choose visions and cast spells.
- They are fragile: they stand still while casting.

### Succession

- Death starts a wait of 30 seconds, growing with each death up to 90.
- The player chooses **in which house** the successor awakens. There is no fixed point, so spawn killing does
  not exist.
- The successor inherits Harmony, branches and choices: they belong to the tribe.
- Death costs a little Harmony and the visions not yet chosen. [?]
- Without a Spiritseer, Harmony cannot be seen, and there is no meditation or spell casting. During that time
  **no levels are lost**.

## 3. Spirits and visions

### Patron [P]

Chosen in the lobby, it is the tribe's first spirit. There are no peoples with bonuses of their own: what sets
tribes apart is their patron and the spirits they meet. Several players may have the same patron.

Near the start there is a small feature linked to the patron (a rise for the Bear, a spring for the Otter). No
first-level vision may require a particular terrain.

### One spirit, many places [P]

The spirit is one, and sacred places are doors to it. **Places are visited, not lived in:** a tribe can play
with a single base.

1. The Spiritseer meditates at the place **only once**, for about 30 seconds.
2. The spirit's branch opens forever, and the spirit appears in the **village shrine**.
3. Meditation, prayers, offerings, visions and rites all happen there, for every spirit.

The village shrine exists from the start with the patron and can be rebuilt if destroyed.

**Totem.** After the visit the tribe's totem stays at the place, and speeds up Harmony and mana. It needs no
buildings, workers or supplies. An enemy replaces it by bringing their own Spiritseer there. Whoever loses it
loses **only the bonus**: branch, visions and Harmony stay.

Everyone can visit the same place and open the branch, but the totem belongs to one tribe at a time. A second
place of the same spirit **does not give a second branch**, only another totem.

| Totems | Speed |
|---|---|
| 0 | 100% |
| 1 | 150% |
| 2 | 175% |
| 3 | 185% |

Harmony counts the totems of the same spirit, mana counts all of them.

Staying at the base and expanding are **two valid strategies**: the first is slower but safe and reaches the
same visions, the second is faster but exposes the Spiritseer.

### Harmony [P]

It works the same way for every spirit.

- **It rises** with the Spiritseer's meditation, and with prayers and offerings at the village shrine.
- **It falls** if that spirit's spells are abused, if the Spiritseer dies, or if the village shrine is damaged.
- **It has a maximum**: more totems get there sooner, not higher.
- There is always a **warning** before a level is lost.

When a level is lost:

- the spells of that level are locked
- what is already built keeps working, but no more of it can be built
- climbing back returns **the same choices**, without choosing again

### Visions

Each level of Harmony offers **3 visions, one per category** (economy, war, movement). One is taken, and its
face is chosen. **Each vision appears only once.**

| | Levels | Visions per spirit | Taken | Effects per spirit |
|---|---|---|---|---|
| **[P]** | 2 | 6 | 2 | 12 |
| **[G]** | 3 | 9 | 3 | 18 |

- Which vision appears at which level changes every match. The order is **the same for everyone**.
- The offers of later levels can be seen in advance. [?]
- Before confirming, both faces are shown with their exact effects.

### The two faces

| | Taught | Bound |
|---|---|---|
| **Becomes** | Technology | Spell |
| **Effect** | Constant, for the whole tribe | Strong and immediate, where the Spiritseer is |
| **Can be changed** | No, it is final | Yes, with the Rite of Rethinking |

**Rite of Rethinking.** At the shrine the Spiritseer releases a bound spell and chooses again among the visions
of that level, even changing face. It is an exchange, never an addition. It costs mana and a little Harmony,
more each time. Effects already cast remain.

Balance rule: if one face of a vision is always better than the other, the vision must be changed.

### Bear (earth) [P]

| Vision | Category | Taught | Bound |
|---|---|---|---|
| **Terraces** | Economy | Farm on slopes | Level an area at once |
| **Quarry** | Economy | More stone per worker | Bring new rock to the surface |
| **Bulwark** | War | Stone walls | Instant rock wall |
| **Landslide** | War | Boulders to roll downhill | Earthquake |
| **Pass** | Movement | Fast roads, quicker ramps | Raise or lower the ground |
| **Bridge** | Movement | Stone bridges | A strip of land rising from the sea |

### Otter (water) [P]

| Vision | Category | Taught | Bound |
|---|---|---|---|
| **Rain** | Economy | Irrigated fields | Rain on the crops |
| **Spring** | Economy | Wells, more populous villages | Make a pond well up |
| **Flood** | War | Flooded moats | Temporary flood |
| **Mist** | War | Ambushes | A bank of fog that hides troops |
| **Current** | Movement | Boats | Temporary ford |
| **Mud** | Movement | Boardwalks, no slowdowns | A mire that stops enemies |

### Other spirits [G]

| Spirit | Theme | Possible spells |
|---|---|---|
| **Falcon** | Wind | Tornado, lightning |
| **Salamander** | Fire | Volcano, rain of fire |
| **Owl** | Deceit | Hypnosis, invisibility |

**Manifestation of the patron.** At the peak of Harmony the spirit is summoned for a short time in giant form. A
single charge, very slow to fill.

## 4. Spells [P]

### Charges

Mana fills spells on its own, each with a maximum number of charges. There is no pool of mana to hoard. The
player can pause a spell to charge the others first.

### Base spells

Everyone has them from the start. They are weak, do not improve with Harmony, do not change terrain or water,
and are never lost.

| Spell | Effect | Charges |
|---|---|---|
| **Swarm** | Scatters enemies, little damage, interrupts Priests | 4 |
| **Gust** | Short-range hit that wounds and throws back | 4 |
| **Eye** | Briefly reveals an area in the fog | 2 |
| **Vigour** | Allied units are faster for a while; wakes whoever is listening to a Priest | 2 |
| **Call** | Instantly converts a small group of Wanderers | 2 |

With 4 bound visions this makes **9 spells**, on keys 1 to 9.

### Common rules

- A short visible warning before the effect.
- Spells also hit one's own units.
- *Populous* is an inspiration for game ideas only: distinctive names, icons, sounds and graphics are original.

## 5. Economy and population

### Resources [P]

| Resource | Where from | Use |
|---|---|---|
| **Food** | Fields, gathering | New people, training, offerings |
| **Wood** | Trees | Houses, rafts, palisades |
| **Stone** | Rocks | Advanced buildings, defences |
| **Mana** | Everyone, much more from those who pray; totems | Spells and rites |

- Food, wood and stone are guaranteed near every start and never run out completely: trees grow back, an
  exhausted quarry yields slowly.
- They are physically carried to the nearest store. Any number of stores can be built, and the stock is shared.
  The **depot** takes everything; **granary**, **woodshed** and **stoneyard** take one resource each, at half the
  price, to be placed beside where it is gathered.

### Spirit materials [G]

Opening a spirit's branch brings a deposit to the surface **near the village**. It is a physical place, to be
defended. These are the first addition after the prototype.

| Spirit | Raw material | Recipe | Material |
|---|---|---|---|
| **Bear** | Iron | Iron + wood | Metal |
| **Otter** | Clay | Clay + wood | Ceramic |
| **Falcon** | Wool | Wool + food | Cloth |
| **Salamander** | Sulphur | Sulphur + wood | Gunpowder |
| **Owl** | To be defined | | |

Two different materials unlock a special unit or building:

| Combination | Unlocks |
|---|---|
| Metal + gunpowder | Cannons |
| Ceramic + gunpowder | Grenades |
| Cloth + gunpowder | Rockets |
| Metal + ceramic | Crucible steel armour |

Limit: **one processing step only**. Combinations consume materials without creating further resources. Materials
are for better versions, never for the essentials.

### Population [P]

- **Food is spent only for a purpose**, never by itself over time. There is no hunger.
- One person looks after each house: they take one food from a store, bring it home, and after 20 seconds a new
  person is born, if there is room. If nobody was sent, the house calls someone idle.
- Everyone either **works, fights or prays**. This is the central economic choice.
- Warriors, Slingers and Priests come from a villager who trains.
- The normal limits are houses and food. There is a high technical maximum, adjustable in the lobby.

### Starting sets [G] [?]

Same value in points, spread differently. They change the opening, not the rules. In the prototype everyone
starts with 5 workers.

| Set | Content |
|---|---|
| **Settlers** | 5 workers |
| **Raiders** | 3 workers, 2 warriors |
| **Nomads** | 3 workers, 1 scout, a raft ready |
| **Devout** | 4 workers, a few charges ready |

### Wanderers [P]

Small neutral groups without a tribe. The Call converts them at once, a Priest one at a time. The same number
near every start, plus some contested ones; a few more arrive during the match. They count towards the
population.

## 6. Control [P]

- **No banners.**
- **No priorities or percentages.** We tried them and dropped them: orders are given to people.
- Whoever has no job is **idle** and stays put. A counter shows the idle people and selects them all.
- Sent to a resource or a field, a person **works there until told otherwise**. If the tree runs out, they move
  to the one beside it. Later, prayer at the shrine will work the same way.
- A building site calls up to 3 **idle** people nearby. If wood is missing, the builders cut what is needed and
  no more. Whoever already has a job is never moved.
- Every house has a **rally point**: newborns go there, and start working if there is a resource or a field.
- Military units move only when ordered. They defend themselves, but do not chase far.
- Commands: move, attack, attack-move, hold position, retreat.

## 7. Combat [P]

| Unit | Beats | Loses to |
|---|---|---|
| **Warrior** | Slinger, once in reach; buildings | Priest |
| **Slinger** | Priest, from afar | Warrior |
| **Priest** (working name) | Warrior | Slinger |

Workers defend themselves, but are weak.

### Terrain

- From above, shots go farther and hit harder.
- Uphill, advancing and fighting are worse.
- Whoever is thrown off a slope gets hurt, whoever ends up in deep water drowns.

### The Priest

- **Chants** while standing still. All enemies in range sit down after about 2 seconds.
- They are converted **one at a time**, about one every 3 seconds, starting from the closest.
- Whoever is hit while listening wakes up.
- **Damage does not interrupt the chant.** Death, pushes, Swarm, a collapsing tower and moving do. Whoever is not
  yet converted stands up again.
- Allied Priests: each converts on their own, so three are three times as fast.
- Enemy Priests: each keeps one busy, and the two who are busy do not convert.
- Immune to the chant: Priests and Spiritseers.
- The Slinger's range exceeds that of a chant on the ground. 4 Slingers bring down a Priest in about 6 seconds.
- Converts may exceed the places in the houses, but they stop births.
- Praying at the shrine, a Priest is worth more than a common villager.

### Tower

A base building. It holds one unit: +50% range for a Priest, longer shots for a Slinger. It protects from melee
as long as it stands, and makes hits from afar harder.

## 8. The world

### Shape [P]

A single planet **without borders**: leaving from the east means coming back from the west, and the same from
north to south.

In the simulation it is a flat grid with its sides joined. The planet is a visual effect: the part of the world
around the focused point is drawn and bent into a sphere. Towards the edge of the disc shapes look slightly
distorted.

### Camera [P]

Zoom also decides tilt and curvature.

| Zoom | View |
|---|---|
| **Near** | About 30°, barely curved horizon |
| **Middle** | About 50°, the normal game view |
| **Far** | The whole planet, turned by dragging it |

Free horizontal rotation, with a key to go back to north. A minimap for the hidden side. No pure side view.

### Terrain [P]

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

### Never blocked [P]

Everyone, from the first minute, can:

- **dig a ramp** in any slope (1-2 minutes with 5 workers)
- **build a raft**, slow, for the Spiritseer and a few companions
- farm simple fields, build palisades and towers, train the three military units

Balance test: **a player without visions must still be able to win**, with more effort.

**Rite of summoning. [?]** At the shrine, with a lot of mana, a spirit is called without reaching it. It is the
last resort when the enemy guards the places with troops.

### Sacred places [P]

- The area around them cannot be reshaped or built on. It holds only the totem.
- The Spiritseer senses the direction and strength of the spirits through the fog.
- From each place 2-3 **spirit paths** lead out, visible to whoever has discovered them.
- **[G]** If all paths are walled off, after a warning the spirit reopens one. Only if walling proves too
  convenient.

### Map generation [P]

The map is generated **after the patrons are chosen** and checked automatically. Every player has:

- the same buildable space and the same starting resources
- at a similar distance, a place of a spirit **other than their own patron**
- the same number of Wanderers nearby

In the middle there are contested places at equal distance, one for each patron in play. The checker measures
travel times and discards unbalanced maps. **[G]** Symmetrical maps for competitive play.

### Fog [P]

| State | What is seen |
|---|---|
| **Unexplored** | Clouds |
| **Explored** | Terrain and buildings as last seen |
| **Visible** | Everything, in real time |

- Three lobby options: **unexplored**, **explored but not visible**, **all visible**.
- Routes use only known terrain, so they do not reveal changes never seen.
- Great spells are noticed even in the fog. Allies share their sight.

## 9. Match and victory

### Elimination [P]

A tribe is eliminated when it has **neither people nor a Spiritseer**. With the Spiritseer alone it can be
founded again. A tribe reduced to very few people and no houses is revealed to everyone.

### Other victories [G]

They are enabled and combined in the lobby, and mods can add more.

| Mode | Goal |
|---|---|
| **Great Rite** | A rite in a contested sacred place, sacrificing resources |
| **Wonder** | Build it anywhere and defend it |
| **King of the hill** | Hold a sacred place |
| **Capture the flag** | Steal the enemy totem |
| **Points** | Highest score when time runs out |
| **Resources** | Reach a quota |

| | Great Rite | Wonder |
|---|---|---|
| **Requires** | Spiritseer present, high Harmony | Many materials and workers |
| **Duration** | Short and intense | Long |
| **Stopped by** | Killing or driving away the Spiritseer | Destroying it |

Both are announced, visible in the fog and shown with a countdown. No single spell can destroy a Wonder.

### Players

- **[P]** 1v1, against the AI or another person.
- **[G]** Free teams, even uneven ones, and free-for-all: up to 8 supported, 16 experimental. No fixed number in
  the code. AI in empty slots and in place of whoever disconnects.

## 10. Technology

### Choices

- **Engine: Godot with C#.** MIT licence, no royalties. Confirmed by the stage 0 experiment.
- **Separate simulation**: a C# library that does not depend on Godot and is tested on its own.
- **Deterministic lockstep multiplayer**: only commands travel over the network.
- **External data**: logic and values are kept apart. All values, spirits, visions, units and buildings live in
  data files. The base game is itself a mod.

### Rules of the simulation

- Integers or fixed point only, never `float` or `double`.
- Randomness only from the generator seeded with the match.
- No dependence on clocks, frame rate or undefined iteration order.
- A periodic checksum of the state, to discover desyncs at once.
- All distances go through functions that know the borderless world.

### Mods [G]

| Level | Content | Where |
|---|---|---|
| **Data** | Spirits, visions, units, balance | Everywhere, if approved |
| **Maps and graphics** | Maps, models, sounds | Everywhere, if approved |
| **Scripts** | New rules and modes | PC only, in a sandbox |

Planned distribution through **mod.io**, and possibly Steam Workshop. Terms, costs and Godot support are still to
be checked. The lobby checks that everyone has the same mods.

### Platforms

PC first. Consoles later: they need controls designed for a controller and, with Godot, a port through third
parties.

### Risks

| Risk | How we face it |
|---|---|
| Too many units for Godot | Test with 2,000 units in stage 0 |
| Mouse selection on a curved world | Test in stage 0 |
| Desyncs | Checksums and replay tests from day one |
| Teaching or binding is not an interesting choice | It is the main question of the prototype |
| Map hacks, since every PC knows the whole match | Accepted among friends, a limit for ranked play |

## 11. Open points

**To be settled during the prototype**

1. How long must a visit last to replace an enemy totem? Proposal: like the first one, 30 seconds.
2. How do rites pay for mana, now that there is no pool? Proposal: they charge like a spell.
3. What counts as "abusing" a spell, for Harmony?
4. Costs of buildings, units and offerings.

**Later on**

5. Target length of a match.
6. How many branches can a tribe open at most, with 5 or more spirits?
7. What allies share, besides sight and materials.
8. AI difficulty levels.
9. Art style, setting and story.
10. Final name of the Priest (for example "Chanter").
