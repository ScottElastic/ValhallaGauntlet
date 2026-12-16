# Changelog

## 1.6.3 (Armory doors)

- Walk into the armory through double iron doors beside the stairs. Look for two torches and the Armory sign. **F7 → Join an Existing Arena → Mark It on My Map** marks the doors as well as the portal.
- Both outside doors close and lock when the run starts. They stay locked through breaks and secret rooms, then unlock when the run ends. The inner gate still opens between waves.
- Existing 1.6.x arenas still work. To add the doors, end the run, empty arena containers and use **F7 → Arena Setup → Rebuild Nearby Arena** twice. Records and the entrance portal carry over.

## 1.6.2 (The way in)

- Place the entrance first. We recommend world spawn so Vikings without a bed have a quick way back after a wipe. The F7 preview and site finder check that the arena walls will be more than 40 m away. The upstairs portal links automatically.
- Confirm permanent terrain changes before building from F7. Moving the entrance also asks for confirmation. The console commands still work immediately.
- **Leave Arena** appears on the F7 home screen inside an unlinked arena between runs. It looks for clear ground outside the walls.
- The welcome panel opens once per world on this device. F7 always brings it back. **Share Feedback** opens the [first-run discussion](https://github.com/ScottElastic/ValhallaGauntlet/discussions/17).
- No rebuild needed for existing 1.6.x arenas.

## 1.6.1 (First wave)

- No console needed. The gauntlet panel greets you the first time you load into a world, and **F7** opens it any time. Tick "Don't show this when I load a world" to keep it closed.
- Hosts and admins can choose **Create an Arena**. **Preview Here** draws the arena on the ground: green fits, red explains what's in the way. **Find a Spot Near Me** searches the ground within 64 m for the flattest fit and marks it with a beacon. **Build the Arena**, **Place Portal Here** and **Rebuild Nearby Arena** replace `arena build`, `arena portal` and `arena rebuild`, which still work.
- Everyone gets **How to Play** and **Join an Existing Arena**, which says where the portal and arena are and can pin them on your map.
- The results screen is made for sharing: highest wave beaten, difficulty, party, time, kills, bosses defeated, curses survived and secret rooms won, plus MVP, Most Kills, Heaviest Hitter and Unbroken awards.
- Tell us what you think: the results screen and the panel link to [GitHub Discussions](https://github.com/ScottElastic/ValhallaGauntlet/discussions) and bug reports. **Last Run's Results** brings the screen back.
- Plays with 1.6.0. A 1.6.0 host's results show without the new numbers. A 1.6.0 arena needs no rebuild.

## 1.6.0 (Co-op balance)

- Install on all peers. After ending a run, empty arena containers and use `arena rebuild` once. This fits a double gate with outer hinges, turns wardrobes toward the aisle and repairs the terrain while keeping records.
- Every portal now pays 10 coins and one perk pick per fighter. A missed objective costs all run coins. A full party wipe ends the run. Camp Raid no longer confiscates companions, ballistas or upgrades.
- The Last Light now gives you 30 seconds to light six circles and return to the center.
- Halved Valkyrie flight to 10–12.5 seconds. Reduced rank bonuses for Einherjar, Huginn's Mark, Loki's Ambush and Surtr's Ring. The other twelve ultimates retain their starting strength throughout the run.
- Guard the arena floor and structures against combat damage. Prevent thrown Gammeltroll logs from leaving wood on impact.
- Fallen fighters can press 4 to take a free ballista, aim with the mouse and fire with left-click or Space. Each mount seats one fighter. Leaving restores automatic targeting.
- Each fighter can buy one companion at a time. Wolves cost 30, asksvin 45 and moose 60. Companion stars still cost 10.
- Added lox armor for Plains archers, Deep North oatmeal and the Thunder Blood lightning staff. Early mages roll fire or frost.
- Meadows mages also get the Rock Slinger. It casts a single stone for 8 eitr and deals 40 base blunt damage. Each Galdr table upgrade adds 14 blunt damage.
- Added First Blood, Last Stand and Thunderhead. Rebalanced perk rarities and limited Bloodthirst to two ranks. Undying clears harmful effects and saves you once per wave.
- Mirror moves nameplates with their characters. Fast keeps its speed boost without dust or afterimages.
- Waves 21–30 ramp up stars, random traits and horde curses. Environmental curses more often bring a second curse.

## 1.5.1 (Forge Signs)

- Both forges have overhead signs. Look at them for repair, upgrade and shop controls.
- The black forge explains companion stars and correctly identifies Tempered bolts as a team ballista upgrade.

## 1.5.0 (Secret Portals)

- An optional team portal opens after every fifth clear through wave 25. Survive a boar
  stampede, hunt leeches in tar, defend the barrels, hold a glowing altar and run a torch relay.
- Each win gives a perk pick and 10–30 coins per player. Losing Camp Raid costs run gold,
  bought companions, ballistas and their upgrades. Other trials risk five coins each.
- When did it snow? Deep North snow slows fighters and monsters until they pack a path.
- Forge companions use the wolf's awareness as a minimum and seek nearby wave enemies.
- Loki's Trick leaves the last enemy hostile. Existing charms end early if only charmed monsters remain at the end of a wave.
- The arena clears stone Gammeltroll remains and thrown logs, including leftovers from earlier runs.
- Chain Lightning keeps its arcs without the flash at every jump. Thor's Wrath uses one flash per strike.
- Hiccup jumps cost no stamina. Floor is Lava keeps the cracks and countdown without tinting the screen.
- Long yellow announcements between waves fade over seven seconds, up from four.
- Choose a second ultimate before wave 20. Cast with F by default. R and F recharge separately.
- Loki's Ambush replaces Loki's Dice. Pin the strongest enemies and strike them with spectral arrows.
- Ballistas scale through wave 36. Buy two shared ranks of Tempered bolts at the black forge.
- Use the same build on every client and server. Existing arenas work without a rebuild.

## 1.4.0 (Gods of the arena)

- All seventeen ultimates rank up automatically every three waves by default. The HUD shows
  your rank and `arena ult` shows the current effects. Rank 6 arrives on wave 25.
- Call of the Einherjar now gives each draugr more health and damage at every rank,
  even after they reach two stars. You still get four warriors for 25 seconds.
- All seventeen ultimates have new effects. TrollHeim takes the form of a two-star troll carrying a log. Valkyrie sprouts
  feathered wings and Huginn sends ravens to circle his targets.
- Undying shows spare charges, Loki's allies wear green horns and Polymorph chickens wear
  wizard hats. Watch the horns flicker and the hats shake just before the spell ends.
- Forge companions and Wolf Pack wolves appear as sea-green spirits. Loki's Trick gives
  enemies the same look while they fight for you.
- All nine monster traits have visual cues. Look for tar at a monster's mouth as it prepares
  to spit. Twin bosses carry Sun and Moon symbols and matching name labels.
- Explosive monsters now show the Corpse Blast explosion when their warning ring expires,
  even if everyone rolled clear.
- Lava pools use the Ashlands terrain shader with rocky borders, bubbling, splashes and magma
  sounds. Glowing cracks warn you before Floor is Lava covers the arena and pens. Trap damage
  and timing are unchanged. The forge material remains available as a fallback.
- Everyone in a co-op game, including the server, needs 1.4.x.

## 1.3.1 (Moder and longer breaks)

- Each Moder stays bound to the arena through takeoff and landing, with more room between her
  and the walls. If one gets out, the run leader brings that same dragon back with her health intact.
- Opening preparation and breaks between waves default to 120 seconds. The ready bell still
  shortens the countdown to five seconds. Existing configurations keep their saved timings.

## 1.3.0 (Arena playtest)

- Warriors get a backup bow and half the archer's arrows each wave. Archers get a knife in every biome.
- Split Cast is a mage-only Epic. Elemental shots split into two, then three at 75% damage each.
- Loki's Trick and Polymorph now roll 5% per rank on eligible hits, up to 15%.
- Vomiting monsters spit Growth tar. Use `arena curse vomiting` to try Vomiting Horde.
- An invisible dome keeps flying monsters inside existing arenas. The perching warning is gone
  and the penalty skips Valkyrie flight.
- Berserk Shout and Ginnungagap mark enemies for five seconds. Berserker, Skjaldborg,
  Gjallarhorn, Gleipnir, Mana Hoarder, Surtr's Ring and Rune of Unbinding last longer.
  Skjaldborg and Surtr's Ring reach farther. Call of the Einherjar brings four allies for
  25 seconds. Hel's Bargain costs 30% health and grants eight seconds of protection.
  Loki's Dice backfires one time in ten for six seconds.
- The new perk and curse require 1.3.x on all peers, including dedicated servers.

## 1.2.1 (Companion stars, releasing companions, fighting moose)

- The black forge sells a companion star for 10 coins: one more star, up to two, for your
  companion with the fewest. Each star adds its own health again and half its damage, as with
  the game's own starred creatures, and a companion keeps its stars when it comes back.
  `4 - Armory / StarCoins` sets the price; 0 turns it off.
- Moose companions fight; in 1.2.0 they could hang back. No companion runs from a fight now,
  whether from monsters that haven't alarmed it or when badly hurt, and the log records how the
  game itself sets up each animal to fight, the first time one is bought.
- You can let a companion go to make room for another: look at your own companion and press
  Shift+E twice (it would otherwise rename it). It leaves for good, with no coins back, and its
  place is free for another purchase, say a moose instead of a wolf. The black forge's sign and
  the companion's hover text say so. Only its buyer can release it.
- Works with 1.2.0, but update everyone: the game that runs the run does the releasing and
  sells the stars.

## 1.2.0 (Dedicated servers, sturdier companions)

- Companions bought at the black forge are yours for the whole run. At each break they're back
  to full health, and one that was killed comes back then, at no cost. Before, they kept their
  wounds, and a killed one was gone. They still count toward the limits while they wait.

- Runs work on dedicated servers. The server has no player, so it can't run the gauntlet itself:
  whoever starts a run at the rune stone leads it, and their game runs it the way a host's does.
  One run at a time; when it's over, anyone can start the next.
- If the leader leaves mid-run, the run ends for everyone and everyone gets their own things
  back. The players' games nearby clear away the monsters and bots it left.
- On a dedicated server the rune stone changes the server's difficulty, and only admins can
  start a run or use the testing commands from the console.
- Player-hosted worlds work as before.
- Everyone, and the server, needs 1.2.0.

## 1.1.1 (Obliterators and magic upgrades)

- Every star is in reach at the armory's stations in a run: they count as level 8 there (4
  outside a run, as before), so the black forge and Galdr table can take the Ashlands' and Deep
  North's gear to 4 stars. Before, a star needed a level the stations didn't have.
- The arena's own staves and apprentice robes can be upgraded at the Galdr table, for coins like
  everything else, up to one star past what the armory hands out for the biome (they come a star
  higher each biome anyway). They still can't be crafted.
- A fourth sign, over the Galdr table, says what it's for. An arena gets it with `arena rebuild`.

- Shift+E (alternate use) on a locker's obliterator destroys everything inside, the same as
  pulling its lever, which can be hard to reach where the obliterator stands against the wall.
  Its hover text says so.
- Locker obliterators destroy outright, leaving no coal or ore behind to clear out mid-run.
- Works with 1.1.0, but update everyone: the upgrades are worked out on each player's own game.

## 1.1.0 (Balance: curses and companions)

- The curses on the horde (Fast, Armored, Explosive and Vampiric Horde, and Seeing Stars) are the
  strongest, so they're no longer rolled or offered in the vote before wave 7, and a wave gets one
  of them at most (`8 - Curses / FirstHordeCurseWave`). `arena curse` still adds any.
- Forge companions follow the biomes. Each animal is sold from two biomes before its home: wolves
  from the Black Forest, asksvin from the Plains, moose from the Mistlands. Past its home (the
  Mountains, the Ashlands, the Deep North) it has 50% more health and damage per biome,
  compounding (`4 - Armory / CompanionGrowth`). The shop says when an animal goes on sale.
- The late game is a steady climb. The Deep North's monsters cost a third more than the Ashlands'
  (an Elaking 16, a charred warrior 12), so its waves are a step up like every other biome's, not
  half as many monsters again. The star chance now stops at 60% (wave 15) instead of 75% (wave 19):
  about a third of late monsters have two stars instead of half (`2 - Waves / MaxStarChance`).
- Everyone needs 1.1.x.

## 1.0.0 (First full release)

- The same game as 0.28.1, now 1.0. Everyone needs 1.0.x.
- New since the last Thunderstore release (0.26.1): boss health steps down per boss (Eikthyr
  100%, each boss after him 10 points less, twins splitting it), the **Seeing Stars** curse,
  the black forge shop (tame wolves, asksvin and moose, and wall ballistas for coins), and signs
  in the armory that explain the workbench, forge and black forge. Details below.

## 0.28.1 (Station signs)

- Signs in the armory explain the stations: over the workbench and the forge (repairs, and
  upgrades for coins), and beside the black forge (its Shift+E shop, with each offer's price,
  the companion limits, and its repairs and upgrades). Look at one for the details; prices and
  limits follow the server's config. They can't be written over.
- An existing arena gets them with `arena rebuild`; a run doesn't need them. Works with 0.28.0.

## 0.28.0 (Black forge companion shop)

- Shift+E at the arena black forge opens a selection menu with separate Buy buttons,
  coin balance and capacity counts. Normal E still crafts.
- Buy tame wolves for 15 coins, asksvin for 25 and moose for 40. They wait in the
  arena, join each wave, and stay until killed or the run ends. Survivors keep their
  health; dead companions do not respawn for free. They drop no loot and cannot breed.
- Companion purchases are limited to three per player and twelve for the team by
  default, including reserved places. Limits and each price are server-configurable.
- Ballistas now cost 30 coins. Saved default prices of 50 migrate once; custom
  prices are preserved.
- Purchase retries cannot duplicate payment or spawning. Dead companions free a
  place without reopening their completed transaction. Reconnecting retains the
  player's companion limit.
- Requires matching 0.28.x builds. No arena rebuild needed. The local in-game smoke
  test passed; see docs/black-forge-shop.md for extended multiplayer QA.

## 0.27.0 (Seeing Stars)

- New curse, **Seeing Stars**: every wave monster has one more star than it would have (a 2-star
  one has 3, even past `MaxStars`). Bosses are exempt, since a star doubles a boss's health.
  `arena curse stars` forces it. `arena plan` shows the extra stars when it's on the next wave.
- Monsters with more than two stars show the count in their name ("Greydwarf [3 stars]"), since
  the game's health bar draws two at most.
- Everyone needs 0.27.x: the new curse is part of what players' games send each other.

## 0.26.2 (Bosses scale down)

- Boss health now steps down from boss to boss: Eikthyr 100% of the game's own, then 10 points
  less for each after him (the Elder 90%, Bonemass 80%, Moder 70%, Yagluth 60%, the Queen 50%,
  Fader 40%, Kall 30%). It was 150% for Eikthyr and the Elder and 75% from Bonemass on.
- Twins still split it: two Bonemasses with 40% each.
- `2 - Waves / LateBossHealth` is replaced by `BossHealthDropPerBoss` (0.1). A saved `BossHealth`
  of 1.5 (the old default) moves to 1 once; a value set by hand stays.
- Works with 0.26.0 and 0.26.1: the host decides boss health, so the host needs 0.26.2.

## 0.26.1 (Stronger early staves)

- The armory's staves (Cinders, Rime and Venom) hit harder early on: 30% of the real staff's
  damage at 1 star instead of 20%, then 13% more each star (was 15%). The Meadows staff is half
  again as strong, the Black Forest one about a quarter stronger, and by the Mistlands they're at
  95% as before. Works with 0.26.0.

## 0.26.0 (Purchasable arena ballistas)

- Alternate-use the arena black forge between waves to buy a wall ballista for
  50 run coins. Normal use still opens crafting. Up to four shared mounts.
- Purchased ballistas are unbreakable, have unlimited ammunition and last only
  for the current run. They shoot current-wave enemies, never players or allies.
- Arena bolts cannot trigger player perks, damage scenery or produce bolt loot.
- Initial tuning: one shot every 3 seconds, 25 piercing damage plus 15 per biome.
  BallistaCoins controls the price; zero disables purchases.
- Requires matching 0.26.x builds. Existing 0.25 arenas need no additional rebuild.
- Ballistas still need in-game testing; see docs/arena-ballistas.md for validation and checks.

## 0.25.2 (Magecap for mages)

- In the Meadows and Black Forest, a mage's wardrobe gets a Magically Stuffed Shroom and a
  Magecap, for eitr from the first wave. Works with 0.25.0 and 0.25.1.

## 0.25.1 (Mage eitr food)

- Mages get their full share of eitr food (`EitrFoodsPerPlayer`, 2) even in biomes with only one
  kind: two Magically Stuffed Shrooms in the Meadows instead of one. The path announcement says
  the eitr food is in the wardrobe. Works with 0.25.0.

## 0.25.0 (Path loadouts and armory QA)

- Wardrobe restocks pack armor, arrows and eitr food together with weapons in the first rows.
  Previously the game's item sorting placed these supplies at the bottom of tall wardrobes,
  where they could be overlooked or clipped. Item quantities and qualities are preserved.
- Reapply arena wardrobe capacity before loading and after container creation on every peer.
  Restocking reads the latest saved contents after taking ownership.
- Mages receive apprentice robes, trousers and a hood from Meadows through Plains, scaled
  to 2/4/6/8/10 armor per piece with one star per biome. Each piece gives +5% eitr regeneration.
  Mistlands and later retain the existing robe sets.
- Three food tables spread out each round's food and meads. The barrel of bukeperries has a
  **Buke Bucket** sign above it.
- The ultimate indicator sits below stamina and uses a steady ready color instead of pulsing.
- `arena plan` counts bots the way a run does, so with bots its boss health matches the wave's
  announcement (it showed too little).
- Existing arenas need **arena rebuild** between runs for the new layout. Everyone needs 0.25.x.
- Release build and all nine automated test suites pass, including 149 new inventory and
  loadout checks. In-game host/guest validation of this patch remains to be done.


## 0.24.0 (Perk playtest fixes, the Polymorph perk and new Commons)

From the 0.16.0 multiplayer playtest, built on the playtest branch's 0.17.0 (PR #15) and brought
onto 0.23.0.

- **Loki's Trick doesn't go off over and over.** 2% a stack (was 5%), only on a direct hit that
  does damage, and a monster can be turned only once every 30 seconds, whoever hits it. A turn
  still lasts 10 seconds and more hits don't stretch it. The host rolls it.
- **New Legendary perk: Polymorph.** 2% a stack (up to 3) to turn a wave monster, not a boss, into
  a chicken for 10 seconds, with its own 30-second cooldown per monster. The chicken keeps the
  monster's health and place in the wave and drops nothing. Kill it and it stays dead; otherwise
  the monster comes back with the health it had left and its traits.
- **Chain Lightning's arcs don't set off other perks** (Loki's Trick, Polymorph, Corpse Blast,
  Battle Cry), even when an arc makes the kill. The kill still counts for you.
- **Wolf Pack's wolves drop no loot.**
- **Five new Common perks:**
  - Lucky: +10% weight for Rare, Epic and Legendary cards in your own offers (up to 5).
  - All-rounder: +10 to every skill, even past 100 (up to 5). Your own skills are untouched.
  - Spell Saver: 10% less eitr spent (up to 4).
  - Arcane Reserve: 10% more eitr, food and Eitr Well included (up to 4).
  - Iron Hide: +5 armor (up to 4).

  Spell Saver and Arcane Reserve come with the Mistlands, or from the start for mages. Iron Hide
  leans warrior; the eitr perks and Polymorph lean mage. The playtest branch's own Arcane Flow
  was left out, since the mage's Arcane Flow (0.18.0) already does the same.
- **Rarer high tiers.** Cards start at Common 55%, Rare 24%, Epic 15.5% and Legendary 5.5% (was
  35/30/25/10) and reach 42.5/27/19.5/11 by wave 20 (was 20/30/30/20). A config still on the old
  defaults moves to the new ones once; odds you've changed are kept.
- Everyone in the world needs 0.24.0.

## 0.23.0 (Monster traits, tougher bosses, ready for ten)

- **Four new monster traits:**
  - Giant: 30% bigger, with 75% more health.
  - Regenerating: heals 3% of its health every second.
  - Fiery: glows like embers, and its hits carry 30% more as fire, which sets you burning.
  - Unstoppable: hits don't push it back or stagger it.
- **Traits come up more as the run goes on.** The chance is still 20% on wave 4, then climbs 2%
  a wave (30% by wave 9, 50% by wave 19) up to 60%. From wave 10, a monster that gets a trait has
  a 25% chance of a second, different one. New settings in `14 - Monster traits`: `ChancePerWave`,
  `MaxChance`, `SecondTraitWave` and `SecondTraitChance`.
- **Tougher bosses.** Bosses now start at full health, with three times as much as before:
  Eikthyr and the Elder have 150% of their usual health (was a 50% start), and the bosses from
  Bonemass on have 75% (was 25%). Twins still share it. `BossHealth` and `LateBossHealth` can now
  go up to 5 (five times the usual).
- **Ready for ten players:**
  - More of a wave is out at once with more fighters: 20 for one, 3 more for each after (47 for
    ten), where it used to stay at 20 and let a big wave trickle out. New setting:
    `3 - Timing / MaxAlivePerExtraFighter`.
  - The game makes monsters tougher for each extra player nearby, but stops counting at 5 and
    never counts bots. Bosses now get 25% more health for each fighter it leaves out (2.25 times
    with ten players). New setting: `2 - Waves / BossHealthPerExtraFighter`.
  - Fighters put out of the armory when a wave starts stand in two rows of five, instead of a
    row of four where the fifth landed on the first.
  - Blackout's torches lie five at each end of the table, so ten don't pile up.
  - Harpooned waves chain fighters in pairs (three in a line if there's an odd number), new pairs
    each time, instead of one long line that tore the middle fighters both ways.
- Everyone in the world needs 0.23.0.

## 0.22.0 (Polymorph)

- **New curse: Polymorph.** Every 20 seconds, every fighter (bots too) turns into a neck, a
  chicken or a boar for 3 seconds, with a puff of smoke and the animal's call. It's a different
  animal each time, and every player sees the same one. As an animal you can still run, but you
  can't attack or block. The HUD counts down to the next change and shows how long it lasts. The
  timing is set by `8 - Curses / PolymorphEvery` and `PolymorphLength`, and
  `9 - Curse list / Polymorph` turns it off. `arena curse polymorph` (or `chicken`) forces it.
- **Floor is Lava says when.** The HUD's curse line counts down to each lava ("lava in 0:08")
  and shows how long it has left. The warning on screen now counts down its last 3 seconds ("The
  floor turns to LAVA in 3...") and says how to stay safe: jump, or get up on a low wall. The
  announcement, the curse signs and the config say it's every 18 seconds for 4 seconds, with a
  3-second warning.
- Everyone in the world needs 0.22.0.

## 0.21.0 (Lockers for ten)

- **A locker for each player.** The armor stands, item stands and shared spoils wardrobe are
  gone. Each player now has a locker along the armory's side walls: a wardrobe with their name
  on it, which gets their gear, arrows, eitr food and spoils, and an obliterator next to it for
  what they don't want. Whatever doesn't fit in a wardrobe goes on the floor in front of it.
- **Spoils are shared out evenly.** After a beaten wave, every player's wardrobe gets the same
  number of spoils (`SpoilsPerPlayer`, 2 by default). There's no more racing for the chest.
- **Up to ten players.** The armory is bigger (24 m by 25 m) and has ten lockers by default
  (`1 - Arena / Stations`, now up to 10), so a run takes up to ten fighters, bots included.
- **The portal is upstairs.** Stairs at the back of the armory lead to an upper floor over it,
  with the portal out, so nobody walks into it by accident between waves.
- **Higher walls.** The walls are 12 m by default (`WallRows` 6, now 5 to 10). Moon Gravity's
  lift stops 4 m below their top. A fighter who goes over the wall anyway (an air jump, a Yeet,
  a Gale) is put back in, facing the middle.
- **No perching.** The columns have points on top. During a wave, anyone standing more than
  3.5 m above the arena floor is told to get down, then pricked and pushed toward the middle
  every second, through their armor. The low walls are still fine to stand on.
- **Curse signs.** Four signs inside the armory gate explain the curses. Look at one to read
  how curses come and the challenge vote, the weather and world curses, the fighter curses and
  the Horde curses. The ones on the coming wave are marked, and switched-off ones are left out.
- **New trap: lava pools.** A 4.4 m pool of the black forge's lava, bubbling and glowing, that
  burns whatever stands in it twice a second. It joins fire vents and sweeping logs in the
  dice (`13 - Traps / LavaPools` to turn it off), and `arena trap lava` adds one.
- **Rebuild your arena.** An arena built with an older version needs `arena rebuild` (its
  records are kept). A run won't start in it until then, and `arena info` says so.
- `arena portal` won't put the far end within 40 m of the arena.
- Everyone in the world needs 0.21.0.

## 0.20.1

- **Close the score screen with Left Shift.** Every player can now close the end-of-run score
  screen on their own game, not just the host. It ignores the key for its first second, so a
  sprint as the run ends doesn't close it unseen. `arena score` still brings it back. The key is
  `16 - Score screen / CloseKey`, each player's own.
- **Long yellow messages wrap.** The game's message in the middle of the screen, which the run's
  announcements use, wraps onto more lines instead of running off both sides of the screen.

## 0.20.0 (Path ultimates)

- **Ultimates follow your path.** Each ultimate now belongs to one path, and from wave 10 the
  perk panel offers every ultimate of yours to choose from, not three at random:
  - Warrior: Berserker, Berserk Shout, Skjaldborg, Gjallarhorn, Call of the Einherjar, TrollHeim.
  - Archer: Ginnungagap, Gleipnir, Huginn's Mark, Valkyrie, Loki's Dice.
  - Mage: Fimbulwinter, Hel's Bargain, Thor's Wrath, Mana Hoarder, Surtr's Ring, Rune of Unbinding.
- Gjallarhorn and Hel's Bargain still need another player in the run. Mana Hoarder is a mage's
  from wave 10, since mages have staffs from the start. Loki's Dice still rolls any path's.
- The path cards list each path's ultimates, and the ultimate panel lays out more than three as
  smaller cards, three to a row.
- A player whose path comes after the ultimates unlock (a run started at wave 10 or later) gets
  their offer as soon as they choose.
- Everyone in the world needs 0.20.0.

## 0.19.0 (Coins)

- **Coins.** The Golden Fuling's hoard is now 15 coins for every player, not items in the
  spoils chest. A beaten curse challenge pays every player 10 coins instead of treasure, and
  still gives its extra perk pick. Coins go straight into your inventory, or come when you're
  back if you're down. Bots don't get coins.
- **Upgrades for coins.** In a run, the Upgrade tab at the armory's workbench, forge, black
  forge and galdr table costs coins instead of materials: 5 for 2 stars, 10 for 3, 15 for 4. It
  lists the run's gear even if your character has never learned to make it. Coins keep until
  you spend them, so you can save them for the next biome's gear; they go with the rest of the
  run's things when it ends. The arena's own staves gain their stars by biome instead.
- Config: `4 - Armory / UpgradeCoins` (5; 0 means the usual materials),
  `8 - Curses / ChallengeCoins` (10, replacing `CurseVoteTreasure`) and
  `10 - Golden Fuling / Coins` (15).
- Everyone in the world needs 0.19.0, for the coin payments.

## 0.18.0 (Paths)

- **Paths.** At the start of a run the perk panel opens on three paths, and each player chooses
  one for the whole run: **Warrior** (each biome's heaviest armor, melee weapons and shields),
  **Archer** (each biome's bow, a knife or spear, lighter armor, arrows every wave) or **Mage** (a
  staff from wave 1, robes, eitr food every wave). P brings the panel back, and `arena path
  warrior|archer|mage` chooses from the console. The ready bell waits for your choice, and
  whoever hasn't chosen by the 10-second warning is a Warrior. Bots are warriors.
- **A biome's gear all at once.** The armory hands out each biome's gear for your path before
  its first wave, not spread over its waves: waves 1-3 are the Meadows and all their gear comes
  before wave 1, waves 4-6 the Black Forest and all of it comes before wave 4. A run started
  later gets that biome's gear for your path.
- **Staves from the Meadows.** Mages get the arena's own staves until the Mistlands: the Staff of
  Cinders (fire), the Staff of Rime (frost) and the Staff of Venom (poison). They start at a
  fifth of the Mistlands staves' damage and gain a star (+15%) each biome, cost 40% less eitr
  and don't wear out. Each biome rolls which element you get. From the Mistlands on, mages get
  the biome's own staves too.
- **Eitr food from wave 1**, for mages: two eitr foods at their station every round (the
  Mistlands' lightest before the Mistlands). The table no longer has eitr food for everyone.
- **Perks lean your way.** Within a tier, a perk of your own path is three times as likely
  (`12 - Perks / PathPerkWeight`). Nine new perks, three per path and offered only on it:
  Bulwark (blocking costs 15% less stamina), Juggernaut (40% less stagger and knockback) and
  Cleave (melee hits strike the monsters around the one you hit for 25%) for warriors; Deadeye
  (+8% bow damage), Quickdraw (bows draw 15% faster) and Pinning Shot (arrows stagger twice as
  hard and slow) for archers; Spellweaver (+8% staff damage), Arcane Flow (eitr 20% faster) and
  Soul Siphon (staff hits give 5% back as eitr) for mages. Eitr Well is offered to mages from
  the start.
- **Skills grow with the run.** Every skill starts at 25 (not 100) and goes up 5 with each wave,
  up to 100: `6 - Fighters / StartSkill` and `SkillPerWave`. Your own skills come back when the
  run ends, as before.
- **A fifth inventory row** for the run, gone when it ends (`6 - Fighters / FifthInventoryRow`).
  Tombstones hold all five rows.
- `arena plan` lists each path's gear before a biome's first wave.
- Everyone in the world needs 0.18.0: the HUD message carries your path and skill level now.

## 0.17.0 (Ultimates)

- **Ultimates.** In the break before wave 10, the perk panel offers each player three
  ultimates; the one you take is yours for the rest of the run. Once a wave, in the fight, press
  R to unleash it. A glowing bar above the stamina bar says when it's ready.
- **Seventeen ultimates:** Berserker (10 s of endless stamina and 5% health back a second), Berserk
  Shout (flings every monster to the arena's walls; bosses are shoved back), Fimbulwinter (every
  monster frozen solid for 5 s, bosses 2.5 s), Skjaldborg (75% less damage for you and every
  player within 10 m, for 8 s), Hel's Bargain (the first friend to fall this wave comes back
  at their tombstone, untouchable for 5 s, for half your health), Thor's Wrath (three lightning
  strikes on every monster, 12% of its health each, 4% on bosses), Ginnungagap (every monster
  pulled into a heap in front of you), Gleipnir (the biggest monster bound in chains for 8 s),
  Huginn's Mark (the three toughest monsters take double damage for 15 s, bosses 50% more),
  Gjallarhorn (every fighter berserk for 6 s), Call of the Einherjar (three draugr fight for
  you for 20 s), TrollHeim (10 s as a huge, unhurtable troll whose hits knock monsters flat),
  Mana Hoarder (10 s of endless eitr), Valkyrie (20 s of flight inside the arena, with a soft
  landing), Surtr's Ring (a ring of fire 8 m round you for 10 s), Rune of Unbinding (the wave's
  curses and traps lifted for 20 s) and Loki's Dice (a random ultimate, or one time in six a
  curse on you alone for 10 s). Hel's Bargain and Gjallarhorn are only offered with another
  player in the run, and Mana Hoarder from the Mistlands waves on.
- In the arena R belongs to the ultimate and no longer puts your weapons away; elsewhere it
  does. An ultimate that would do nothing (no monsters out, nobody to bring back) isn't spent.
- `arena ult` shows yours or the offer, `arena ult <1-3|name>` chooses, `arena ult use` is the
  key, and `arena ult give <name>` (host) hands you any ultimate at once, for testing.
- Config: `15 - Ultimates / Ultimates`, `FirstWave` (10) and `UltimateKey` (R, your own).
- Everyone in the world needs 0.17.0: the HUD message carries the ultimate now.

## 0.16.0 (Monster traits and Horde curses)

- **Monster traits.** From wave 4, each non-boss wave monster has a 20% chance of a trait: Fast
  (moves 30% faster), Armored (takes 30% less damage, damage over time and traps too), Explosive
  (dies with an orange 4 m warning ring, then a burst 1.25 s later that goes through armor:
  20 damage in the Meadows, +10 a biome) or Vampiric (heals by a quarter of the health it takes
  off a fighter). The trait shows beside its name, and the wave's announcement counts them.
- **Four Horde curses:** Fast, Armored, Explosive and Vampiric Horde give every non-boss monster
  of the wave that trait. They're rolled, voted on and rewarded like any other curse, and
  `arena curse fast`, `armored`, `explosive` or `leech` forces one (`vampire` is still the
  player curse).
- A curse's trait and a random one can come together, never the same one twice. Bosses, twins,
  summons, bots and the Golden Fuling never get traits. Bursts hurt only fighters: not
  monsters, buildings, bystanders or anyone in the armory, and walls block them. A wave's last
  bursts are called off when it ends, and clearing the arena sets none off.
- A monster Loki's Trick has turned to your side doesn't explode if it dies while it's yours.
- Config: `14 - Monster traits / Chance` (0 turns random traits off; the Horde curses still
  work) and `FirstWave`. The Horde curses have their switches in `9 - Curse list`.

## 0.15.0 (Perk tiers: sixteen new perks)

- **Perks come in tiers now:** Common (the ten there were, grey), Rare (blue), Epic (purple) and
  Legendary (gold), shown by the colour of each card. Each card offered rolls its tier: Common
  35%, Rare 30%, Epic 25%, Legendary 10% at first, moving to 20/30/30/20 by wave 20. Both are in
  the config (`12 - Perks / TierOdds` and `LateTierOdds`).
- **Rare:** Frostbite, Venom and Firebrand (your hits add frost, poison or fire, with the game's
  own slowing, sickness and burning), Thorns, Executioner, Shield Slam (a perfect parry knocks
  down everything around you) and Battle Cry (your kills give everyone near you stamina and
  harder hits for a few seconds).
- **Epic:** Chain Lightning, Yeeter (your hits only, not the monsters'), Valkyrie Wings (a jump
  in the air), Corpse Blast, Splitting Shot, Jotunn's Blood (bigger, tougher, longer reach,
  slower) and Wolf Pack (tame wolves fight beside you each wave).
- **Legendary:** Loki's Trick (a hit can turn a monster to your side for 10 s) and Undying (once
  a wave, a killing blow leaves you at 1 health).
- **The curse challenge's perk pick is a tier better:** its offer's Commons are Rare, Rares
  Epic, and Epics Legendary.
- A turned monster isn't made to chase whoever smells Delicious.
- `arena perk give <name>`: the host gives themselves any perk, to try it out.

## 0.14.0 (Playtest fixes and the arena portal)

- **The arena portal.** The armory has a portal now, where the hearth stood, and the host puts
  up its other end wherever they like with `arena portal` (stand at the world's spawn, say). It
  goes up a few metres ahead of you, facing you. They're the game's own wooden portals, paired
  by a shared tag. Anything goes through, metal included, and neither can be broken, taken
  down or renamed. There's one far end: `arena portal` elsewhere moves it, and
  `arena portal remove` takes it down. **Older arenas get their portal with `arena rebuild`.**
- **Armory:** the hearth is gone, and the room is roomier for it. Rested still comes from being
  in the armory, but lasts a little less without the hearth's comfort. The spoils chest is now
  a wardrobe that holds 32 stacks (a reinforced chest, as big, where there's no wardrobe).
  Rebuild to get them.
- **Odds:** from wave 2, every wave is cursed, and a third of them get a second curse (were 66%
  and 20%). Half the waves are harpooned (was 33%). The curse challenge's odds are unchanged.
  Existing config files keep their old values: change `CurseChance`, `DoubleCurseChance` and
  `HarpoonedChance` to match.
- **Fix: traps and Floor is Lava barely hurt players.** The game takes armor off every hit on a
  player, and takes nearly all of a small one: against 40 armor a 6-point spike was 0.2, and a
  lava burn too small even to set you alight. Bots and monsters wear none, so they took it all.
  Armor no longer softens traps or lava; resistances still count.
- **The sweeping log's post is solid.** The rest of a trap you can still walk into, and get hurt.
- **Fix: pulled back to the armory gate again and again at the start of a wave.** A player put
  out of the armory was checked only once, 2.5 s later, and sent back if they'd already run off.
  Now they're checked every second, and being out of the armory counts as arriving.
- **Fix: a black screen that never ends when put out of the armory.** Moves within the arena
  (out of the armory, Musical Chairs, gathering in the armory) now happen at once, with no
  black screen. The game's teleport is still used from far away, and a teleport into the arena
  still on its black screen after 10 s (20 s through a portal) is let go once there's floor.

## 0.13.0 (Twin bosses)

- Boss waves have a configurable 25% chance to bring two copies of their boss. The pair shares
  the normal boss health and budget: Eikthyr/Elder at 25% each, later bosses at 12.5% each.
- Both bosses count against the spawn cap. A one-body cap falls back to one unsplit boss.
  Twins are adjacent in the mid-wave queue and use different loaded entrances where possible,
  while respecting normal group and live-creature limits.
- Starting health is fixed in each spawn order, including when a runaway is requeued.
  Previews and announcements show both bosses and their fractional starting health.
- Synced `2 - Waves / TwinBossChance` setting: 0 disables, 1 guarantees twins when two fit.

## 0.12.0 (Ragnarök waves)

- Every fifth wave mixes up to three unlocked biomes. The newest available biome joins
  randomly selected older ones, each guaranteed a monster before the rest of the budget is
  balanced between them. Monsters keep the arena's shared faction.
- Boss waves take precedence. The usual budget, stars, difficulty scaling, spawn cap,
  gear progression and rewards still apply. Tiny budgets/caps fall back to ordinary waves.
- Synced `RagnarokEvery` (5; 0 disables) and `RagnarokBiomes` (3; range 2–8) settings.
- The HUD and announcements flag Ragnarök; wave previews and start announcements list its
  actual biomes. No rebuild or network-message format change is required.

## 0.11.0 (Fallen fighters' gallery)

- Fallen fighters watch the rest of the wave from an overlook above the armory, a bounded
  free camera, or a living teammate's follow camera. Bots can be followed too.
- Normal death and tombstones are preserved. Respawning resumes at the break or run end;
  a missing host heartbeat releases the gallery after six seconds of game time.
- Works with existing arenas without rebuilding. Keyboard/mouse controls appear while watching.

## 0.10.0 (Arena traps)

- **Traps:** the arena now has traps, and they hurt monsters and fighters alike. From wave 2,
  every wave has spike strips across the paths from the pens to the middle. On top of those,
  each wave gets fire vents and sweeping logs: one at first, and one more every three waves, up
  to four.
  - **Spike strips** stab whatever stands on them, once a second. Jump over them, or lead
    monsters across.
  - **Fire vents** smoulder for two seconds, then flare for two. Anything in the flames burns.
  - **Sweeping logs** turn on a post at knee height and knock down whatever they hit. Jump them,
    or roll through.
- A wave's traps appear, harmless, at the start of the break before it, so you can see where
  they are. They switch on three seconds after the wave starts. The break announces the coming
  wave's traps when they differ from the last wave's, and `arena status` lists them.
- Bosses take half damage from traps and aren't knocked down. The Golden Fuling is never hurt.
- `arena trap <spikes|vent|log|random|none>` adds a trap to the next wave, or keeps the dice's
  traps off it. On its own it lists the traps and how many come.
- New settings in `13 - Traps`: `Traps` (on), `FirstTrapWave` (2), `SpikeStrips` (2),
  `MaxTraps` (4), `MoreTrapsEvery` (3) and `TrapDamage` (1).

## 0.9.0 (Perks between waves)

- **Perks:** every wave you beat earns each player a perk pick. Between waves, press P to open
  the perk panel and take one of three perks. The offer stays until you pick, the next one comes
  up straight away, and picks you don't spend carry over. Perks last the rest of the run, keep
  through a reconnect, and go when the run ends. Bots don't take perks.
- Ten perks, each takeable a few times: Berserker (+10% damage to the arena's monsters),
  Thick Skin (8% less damage from them), Hearty (+15 health), Deep Lungs (+15 stamina), Second
  Wind (stamina back 20% faster), Featherweight (10% less stamina use), Fleet-footed (+5% jog and
  run speed), Bloodthirst (heal 4% of the damage you deal), Mending (1 health a second) and Eitr
  Well (+25 eitr, from the Mistlands waves on).
- **Curses pay in perks:** beating a wave with its curse challenge on gives everyone an extra
  pick on top of the treasure, and every curse on a beaten wave (harpooned included) has a 25%
  chance of paying off with one more pick for everyone. The HUD and the rune stone show the
  challenge's full reward.
- A run started past wave 1 begins with the picks the earlier waves would have earned.
- The HUD shows your picks to spend. `arena perks` lists your perks, picks, health, stamina and
  eitr, and the offer; `arena perk <1-3|name>` picks from the console. `arena status` and the
  end-of-run log list everyone's perks.
- Glass Cannon now doubles all of a hit's damage, including the plain damage that a few attacks
  deal, which it used to leave alone.
- New settings in `12 - Perks`: `Perks` (on), `PicksPerWave` (1), `ChallengePerkPicks` (1),
  `CursePerkChance` (0.25), and each player's own `PerkKey` (P).

## 0.8.0 (The curse challenge)

- **Curse challenge:** from wave 2, each break offers one extra curse on top of whatever the
  coming wave already has. Players vote at the rune stone (E to vote, E again to take it back).
  If more than half of the run's players who are alive at the arena are for it when the wave
  starts, the wave gets the curse; beat the wave and one extra treasure per fighter (bots count)
  goes in the spoils chest, or beside it if the chest is full. Not voting counts as no, and a
  tie fails, so nobody is cursed without agreeing to it. A solo player decides alone.
- The HUD shows the challenge, its reward and the votes during the break, and the reward to
  win during the wave. The rune stone shows the curse, what it does, the votes and how many it
  takes.
- Votes follow the players: someone who leaves, dies or disconnects loses their vote and no
  longer counts towards the majority; coming back means voting again. Votes from an earlier
  break, or that arrive after the wave has started, are ignored.
- The challenge only offers curses that could go on the wave (turned on in `9 - Curse list`,
  one weather at most, two fighters for Delicious and Musical Chairs). Cursing the wave by hand
  with `arena curse` calls the challenge off for that break.
- New settings in `8 - Curses`: `CurseVote` (on), `CurseVoteFirstWave` (2) and
  `CurseVoteTreasure` (1 per fighter).

## 0.7.0 (Rune stone, ready bell, treasure and five more curses)

- **Rune stone:** start a run without the console, on the difficulty displayed beside the
  armory gate. E starts, Shift+E cycles difficulties while idle, and Shift+E twice within five
  seconds ends an active run. The stone shows the arena's record for the selected difficulty.
- **Ready bell:** during a break, each living player can ring the bell by the gate. Once all
  have rung, the countdown shortens to five seconds (`3 - Timing / ReadySeconds`). Bots are
  always ready. The bell and HUD show how many players are ready.
- **Empty-arena warning:** living fighters outside the walls are warned before the run ends
  because nobody is left inside.
- **Sound and music:** a generated war horn at wave start and victory call at wave end; a bell
  sound when the ready bell is rung; biome music for the current wave and boss music on boss
  waves. `11 - Sound` has per-player `ArenaMusic`, `Horns` and `HornVolume` settings.
- **Golden Fuling:** a glowing gold treasure runner that flees and never attacks. From wave 2,
  it has a 25% chance to appear partway through a wave. Kill it within 30 seconds for bonus
  spoils; otherwise it escapes. It is not required to clear the wave and vanishes at wave end.
  The hoard has two items per fighter (at least three), with a 50% chance per item of upgraded
  gear. Tune its `Chance`, `FirstWave` and `Seconds` in `10 - Golden Fuling`.
- **Five more curses** bring the total to sixteen:
  - **Glass Cannon:** hits on fighters and arena creatures do double damage.
  - **Blackout:** dark night over the arena, with torches on the table before the wave.
  - **Mirror:** the world is mirrored horizontally while the HUD stays readable.
  - **Vampire:** fighters lose 1.5% of maximum health per second, down to 25%; hits on arena
    creatures heal the attacker by 33% of damage dealt.
  - **Floor is Lava:** every 18 seconds, ground contact burns for four seconds after a
    three-second warning. Jumping or standing on cover avoids it; monsters burn too.
  - Force them with `arena curse glass`, `dark`, `mirror`, `vampire` or `lava`. Each has its
    own switch in `9 - Curse list`. Blackout shares the one-weather-curse limit with Rain
    and Blizzard.
- **Upgrade:** run `arena rebuild` once in an older arena to add the rune stone and bell.
- **Roadmap:** the root `ROADMAP.md` records the next features in priority order and the
  ideas deferred from this feature pass.
- **Reliability:** validate nearby rune-stone and bell callers, recalculate readiness after
  disconnects, pay confirmed treasure kills before wave cleanup, release runner materials,
  clear Mirror on session reset, synchronize lava's grace period and darken Blackout at dawn
  and dusk as well as day and night.

## 0.6.0 (Harpoons, curses, Easy and the break room)

- **Harpooned waves:** chained waves are now called harpooned waves.
  - From wave 2, a wave is harpooned 33% of the time. Before, it was 25%.
  - The harpoon has its own dice, apart from the curses, so a wave can be both harpooned and
    cursed.
  - `arena chain` harpoons the next wave whatever the odds, and `arena chain none` takes it off.
- **Clothesline:** a chain swept into a monster knocks it down.
  - Run with the chain spread out between you and your partner, and sweep it into a monster.
  - The monster staggers, which means it takes double damage until it recovers. It's also
    pushed back and takes a little damage, credited to the nearer fighter.
  - Each part of the chain moves as fast as the partners either side of it. When you both run
    the same way, the whole chain sweeps; when only one of you runs, the half nearest them does.
  - The chain and the monster have to meet at 2 m/s or more, so jogging is enough. A monster
    running at the chain counts too, but a chain held still knocks nothing down.
  - Everyone sees a "CLOTHESLINE!" line in the corner.
  - The same monster can't be knocked down again for 2.5 seconds, or 8 seconds for a boss.
  - Settings: `Clothesline`, `ClotheslineSpeed` and `ClotheslineDamage` in `7 - Harpooned`.
- **Easy difficulty:** Easy waves have 60% of Normal's monsters, in smaller groups.
  - Start one with `arena start easy`, or make it the default with `arena difficulty easy`.
  - The new setting `2 - Waves / EasyWaveSize` sets the share.
  - Easy keeps its own arena record.
- **Curses:** a wave can now come with one of eleven curses.
  - From wave 2, a wave is cursed 66% of the time. You're told at the start of the
    intermission before it, and a cursed wave has a second curse 20% of the time.
  - The curses:
    - **Blizzard:** a snowstorm over the arena. Huddle by the braziers.
    - **Rain:** a thunderstorm that soaks everyone.
    - **Hiccups:** players and bots jump every few seconds, whatever they're doing.
    - **Drunk:** your walk wobbles from side to side.
    - **Butterfingers:** every 12 to 25 seconds you drop the weapon in your hands.
    - **Ice Rink:** everyone slides: slow to get going, slow to stop. Let go from a jog and you
      glide about 7 m.
    - **Moon Gravity:** slow falls and high jumps, with no fall damage.
    - **Yeet:** every hit pushes four times as hard and lifts its target off the ground.
    - **Delicious:** every monster goes for one fighter, and for another one when they fall.
    - **Musical Chairs:** every 30 seconds the fighters in the arena swap places, with a
      5-second warning.
    - **Gale:** a howling wind pushes everything in the arena along, monsters too. It comes
      slowly round the compass, in gusts, and the game's own wind blows with it.
  - Delicious and Musical Chairs only come up with two fighters or more. Bots count.
  - The weather curses only change the weather near the arena, and only one of them goes on a
    wave.
  - The HUD shows whether the wave is harpooned and who you're chained to. It also shows the
    curse, who smells delicious and when the next swap is. The "fighters standing" count now has
    its own line below that.
  - `arena curse <name>` curses the next wave whatever the odds. Use it twice for two curses.
    `arena curse random` picks one, `arena curse none` takes them off, and `arena curse` alone
    lists the curses and the odds.
- **Settings:**
  - `7 - Harpooned` replaces `7 - Chains`. It holds `HarpoonedChance`, `FirstHarpoonedWave`,
    `ChainLength` and the clothesline settings. `ChainedWaveChance` and `FirstChainedWave` are
    gone.
  - The new section `8 - Curses` holds `CurseChance`, `FirstCursedWave`, `DoubleCurseChance`,
    `MusicalChairsSeconds` and `IceSlide` (how slippery the ice is).
  - The new section `9 - Curse list` turns each curse on or off.
- **The break room:** you can get Rested between waves.
  - The armory now has a hearth, two rugs, a throne, a chair, a bench, two banners, a maypole
    and a jack-o-turnip.
  - The armory counts as a warm shelter even with no roof. Stay in it between waves and you get
    Resting, then Rested. The comfort pieces make Rested last longer.
  - Rain doesn't reach the armory, and the arena's fires no longer go out in rain or wind.
  - An arena built with an older version gets the new pieces with `arena rebuild`.
- **Weaker late bosses:** every boss from Bonemass on arrives with 25% of its health. Eikthyr
  and the Elder still arrive with 50%. The new setting `2 - Waves / LateBossHealth` sets it.
- **Meads against the boss:**
  - Before Bonemass's wave, the table has a Poison Resistance mead for every fighter.
  - Before Yagluth's and Fader's waves, it has a Fire Resistance barley wine for every fighter.
  - In each of the two waves before those, there's a 50% chance of them too
    (`4 - Armory / BossMeadChance`).
  - An announcement says when they're on the table, and `arena plan` shows them.
- **Longer breaks:** every intermission is now 90 seconds. Before, it was 60 seconds before
  wave 1 and 45 after that.
- **Fixes:**
  - Wild creatures no longer spawn in an arena or within 20 m of its walls.
  - Only creatures inside the walls join a wave. Before, wild ones that spawned just outside
    joined it, and the wave couldn't end until they wandered off.
  - Creatures that join a wave on their own, such as the Elder's roots and a Gjall's ticks, no
    longer count. They aren't in the monsters left, and they aren't kills. The wave is beaten when
    its own monsters are, and whatever joined it goes too. Before, the Elder's roots could double
    a boss wave's count and pad the kills as they died off on their own.
  - `MaxAlive` counts only a wave's own monsters, so a crowd of roots no longer holds back the
    next group.
  - `arena curse none` and `arena chain none` typed before a run or during a wave now keep the
    next wave clean. Before, they only cancelled a curse or harpoon you'd asked for, and the
    dice could still roll one. `arena curse none` followed by `arena curse <name>` gives the
    next wave only that curse.

## 0.5.0 (HUD, score screen, difficulty and magic)

- **Waves come out gradually:** a wave now leaves the pens in four groups, one after another,
  instead of four creatures every 3 seconds until it's all out.
  - The next group comes once the arena is down to a quarter of a group, or after 20 seconds,
    whichever is first.
  - Big groups come out of more than one pen.
  - The HUD shows when more are coming, and `arena plan` shows how many groups a wave comes in.
  - Settings `3 - Timing / GroupsPerWave`, `GroupInterval` and `NextGroupWhenLeft` replace
    `SpawnInterval` and `BatchSize`.
- **Difficulty:** runs are Normal or Hard.
  - Hard waves have 1.5 times as many creatures (`2 - Waves / HardWaveSize`, and its creature
    cap grows to match), in bigger groups.
  - Pick it with `arena start hard` (or `arena start 4 hard`), or set what runs start on with
    `arena difficulty hard` or `2 - Waves / Difficulty`.
  - The HUD and the score screen say when a run is on Hard.
  - Each arena keeps a separate record for each difficulty.

- **On-screen wave display:** during a run, a box at the top of the screen shows the wave and
  its biome (and the boss on boss waves). Below that it shows one of these:
  - the countdown to the next wave during an intermission
  - monsters left and kills during a wave
  - "Paused" when the host is too far from the arena to spawn the wave

  The last line shows who you're chained to, a warning that the next wave is chained, or how
  many fighters are still standing. Everyone near the arena sees it, not just the fighters.
- **Score screen:** when a run ends, a panel shows how it ended, the waves beaten, the kills and
  the time. It also has a table with each fighter's kills, damage dealt and deaths, bots
  included. It stays up for 30 seconds, steps aside while the menu, inventory or map is open,
  and `arena score` shows it again. Its lines are also printed in the console.
- **Arena record:** each arena remembers its best wave and who reached it, and the score
  screen says when a run beats it. The record is kept through `arena rebuild`. Only a run that
  started at wave 1 and skipped no wave can set it; the score screen says so for any other run.
- **Rejoining:** a fighter who drops out mid-run (a crash or a lost connection) and comes back
  into the world is taken back in. They return to the same station, with their own gear put aside
  again, and are sent to the armory. Gear they had from the run is lost, but their station
  restocks every round.
- **Magic from the Mistlands on:** the armory hands out a new staff in each gear step from the
  first Mistlands wave. In the Mistlands that's the Staff of Embers, then Frost, Protection and
  the Dead. The Ashlands and the Deep North have their own staves.
  - Each biome's mage armor comes with them: eitr-weave, Embla and the Deep North mage set with
    its cape.
  - The table adds two eitr foods per player on top of the usual food
    (`4 - Armory / EitrFoodsPerPlayer`), and eitr meads join the bonus meads and the spoils.
  - The food lists were checked against the game's own numbers: eitr foods that had been in
    the ordinary lists moved to the eitr list.
- **Late starts:** `arena start <wave>` hands out only the newest piece for each slot (the
  latest chest, the latest bow, the latest one-handed axe and so on) rather than every item
  since wave 1. Starting at wave 16 now gives about 16 pieces instead of about 70.
- Bots keep the armor piece with the most armor in each slot, so they leave mage robes on the
  rack. After a late start they carry their newest weapons, not their oldest.
- Creatures that get inside the walls during a wave without being spawned by it, such as a
  Gjall's ticks, now join the wave. They're counted, drop nothing and are removed when the run
  ends.
- Debug builds have a `gauntlethit [damage]` command that hits the nearest arena creature as if
  you'd struck it.

## 0.4.0 (run rules, chained waves and Bukeperries)

- **Your gear and skills are put aside for the run.** When a run starts, each player's
  inventory and skills are saved with their character. They go in empty-handed and every skill
  is raised to 100 (`6 - Fighters / SkillLevel`). When the run ends, what they carry is cleared
  and their own gear and skills come back exactly as they were.
  - That also happens if they quit or disconnect mid-run (the next time they play that
    character) or are dead when it ends (when they respawn).
  - `arena restore` gives back what a run put aside, in case it didn't come back on its own.
  - `6 - Fighters / PutGearAside` set to false lets players bring their own gear and keep what
    they take.
- **Death rules:**
  - A fighter who dies drops a tombstone as usual and respawns in the armory. During a wave they
    wait there behind the locked gate until it's beaten.
  - Players waiting in the armory during a wave don't count as fighting, so if everyone left in
    the arena falls, the run ends.
  - Tombstones and items dropped during a run are cleared when it ends, and when the next run
    starts.
- **Chained waves:** from wave 2 on, each wave has a 1 in 4 chance of being chained
  (`7 - Chains`).
  - It's announced at the start of the intermission before the wave.
  - When the wave starts, every fighter (bots too) is chained to the next in a line, with 8 m of
    chain drawn like a harpoon line. Within that it hangs slack.
  - Past its length it slows you and drags your partner after you, and about 3 m further it
    stops you.
  - A chain breaks when one end dies, and they all come off when the wave is beaten.
  - `arena chain` makes the next wave chained, whatever the odds.
- **Bukeperry barrel:** a barrel by the armory gate is topped up to three Bukeperries per fighter
  every round, so you can throw up your food and eat something else. It's emptied when a run
  ends. **Arenas built with 0.3.0 need an `arena rebuild` to get it.**
- Players are now sent to the armory reliably at the start of a run and after a respawn: the
  game turns a teleport down right after another one or a respawn, so it's retried until they
  arrive.

## 0.3.0 (bots, spoils and repairs)

- **Bots:** `arena bots <count>` adds AI Vikings to the next run. Each one takes a gear station
  of its own, so a run is planned and scaled as if that many more players had joined.
  - Bots are named (Astrid, Bjorn, Sigrid...) and wear their station's gear as it's handed out:
    armor, a cape, a shield and their newest melee weapons.
  - They fight the wave alongside you and wait at their station between waves.
  - A bot that falls comes back at the next intermission, healed and re-geared.
  - Bots can't block, dodge or drink meads. To make up for it they have more health than a
    player of the same biome and take half damage from creatures (`5 - Bots / BotDamageTaken`).
    Players and bots can't hurt each other.
  - The count lasts until you restart the game.
- **Repairs:** the armory now has a workbench, a forge, a black forge and a galdr table. All four
  work at level 4, need no roof and no fire. Every item the armory hands out can be repaired at
  one of them.
- **Spoils chest:** after every beaten wave, the chest in the armory fills with two random
  extras per fighter (`4 - Armory / SpoilsPerPlayer`). They are either one of the biome's other
  armor sets, odd weapons, bombs, arrows and meads, or a 2-3 star copy of the biome's gear.
  The chest is emptied when a run starts and when it ends.
- **More gear:** the armory now hands out a fuller kit per biome (capes, helmets, shields and a
  second weapon) and has gear for the Deep North tier, ending in the Deep North heavy armor
  and gold weapons. The table gets Deep North food, and the bonus meads include more kinds.
- `arena rebuild` rebuilds an existing arena in place with the current layout. **Arenas built
  with 0.2.0 need an `arena rebuild` to get the crafting stations and the chest.** The side
  gear stations moved slightly to make room.

## 0.2.0 (the round loop)

- `arena start [wave]` starts a run. Everyone standing in the arena or the armory takes part,
  up to one player per gear station. They're moved into the armory to gear up.
- Each round:
  - An intermission (60 s before wave 1, 45 s after that) with the armory gate open.
  - At the start of the wave the gate shuts and locks, and anyone still in the armory is put
    out in front of it.
  - The wave comes out of the four pens in groups.
  - Once every creature is dead, the gate opens, the armory restocks and the next
    intermission starts.
- The run ends when no fighter is left alive inside the walls for 10 s, or with `arena stop`.
  Its creatures are removed, the gate opens and the stations are emptied.
- The waves use HordeMode's creature roster and planner, in biome tiers of 3 waves: waves 1-3
  are the Meadows, 4-6 the Black Forest, and so on. Each tier's third wave is led by its boss
  (Eikthyr, The Elder, Bonemass, Moder, Yagluth, The Queen, Fader, then the Deep North's),
  who arrives with half health. Waves grow with every round and with every extra player.
- Arena creatures:
  - They are one faction, so a mixed wave fights you and not each other.
  - They drop no loot.
  - Arena bosses don't count as defeated for the world.
  - Creatures that get out of the walls go back to the pens.
- **The armory restocks** before every wave, one set per player:
  - Gear for the coming wave goes on each player's station: armor, capes, shields and spare
    weapons on the armor stand, weapons on the two wall hooks, and anything else on the floor.
    It starts with a club, then a troll hide cape and wooden shield, then troll armor, a stone
    axe and a bow, and climbs through the biomes up to the Ashlands. The Deep North tier has no
    gear yet.
  - Once a bow has been handed out, every restock adds 40 arrows of the current tier.
  - The table gets three different foods of the current biome per player, a healing mead each,
    and a chance of a bonus mead (stamina, poison or frost resistance, and more).
  - Food and gear left from the last restock is cleared away first. Restocked items on the
    table and floor are picked up with E rather than automatically, so one player can't sweep
    up everyone's food.
- New commands: `arena stop`, `arena skip` (end the intermission now, or abandon the wave),
  `arena status`, `arena plan [wave]` (that wave's creatures and gear), and `arena items [filter]`
  (item names, plus any armory item the game doesn't have).
- New config sections: `2 - Waves`, `3 - Timing` and `4 - Armory`.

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
