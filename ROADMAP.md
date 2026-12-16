# Valhalla Gauntlet roadmap

What's planned, in priority order. 0.7.0 added the rune stone, the ready bell, the
empty-arena warning, war horns and biome/boss music, the Golden Fuling, and five new curses
(Glass Cannon, Blackout, Mirror, Vampire, Floor is Lava).

## Next up

1. ~~**Vote on a curse for a reward.**~~ Done in 0.8.0 as the curse challenge: each break offers
   an extra curse, the players vote at the rune stone, and a majority takes it on for one extra
   treasure per fighter if they beat the wave. In 0.9.0 it also pays an extra perk pick.
2. ~~**Pick a perk each break.**~~ Done in 0.9.0: every beaten wave earns each player a pick of
   one of three perks (ten perks, each takeable a few times). Beating the curse challenge earns
   an extra pick, and every curse on a beaten wave has a 25% chance of paying off with one more.
   0.15.0 added tiers: sixteen Rare, Epic and Legendary perks (elemental hits, chain lightning,
   wolves, a second jump, cheating death and more), with the challenge's pick a tier better.
3. ~~**Arena traps.**~~ Done in 0.10.0: spike strips on every wave from wave 2, plus fire vents
   and sweeping logs that grow in number as the waves go on. They hurt monsters and fighters
   alike, show harmless through the break before their wave, and the host can add or clear
   them with `arena trap`.
4. ~~**Gallery for fallen fighters.**~~ Done in 0.11.0, tried in game in 0.13.0: an arena
   overlook, a bounded free camera, and a camera that follows a living teammate or bot.
   Fallen fighters stay out of combat until respawning resumes at the next break.
5. ~~**Ragnarök waves.**~~ Done in 0.12.0, still to try in game: every fifth
   wave mixes up to three unlocked biomes, with boss waves taking precedence. Frequency and
   biome count are configurable; ordinary progression, budgets and spawn caps still apply.
6. ~~**More than one boss.**~~ Done in 0.13.0, still to try in game: boss
   waves have a configurable 25% chance to bring twins sharing the normal boss health and
   budget. Two Eikthyrs start at 25% each; two Bonemasses at 12.5% each.
7. ~~**Monster traits.**~~ Done in 0.16.0, still to try in game: from wave 4 a monster can be
   Fast, Armored, Explosive or Vampiric, and four Horde curses give a whole wave one of them.
   They're rolled, voted on and rewarded like the other curses; bosses and summons are exempt.

## Tabled / not planned

- Smarter bots
- Points and a leaderboard (the current scoreboard is enough for now)
- Seeded challenge runs
- Achievements
- Hecklers
- Translations
- Boss Rush (replaced by the multi-boss chance above)

## Getting players to their first wave (1.6.1)

A release with no new gameplay, about accessibility, discoverability and feedback:

- ~~**No console.**~~ Done in 1.6.1: the gauntlet panel (F7, and once on loading a world) with
  arena setup, a placement preview, a spot finder, the entrance portal and rebuilds.
- ~~**Feedback invitation.**~~ Done in 1.6.1: links to GitHub Discussions and bug reports on the
  panel and the results screen. Still to do: a pinned feedback thread in Discussions.
- ~~**Shareable results.**~~ Done in 1.6.1: bosses, curses, secret rooms, party and awards.
- **Gameplay trailer** (30–45 seconds): the arena being built, a harpooned wave, Polymorph,
  Valkyrie, TrollHeim and a secret portal. Not started.

## Release and multiplayer work

These are outside this feature pass; they do not need to wait for every feature above:

- **Multiplayer playtest:** Scott reported a successful session with two friends on 0.16.0
  (December 9, 2026). 0.24.0 addresses Loki refreshes, lightning procs and wolf loot, adds
  Polymorph and five Commons, and rebalances rarity. Retest these changes with real peers;
  detailed reconnect, ownership and clean-profile installation coverage remains unconfirmed.
- **Thunderstore:** 0.16.0 is published under scoot_the_hero. 0.17.0 to 0.24.0 are on main,
  not yet published. Validate the next package in a clean mod-manager profile before release.
- **Dedicated servers (unranked, longer term).** Runs currently require a player-hosted world.
  Support a headless host and test starting, stopping, reconnecting and cleanup without a local
  host character.
