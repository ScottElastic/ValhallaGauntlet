# Valhalla Gauntlet

An arena survival mode for Valheim. You and your friends are chained together in an
octagonal arena while wave after wave of monsters pours through the gates. Between waves,
the armory restocks with better gear and the dining table fills with food and meads.

**Status: 0.2.0, early development.** You can build the arena and run the gauntlet: waves,
bosses, and an armory that restocks gear and food. The chains, the skill boost and putting
your own gear aside come next.

## The arena

Stand where you want the middle of the arena, face where the armory should go, open the
console (F5) and type `arena build`. You get:

- A flat, paved stone octagon about 58 m across, with 8 m walls, marble columns and low walls
  for cover, and a brazier in every corner.
- Four walled pens on the diagonals, where the waves come from.
- The armory behind an iron gate: a long dining table and a gear station for each player
  (an armor stand and two item stands).

Nothing in the arena can be damaged or taken apart with the hammer, and its fires never go
out. The build clears trees, rocks and ruins from the site, but it won't build over anyone's
buildings, landmarks such as dungeon entrances, near the world spawn or a trader, in water,
or where the ground inside the walls varies by more than 16 m.

## Running the gauntlet

Gather everyone in the arena and have the host type `arena start`. Everyone standing inside
the walls (up to one player per gear station) is taken to the armory. Then, round after round:

1. **Intermission.** The gate is open. Take your gear from your station: E on the armor stand
   takes what it wears or holds, hold E on a wall hook to take its weapon, E on items on the
   floor and table. Eat, drink, get ready. Wave 1 starts after 60 seconds, later waves after 45.
2. **The wave.** The gate shuts and stays locked, and anyone still inside the armory is put out
   in front of it. Monsters pour out of the four pens in groups.
3. **Beaten.** When the last one dies, the gate opens and the armory restocks for the next wave.

Every three waves the monsters move up a biome: waves 1-3 are the Meadows, 4-6 the Black
Forest, 7-9 the Swamp, and so on. The third wave of each biome is led by its boss, who arrives
with half health. Waves get bigger every round and with every extra player.

The run ends when nobody is left alive inside the walls, or when the host types `arena stop`.

**The armory** restocks before every wave, one set per player:

- **Gear** for the coming wave, on your station: a club first, then a troll hide cape and a
  wooden shield, then troll armor, a stone axe and a bow, and on up through the biomes to the
  Ashlands. Gear you leave on a stand is replaced by the next upgrade for that spot.
- **Arrows**, 40 a round, once you've been given a bow.
- **The table:** three different foods from the current biome for each player, a healing mead
  each, and sometimes a bonus mead.

Arena monsters drop nothing, and beating an arena boss doesn't count as defeating it in your
world.

## Planned

- **Chained together:** every player is tethered to the next with an unbreakable chain about
  8 m long. Stray too far and you drag your partner along.
- **Every skill at 100** for the run, so you can pick up any weapon.
- **Nothing lost:** your skills and inventory are put aside when the run starts and given back
  when it ends. Until then, what you take from the armory is yours to keep, and what you die
  with stays in your tombstone like anywhere else.
- **Deep North gear**, a score screen, and an on-screen wave counter.

## Installing

Everyone who plays (the host and every friend) needs Valhalla Gauntlet and its
dependencies:

- [BepInExPack_Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/)
- [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) 2.30.3 or newer

With r2modman or Thunderstore Mod Manager, install Valhalla Gauntlet and the rest comes along.
By hand, put `ValhallaGauntlet.dll` in `BepInEx/plugins/ValhallaGauntlet/`.

Players without the mod, or with a different version, can't join a world that runs it.

## Console commands

Open the console with F5 (start Valheim with `-console` to enable it).

| Command | What it does |
| --- | --- |
| `arena build` | Builds the arena around you, with the armory the way you're facing. Host or admin only. |
| `arena clear` | Removes the arena within 150 m of you. The ground stays level and paved. Host or admin only. |
| `arena info` | Shows where the arena is and how much of it is loaded. |
| `arena start [wave]` | Starts a run with everyone in the arena, at wave 1 or the wave you give (with all the gear up to it). Host only. |
| `arena stop` | Ends the run. Host only. |
| `arena skip` | Ends the intermission now, or abandons the current wave and moves to the next. Host only. |
| `arena status` | Shows the wave, phase, monsters left, kills and fighters. |
| `arena plan [wave]` | Shows what a wave would bring, and the gear handed out before it. |
| `arena items [filter]` | Lists item names and types, and any armory item the game doesn't have. |
| `arena pieces [filter]` | Lists building pieces with their size and material. |

## Configuration

`BepInEx/config/com.valhallagauntlet.valheim.cfg`. The host's values apply to everyone, and
only admins can change them in game.

| Setting | Default | What it does |
| --- | --- | --- |
| `1 - Arena / WallSegments` | 6 | 4 m wall pieces per side of the octagon (6 makes it about 58 m across). |
| `1 - Arena / WallRows` | 4 | Wall height in 2 m rows. |
| `1 - Arena / Stations` | 4 | Gear stations in the armory, so the most players a run supports. |
| `2 - Waves / WavesPerTier` | 3 | Waves in each biome before the next biome's monsters and gear. |
| `2 - Waves / BossWaves` | true | The last wave of each biome is led by its boss. |
| `2 - Waves / BossHealth` | 0.5 | Share of its health a boss arrives with. |
| `2 - Waves / BaseBudget` | 20 | Size of wave 1 for one player (a Greyling costs 1, a Troll 18). |
| `2 - Waves / BudgetGrowth` | 1.15 | Each wave is this many times bigger than the last. |
| `2 - Waves / PerExtraPlayer` | 0.5 | Extra wave size per player after the first. |
| `2 - Waves / MaxStars` | 2 | Most stars a monster can have. |
| `2 - Waves / StarChancePerWave` | 0.04 | Chance per wave number of each extra star (up to 75%). |
| `2 - Waves / MaxSpawnsPerWave` | 60 | Most monsters in a wave; budget beyond that buys stars instead. |
| `3 - Timing / FirstIntermission` | 60 | Seconds in the armory before wave 1. |
| `3 - Timing / Intermission` | 45 | Seconds between a beaten wave and the next. |
| `3 - Timing / SpawnInterval` | 3 | Seconds between groups coming out of the pens. |
| `3 - Timing / BatchSize` | 4 | Monsters per group. |
| `3 - Timing / MaxAlive` | 20 | Most monsters in the arena at once. |
| `3 - Timing / WipeGraceSeconds` | 10 | Seconds with nobody alive in the arena before the run ends. |
| `4 - Armory / FoodsPerPlayer` | 3 | Different foods on the table per player. |
| `4 - Armory / ExtraMeadChance` | 0.35 | Chance per player of a bonus mead. |
| `4 - Armory / Arrows` | 40 | Arrows per station each round, once a bow has been handed out. |
| `4 - Armory / CreatureLoot` | false | Monsters drop their usual loot. |

## License

MIT. Source and issues: https://github.com/ScottElastic/ValhallaGauntlet
