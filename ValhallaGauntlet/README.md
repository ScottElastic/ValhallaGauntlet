# Valhalla Gauntlet

An arena survival mode for Valheim. You and your friends are chained together in an
octagonal arena while wave after wave of monsters pours through the gates. Between waves,
the armory restocks with better gear and the dining table fills with food and meads.

**Status: 0.1.0, early development.** This version builds the arena. The waves, gear,
food and chains come next.

## The arena

Stand where you want the middle of the arena, face where the armory should go, open the
console (F5) and type `arena build`. You get:

- A flat, paved stone octagon about 58 m across, with 8 m walls, marble columns and low walls
  for cover, and a brazier in every corner.
- Four walled pens on the diagonals, where the waves will come from.
- The armory behind an iron gate: a long dining table and a gear station for each player
  (an armor stand and two item stands).

Nothing in the arena can be damaged or taken apart with the hammer, and its fires never go
out. The build clears trees, rocks and ruins from the site, but it won't build over anyone's
buildings, landmarks such as dungeon entrances, near the world spawn or a trader, in water,
or where the ground inside the walls varies by more than 16 m.

## Planned

- **The armory restocks** after every wave with gear matched to how hard the next
  wave is: a wooden club first, then a troll hide cape, then troll armor and a stone axe, and
  so on up through the biomes.
- **The dining table:** biome food that improves as the waves do (berries first, cooked meals
  later), a healing mead every intermission, and a random chance of other meads.
- **Chained together:** every player is tethered to the next with an unbreakable chain about
  8 m long. Stray too far and you drag your partner along.
- **Every skill at 100** for the run, so you can pick up any weapon.
- **Nothing lost:** your skills and inventory are put aside when the run starts and given back
  when it ends.
- **Multiplayer:** the waves and the loot scale with the number of players.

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
| `arena pieces [filter]` | Lists building pieces with their size and material. |

## Configuration

`BepInEx/config/com.valhallagauntlet.valheim.cfg`. The host's values apply to everyone, and
only admins can change them in game.

| Setting | Default | What it does |
| --- | --- | --- |
| `1 - Arena / WallSegments` | 6 | 4 m wall pieces per side of the octagon (6 makes it about 58 m across). |
| `1 - Arena / WallRows` | 4 | Wall height in 2 m rows. |
| `1 - Arena / Stations` | 4 | Gear stations in the armory, so the most players a run supports. |

## License

MIT. Source and issues: https://github.com/ScottElastic/ValhallaGauntlet
