# Changelog

## 0.1.0 (the arena)

- First build. Everyone in a world must run Valhalla Gauntlet at the same minor version.
- `arena build` builds the arena around you, with the armory the way you're facing:
  - The site is checked first. Building is refused near the world spawn, traders and boss
    altars, over dungeon entrances and other landmarks, on top of anyone's buildings, in water,
    and where the ground inside the walls varies by more than 16 m.
  - Trees, rocks, plants and ruins are cleared, and the ground is levelled and paved.
  - The arena itself is a stone octagon about 58 m across with 8 m walls. Inside are four
    marble columns, four low walls for cover, and a brazier in every corner.
  - Four walled spawn pens open off the diagonal sides.
  - The armory sits behind an iron gate. It has a long table, four gear stations (an armor
    stand and two wall-mounted item stands each) and torches.
- Arena pieces can't be damaged or taken down with the hammer, and the arena's fires never
  run out.
- `arena clear` removes the arena (the ground stays level and paved). `arena info` shows
  where it is and how much of it is loaded.
- `arena pieces [filter]` lists building pieces with their size and material.
- Config section `1 - Arena` (`WallSegments`, `WallRows`, `Stations`) sets the size of the
  next arena built.
