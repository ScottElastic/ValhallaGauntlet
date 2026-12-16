# Valhalla Gauntlet

An arena survival mode for Valheim. You and your friends hold an octagonal arena while wave
after wave of monsters pours through the gates. Some waves chain you all together, and some are
cursed: drunk, on ice, swapping places. Between waves, the armory restocks with better gear,
three dining tables fill with food and meads, and the break room gets you Rested.

**Version 1.6.3.** You can build the arena and run the gauntlet, for up to
ten players: waves, bosses, an armory that restocks gear, staves and food into each player's own
wardrobe, an obliterator each for what you don't want, stations to repair
your gear, a break room to rest in, a portal to it from wherever you like, bots to fill out your
team, harpooned waves, twenty-four curses and traps that hurt monsters as well as you. Fall in a wave and you watch the rest from the gallery.
Start at the rune stone, ring the ready bell to shorten breaks, pick a perk after every wave
you beat, vote to take on an extra curse for coins and more perks, and chase a Golden Fuling
for its coins. Spend coins on upgrading your gear at the armory's stations. Horns and biome music follow the waves. An on-screen display follows the
wave, and a score screen sums up the run. Choose a path at the start (warrior, archer or mage):
it decides your gear and leans your perks. Your own gear and skills are put aside for the run,
every skill starts at 25 and grows with each wave, and you get it all back when it ends.

Made for co-op: host the world from your own game and friends join it, or play on a dedicated
server (see [Dedicated servers](#dedicated-servers)).

**Upgrading an existing arena**

Arenas built in 1.6.0–1.6.2 work as they are. Rebuild once if you want the outside armory doors. Arenas built in 1.5.x or earlier require a rebuild.

End any active run and empty the arena containers first. Have the host or admin stand near the arena, press **F7** and choose **Arena Setup → Rebuild Nearby Arena** (or enter `arena rebuild` in the console) once. This replaces the pieces, levels and paves the ground again, keeps arena records and fits the double gate with outer hinges and turns wardrobes toward the aisle. Use 1.6.3 on the host, all clients and the dedicated server for the new doors.

## Quick start with friends

No console needed. The gauntlet panel opens by itself once per world on this device,
and **F7** opens it any time.

1. Everyone installs Valhalla Gauntlet in a fresh r2modman or Thunderstore Mod Manager profile.
   Accept its BepInEx and Jotunn dependencies, use matching mod versions, and choose **Start modded**.
2. The host selects a world, checks **Start Server** and sets a password. Friends join the host's game.
3. **Place the entrance portal first.** We recommend a clear spot beside the **world spawn stones**.
   After a wipe, Vikings without a bed respawn there and can walk straight back through the portal.
   The host or admin faces clear ground, presses **F7** and chooses **Create an Arena → Place Portal Here**.
   The entrance appears 4 m ahead. Leave it there. The portal links to the upstairs armory once you build.
4. Travel to open ground away from spawn. Keep over 40 m between the entrance and the nearest
   wall. Open setup with **F7**. **Preview Here** draws the walls around you, with the armory
   the way you face. **Find a Spot Near Me** searches within 64 m and marks a site with a beacon.
   Green means it fits. Red explains what to change.
5. Press **F7 → Build the Arena** and review the location before **Confirm Build**. Building
   permanently changes the terrain. Cancel to keep looking.
6. Take the portal and go downstairs, or walk in through the torchlit double doors under the
   **Armory** sign. **F7 → Join an Existing Arena → Mark It on My Map** marks both entrances.
   Go through the inner gate and turn right. Once everyone is inside, press **E** at the rune stone.
   Choose a path (**P**), take gear from your wardrobe, eat and ring the ready bell.

**Outside doors** close and lock when the run starts, including the first gear-up period,
breaks and secret rooms. They unlock when the run ends. The inner gate opens between waves.

**Stuck inside an unlinked arena?** Between runs, press **F7 → Leave Arena**. The game checks
for loaded, clear, dry ground outside the walls. If no spot is suitable, you stay put. Try
again nearer a wall or ask an admin outside to place an entrance. With a working link, leave
through the portal upstairs at the back of the armory.

[How far did you get?](https://github.com/ScottElastic/ValhallaGauntlet/discussions/17)
Share your highest wave, favorite curse or the last setup step that worked.

Everyone needs the same 1.6.x version. Friends who open the panel get **How to Play** and
**Join an Existing Arena**, which says where the portal and arena are and can mark them on the map.

The host's gameplay settings synchronize automatically. Friends don't need a copy of the world.
For a bug report, include the mod version, wave, active curses/perks, whether you were the host
or a guest, and `BepInEx/LogOutput.log` from the affected player's profile. Report problems on
[GitHub Issues](https://github.com/ScottElastic/ValhallaGauntlet/issues).

## Dedicated servers

Install Valhalla Gauntlet on the server too, the same version as the players. An admin builds the
entrance portal first, then the arena, from the gauntlet panel (F7) or with `arena portal`
then `arena build` in the console. Players who aren't admins see the panel without the setup buttons.

A dedicated server has no player of its own, so it can't run the gauntlet itself. Instead, whoever
starts a run at the rune stone leads it: their game runs the waves, the monsters and the armory,
the way a host's game would, and the server passes everything on. There's one run at a time;
once it's over, anyone can start the next. The settings are the server's.

- The leader should stay with the run: in the arena, the armory or the gallery. If they leave the
  game, the run ends for everyone, and everyone gets their own things back. The players' games
  nearby clear away whatever the run left behind.
- The rune stone changes the server's difficulty, between runs.
- From the console, only an admin can start a run. The commands for testing (`arena skip`,
  `arena curse`, `arena perk give` and the like) work for the run's leader, if they're an admin.

## The arena

Choose **Place Portal Here** near world spawn first. In the preview, face where you want
the armory. You can confirm a site found by the beacon from where you stand. If the site or
layout changes before confirmation, review the preview again. The console alternative is
`arena portal` near world spawn followed by `arena build` at the site. The console skips the confirmation
and builds around you immediately.

- A flat, paved stone octagon about 58 m across, with 12 m walls, marble columns with points on
  top and low walls for cover, and a brazier in every corner.
- Four walled pens on the diagonals, where the waves come from.
- The armory behind a double iron gate, 24 m wide: three long dining tables, a locker for each of up to
  ten players along its side walls (a wardrobe and an obliterator, with the player's name on
  them during a run), a barrel of Bukeperries, and a workbench, forge, black forge and galdr
  table for repairs. Look at the signs above each station for controls and prices.
  Use the forge for metal gear. At the black forge, press **Shift + E** between waves
  to buy and upgrade companions and ballistas. The armory doubles as a break room, with rugs, a throne, a chair, a bench, banners,
  a maypole and a jack-o-turnip.
- An upper floor over the armory, up the stairs at its back, with the portal out, so nobody
  steps through it by accident in the rush between waves.
- A rune stone and ready bell, one on either side of the armory gate, and four signs inside
  the gate that explain the curses: look at one for the details.

**Updating an older layout?** End the run and empty the arena containers. The host or admin
can then stand near the arena and use **F7 → Arena Setup → Rebuild Nearby Arena** twice or
`arena rebuild` to update it in place. Records and the outside portal carry over.

**No perching, no escaping.** During a wave, a player standing more than 3.5 m above the arena
floor (on a column, a wall or a pen) is pricked and pushed toward the
middle every second, through their armor. The low walls are fine to stand on. A fighter who goes
over the wall anyway (a Moon Gravity jump, a Yeet, a Gale) is put back in, facing the middle.
Valkyrie flight is exempt. An invisible dome keeps wave flyers, including Moder and drakes,
inside the walls. Moder stays inside during takeoff and landing too, including on twin waves. It rises to 32 m over the center of a standard arena and works in existing arenas.

**The portal.** Use **F7 → Arena Setup → Move Entrance Here** to relocate the outside
portal. Confirm the move and tell friends to update their map pins. Carry anything through
either way, including metal. The portals resist damage and renaming. Between runs the host or
admin can also move the entrance with `arena portal` or remove it with `arena portal remove`.

Nothing in the arena can be damaged or taken apart with the hammer, and its fires never go
out, not even in rain or wind. No wild creatures spawn inside it or within 20 m of its walls.
The build clears trees, rocks and ruins from the site, but it
won't build over anyone's buildings, landmarks such as dungeon entrances, near the world spawn
or a trader, in water, or where the ground inside the walls varies by more than 16 m.

## Running the gauntlet

Gather everyone in the arena or armory and use the **rune stone** by the armory gate. Press E
to start on the difficulty it shows, or Shift+E to cycle Easy, Normal and Hard. It also shows
the arena's best wave for the selected difficulty. Any player can use it; starting a run needs
no console or admin rights. During a run, Shift+E twice within five seconds ends it.

The host can still type `arena start` (or `arena start easy`, `arena start hard`). Everyone
in the arena or armory (up to one player per locker) is taken into the armory, with
their own gear and skills put aside for the run (see below). Then, round after round:

1. **Intermission.** The gate is open. Take your gear from your wardrobe (the one with your
   name on it), and put what you don't want in your obliterator (Shift+E on it, or its lever,
   destroys everything inside). Take food and meads from the
   table. Eat, drink, get ready. The next wave starts after
   120 seconds. Ring the **ready bell** by the gate when you are ready: once every living
   player has rung it, the countdown shortens to five seconds. Bots are always ready.
2. **The wave.** The gate shuts and stays locked, and anyone still inside the armory is put out
   in front of it. The wave comes out of the pens in four groups, one at a time. The next group
   comes once you've nearly cleared the last one, or after 20 seconds at most.
3. **Beaten.** When the last one dies, the gate opens, the armory restocks for the next wave
   and every player's wardrobe gets the same share of spoils.

Every three waves the monsters move up a biome: waves 1-3 are the Meadows, 4-6 the Black
Forest, 7-9 the Swamp, and so on. The third wave of each biome is led by its boss. Eikthyr arrives
with 100% of his usual health and each boss after him with 10 points less (the Elder 90%,
Bonemass 80% ... Kall 30%), all starting full. The game makes every monster tougher for each extra player nearby, but stops counting at
5 players and never counts bots, so a boss gets 25% more health for each fighter it leaves out
(2.25 times with ten players). Waves get bigger every round and with every extra player, and more of
a wave is out at once with more fighters: 20 for one, 3 more for each after (47 for ten).

### Secret portals

Beat wave **5, 10, 15, 20 or 25** and a swirling portal appears at the center during the next break.
Press **E** there to join. Everyone in the run must agree and stay near the portal. Press E again
or walk away to withdraw while waiting for friends. Ignore it or ring the bell to carry on as usual.
Skipping a wave earns no portal. Trials require `PutGearAside` so your own gold stays safe.

**All five portals have the same stakes.** A win gives everyone **10 coins and one perk pick**.
Losing every barrel or running out of time costs the team **all current run coins**, including
coins stashed in the arena. You keep your equipment, companions, ballistas and upgrades.
**A full party wipe ends the run**, including a solo death. You can enter with zero coins.

| After wave | Trial on Normal, solo |
| --- | --- |
| 5 | **The Boar Pit** brings 24 boars in three packs, eight each at zero, one and two stars. |
| 10 | **The Black Mire** slows you in tar. Kill three packs of four leeches, half with one star and half with two. |
| 15 | **Camp Raid** brings eight Dvergr in two groups. Defend six barrels, five hits each. |
| 20 | **Blood Oath** gives you 60 seconds to hold the platform for a total of 25 seconds. Fuling berserkers and trolls try to knock you off. |
| 25 | **The Last Light** gives you 30 seconds to light six circles in order and reach the center while wolves and fenrings chase you. |

Fight by torchlight in a smaller stone vault. More players and higher difficulty bring more foes.
In the raid, rush a Dvergr to draw its attention or intercept shots. A red glow means a barrel
has two hits or fewer left. Kill every raider with at least one barrel left to win.

In Blood Oath, one Viking on the platform lights it. Stepping off pauses the count.
Take turns or defend the holder. In The Last Light, run through the turquoise ring.
Each lit brazier turns orange. Any teammate can take the next one. After the sixth,
touch the center ring to win. Neither timed room requires killing the entire horde.

Only human fighters enter. Bots, forge animals and wall defenses stay upstairs. Save ultimates
for the numbered waves. A knockout sends you back to the armory with your gear. If a teammate
wins, you share the reward. If anyone survives, the same break resumes with at least
30 seconds left and the same gear, traps and curse vote. Each portal opens just once.
Perk rewards require perks to be enabled.

### Wave variants

**Twin bosses.** Each boss wave has a 25% chance to bring two copies of its boss, splitting
the boss's health between them: two Eikthyrs with 50% each, two Elders with 45%, two
Bonemasses with 40%, and so on. The pair shares the normal boss budget, and both count toward
the wave's spawn cap. A cap that fits only one boss keeps the single boss at its usual health.
The wave's announcement and `arena plan 3` show the boss count and starting health.

Twins sit together in the mid-wave spawn queue, using separate pen mouths where possible.
They follow the normal group and live-creature limits, so a small group or a full arena can
stagger their arrivals. Both must die, along with the escort, before the wave ends. Set
`2 - Waves / TwinBossChance` to 0 for single bosses or 1 to guarantee twins when two fit.
Custom `BossHealth` and `BossHealthDropPerBoss` values are divided in the same way, and can go up to
5 (five times the usual). A boss's most health is set to its share and it starts full; its
damage and abilities keep the game's rules.

**Ragnarök waves.** Every fifth wave mixes monsters from up to three unlocked biomes, starting
once the Black Forest tier is available. Boss waves keep their slots: with default settings,
waves 5 and 10 are Ragnarök, wave 15 remains a boss wave, and waves 20 and 25 are Ragnarök.
The newest available biome always takes part, joined by randomly chosen older biomes. Each
selected biome gets at least one monster, then the wave balances its spawn budget between them.
The monsters fight together against you.

Ragnarök uses the wave's usual budget, stars, difficulty scaling and spawn cap. Gear, spoils,
perks and music follow the normal biome progression. The HUD and break announcement flag the
coming Ragnarök; its starting announcement and `arena plan 10` list the actual biome mixture.
Use `2 - Waves / RagnarokEvery` to change the interval (0 disables it), and `RagnarokBiomes`
to choose between two and eight biomes. If the budget or cap cannot fit two biomes, the planner
falls back to an ordinary wave.

**Monster traits.** From wave 4, each non-boss wave monster has a chance of a random trait: 20%
on wave 4, climbing two percentage points a wave through wave 20. From wave 10, a monster
that gets one has a 25% chance of a second, different one. Over waves 21–30, these chances
climb to 90% and 50%. The base roll for each star rises from 60% to 85% over the same period.
The planner adds up to 20% to the budget to cover the extra stars. The spawn cap stays the same.
The traits appear beside the monster's name,
and the wave announcement lists how many have each trait:

| Trait | Effect |
| --- | --- |
| Fast | Moves 30% faster, including swimming and flying. Attack animations keep their usual speed. |
| Armored | Takes 30% less damage, including damage over time and traps. |
| Explosive | Leaves an orange 4 m warning ring when killed. After 1.25 seconds the ring disappears in a visible explosion. Fighters inside take an armor-piercing burst of 20 damage in the Meadows, +10 per creature biome tier. Dodge or move away; walls and the armory protect you. |
| Vampiric | Heals for 25% of direct health damage dealt to a fighter, after mitigation. Blocked damage, overkill and later damage-over-time ticks do not pay extra healing. |
| Giant | 30% bigger, with 75% more health. |
| Regenerating | Heals 3% of its health every second (you'll see the green numbers). Burst it down. |
| Fiery | Glows like embers. Its hits carry 30% more as fire, which sets you burning. A fire resistance mead helps. |
| Unstoppable | Hits don't push it back or stagger it, so it keeps coming. |
| Vomiting | Spits a fan of three Growth tar shots at a nearby fighter every 8–12 seconds when it has a clear shot. Dodge, block or get behind cover. |

The **Fast Horde, Armored Horde, Explosive Horde, Vampiric Horde and Vomiting Horde** curses guarantee their
trait on every non-boss monster in that wave. They can be rolled normally, offered in the
curse challenge vote, or forced with `arena curse fast`, `armored`, `explosive`, `leech` or `vomiting`.
The original `vampire`/`vampiric` command still means the player Vampire curse; use `leech`
or `vampirichorde` for the monster curse. Horde curses earn the usual curse rewards.
They're the strongest curses, so with **Seeing Stars** they can't be rolled or offered in the
vote before wave 7, and a wave gets one of them at most (`8 - Curses / FirstHordeCurseWave`).
`arena curse` still adds any of them.

Traits from curses combine with the random ones (one, or two from wave 10); duplicates never stack.
Bosses (including twins), summoned/adopted creatures, bots and the Golden Fuling never gain
traits. A burst hurts fighters, not other monsters or structures, and pending bursts vanish
when the wave ends. Players outside the run are unaffected by bursts.

`14 - Monster traits / Chance` sets the random chance on `FirstWave` (0 disables random traits),
`ChancePerWave` and `MaxChance` how it climbs, and `SecondTraitWave` and `SecondTraitChance` the
second trait. Horde curses work even with random traits off or before that wave.
Their five switches in `9 - Curse list` control random curse/vote eligibility as usual.
`arena plan` shows sample trait tags, including guaranteed traits already set for the current
intermission.

Some monsters bring company: the Elder raises roots, and a Gjall spits out ticks. They fight
for the wave, but they aren't counted: not in the monsters left, and not as kills. The wave is
beaten when its own monsters are, and whatever company is left goes with it.

**Difficulty.** A run is on Easy, Normal or Hard. Easy waves have 60% of Normal's monsters
(`2 - Waves / EasyWaveSize`), in smaller groups. Hard waves have one and a half times as many
(`2 - Waves / HardWaveSize`), in bigger groups. Pick it when you start (`arena start easy`,
`arena start 4 hard`), or set what runs start on with `arena difficulty easy`. Each arena keeps
a separate record for each difficulty.

The run ends when nobody is left fighting inside the walls for ten seconds, when the host
types `arena stop`, or when a player ends it at the rune stone. Living fighters who have left
the arena get a warning so they can return before that countdown runs out.

**On screen.** During a run, a box at the top of the screen shows the wave and its biome. Under
that is the countdown to the next wave and the ready count, or the monsters left and your kills. Below that you see
whether the next wave is harpooned or cursed during an intermission. During a wave you see who
you're chained to, the curse, who smells delicious and when the next swap is. The last line
shows how many fighters are still standing when some are down. When you have perk picks to
spend, a yellow line says how many and which key opens the perk panel.

**The score.** When the run ends, a score screen shows the waves beaten, the kills, the time,
and each fighter's kills, damage and deaths. Each arena keeps its best wave and who reached it,
and the score screen tells you when you beat it. Only a run that started at wave 1 and skipped
no wave can set the record. Every player can close it with Left Shift (after its first second)
or wait 30 s for it to go; `arena score` brings it back.

**Dropped out?** If your game crashes or you lose your connection mid-run, come back into the
world and you're taken back into the run, in the armory. Any gear you had from the run
is gone, but your wardrobe restocks every round.

**Your gear and skills.** When a run starts, everything you carry and your skills are put
aside, saved with your character. You go in empty-handed and fight with what the armory hands
out. Every skill is 25 for the first wave and 5 higher with each wave after it, up to 100, and
your inventory has a fifth row for the run. When the run ends,
whatever you're carrying is cleared and you get your own gear and skills back exactly as they
were. That happens even if you quit or lose your connection mid-run: you get them back the next
time you play that character. If something ever goes wrong, `arena restore` gives back what a run put aside.

**Your path.** At the start of a run the perk panel opens on three paths, and each player chooses
one for the whole run (P brings the panel back, or type `arena path warrior|archer|mage`). The
bell waits until you've chosen; whoever hasn't by the 10-second warning is a Warrior.

- **Warrior:** each biome's heaviest armor, its melee weapons, shields and a backup bow with 20 arrows per wave by default.
- **Archer:** each biome's bow, a knife, lighter armor, and arrows in your wardrobe every wave. In the Plains, choose between upgraded Fenris and a full lox set.
- **Mage:** a staff from the very first wave, robes and a knife, and eitr food in your wardrobe every
  wave. Each biome rolls fire or frost. In the Meadows you also get the **Rock Slinger**. The Ashlands lightning staff stays in the kit, and the Deep North adds Lightning Strike.

Your path's perks come up three times as often as any other of their tier, and each path has
perks of its own that only it is offered (see the table below). From wave 10 your ultimate comes
from your path too. You choose another at wave 20 (see Ultimates below).

**Dying.** You drop a tombstone where you fall, like anywhere else, with the run's gear in it.
During a wave you watch from the **fallen fighters' gallery**, an overlook above the armory:

- **1:** return to the gallery seat.
- **2:** free camera. Mouse to look, WASD to fly, Q/E down/up, Shift to move faster.
- **3 or Tab:** follow the next living teammate, including bots. Mouse to orbit them.
- **4** cycles through unoccupied ballistas. The host gives each seat to the first fighter who requests it. Aim with the mouse and **left-click** or press **Space** to fire a single bolt. You can shoot anywhere in the firing arc, including ahead of moving targets. The crosshair turns gray during the three-second reload. Switch mounts or leave the ballista view with **1**, **2** or **3** to restore automatic targeting.

The free camera stays near the arena and stops at walls. If a followed fighter dies, disconnects
or leaves the loaded area, the camera switches to another teammate, or returns to the seat.
Camera keys pause while menus, chat or the console are open. These are keyboard/mouse controls.

You stay dead while watching. At the next break, normal respawning resumes and you return to
the armory to gear up or fetch your tombstone. Deaths between waves respawn normally. If nobody
is left fighting, the run ends. Everyone respawns at their bed or, without one, at world spawn.
Watching cannot keep a run alive.
Stopping or skipping the wave also releases the gallery. Tombstones and anything dropped during
the run are cleared away when it ends.

**Harpooned waves.** From wave 2 on, a wave is harpooned half the time (by default). You're
told at the start of the intermission before it. When the wave starts, the fighters are chained
in pairs (three in a line if there's an odd number), new pairs each time, with 8 m of chain. Within that the chain hangs slack. Pull further and it
slows you down and drags your partner after you. A few metres past its length it stops you. A
chain breaks only when one end dies, and they all come off when the wave is beaten. Chains need
at least two fighters, and bots count.

**Clothesline!** The chain is a weapon too. Run with it spread out between you and your partner,
and sweep it into a monster: it's knocked down. It staggers, which means it takes double damage
until it gets up, and it's pushed back and takes a little damage. Each part of the chain moves
as fast as the two of you either side of it. Run the same way together and the whole chain
sweeps; if only you run, the half nearest you does. A jog is enough, and a monster charging at
the chain makes it easier, but a chain held still knocks nothing down. The same monster can't be
knocked down again for a few seconds, and bosses take longer.

**Curses.** A wave gets a curse from wave 2 by default. The chance of a second is 33%, or
66.5% when an environmental curse such as Rain comes first. By wave 30 these odds rise to
49.75% and 83.25%. Each eligible horde curse carries 2.5 times its original weight by wave 30,
including in challenge votes. Only one horde curse can roll per wave. The harpoon and the curses are rolled apart, so a wave can
be both. You're told at the start of the intermission before it, and the curse lifts when the
wave is beaten. The four signs inside the armory gate explain them: how curses come and the
challenge vote, then the weather and world curses, the fighter curses and the Horde curses, each
with the coming wave's marked.

| Curse | What happens |
| --- | --- |
| Blizzard | A snowstorm over the arena. You freeze unless you stand by a brazier or have frost resistance. |
| Rain | A thunderstorm over the arena that soaks everyone. |
| Hiccups | Players and bots jump every few seconds. These forced jumps cost no stamina. |
| Drunk | Your walk wobbles from side to side. |
| Butterfingers | Every 12 to 25 seconds you drop the weapon in your hands. Pick it up quick. |
| Ice Rink | Everyone slides: slow to get going, slow to stop. Let go from a jog and you glide about 7 m. |
| When did it snow? | Fresh Deep North snow slows you and the horde by 40%. Run in someone else’s tracks for full speed. |
| Moon Gravity | Slow falls and high jumps, with no fall damage. The lift stops 4 m below the top of the walls. |
| Yeet | Every hit pushes four times as hard and lifts its target off the ground. Monsters too. |
| Delicious | One fighter smells delicious and every monster goes for them. When they fall, it's the next one's turn. |
| Musical Chairs | Every 30 seconds the fighters in the arena swap places. You get a 5-second warning. |
| Gale | A howling wind pushes everyone along, monsters too: walk into it and you barely move, run with it and you fly. It comes slowly round the compass, so it's in your face, then at your back, then from the side. |
| Glass Cannon | Hits on fighters and arena creatures do double damage. |
| Blackout | A dark night falls over the arena. Use the braziers, or take a torch from the table before the wave. |
| Mirror | The world is mirrored left to right, so turning and strafing feel reversed. Nameplates follow their characters and text stays readable. |
| Vampire | Fighters lose 1.5% of maximum health per second, down to a quarter of it. Hits on arena creatures heal the attacker by 33% of the damage dealt. |
| Floor is Lava | Every 18 seconds, glowing cracks give you 3 seconds to get off the ground before the arena and pen floors turn molten for 4 seconds. The first eruption comes 9 to 27 seconds into the wave. The HUD counts down to each one. The armory stays safe. Anything standing on the ground (the terrain) takes fire damage twice a second, monsters too, and armor doesn't soften it. Jump, or stand on something built: a low wall, a step. |
| Polymorph | Every 20 seconds, every fighter (bots too) turns into a neck, a chicken or a boar for 3 seconds, a different one each time. You can still run, but you can't attack or block. The HUD counts down to it. |
| Seeing Stars | Every wave monster has one more star than it would have: a 2-star one has 3. Bosses are exempt. |
| Fast Horde | Every monster in the wave is Fast (see Monster traits above). Bosses aren't. |
| Armored Horde | Every monster in the wave is Armored. Bosses aren't. |
| Explosive Horde | Every monster in the wave is Explosive. Bosses aren't. |
| Vomiting Horde | Every regular wave monster spits Growth tar. Bosses and summons are exempt. |
| Vampiric Horde | Every monster in the wave is Vampiric. Bosses aren't. |

Delicious and Musical Chairs only come up with at least two fighters, and bots count.
`9 - Curse list` in the config turns any curse off, and the host can curse the next wave with
`arena curse <name>`. Short names work too: `ice`, `moon`, `chairs`, `glass`, `dark`, `lava`
and `vampire`, and `fast`, `armored`, `explosive`, `leech` and `vomiting` for the Horde curses.
Blizzard, Rain and Blackout cannot share the same wave.
Use `arena curse snow` for deep snow. It can't share the floor with Ice Rink or Floor is Lava.
Tracks last for the wave. Each client draws them from the footsteps it sees.

**The curse challenge.** From wave 2 on, every break also offers one extra curse on top of the
coming wave's own, announced with the rest of the wave and shown on the HUD. Want it? Use the
rune stone by the gate (E) to vote for it, and E again to take your vote back. If more than half
of the run's players who are alive at the arena are for it when the wave starts, the wave gets
the curse too, and beating the wave gives every player 10 coins and an extra perk pick. Not voting counts as no and a tie
fails, so nobody is cursed without agreeing to it. Playing alone, it's your call. Leaving the
arena, dying or disconnecting takes your vote with you.

**Perks.** Every wave you beat earns each player a perk pick. Between waves, press P to open the
perk panel and pick one of three perks; it stays on offer until you pick, and the next three
come up as soon as you do. Picks you don't spend carry over to later breaks. Perks last the rest
of the run and go when it ends; bots don't take them. Each perk can be taken a few times.

Perks come in four tiers, shown by the colour of their card. Common perks (grey) make a number
bigger; Rare (blue), Epic (purple) and Legendary (gold) ones change how you fight. Each card
offered is Common 55% of the time, Rare 24%, Epic 15.5% and Legendary 5.5% at first, and the rarer
tiers come up more as the run goes on: by wave 20 it's 42.5%, 27%, 19.5% and 11%. A tier you've
taken everything from gives its share to the others. Within a tier, a perk of your own path is
three times as likely as any other (`12 - Perks / PathPerkWeight`). Lucky tips your own odds
towards the rarer tiers.

| Perk | Tier | Each time you take it | Most times |
| --- | --- | --- | --- |
| Berserker | Common | +10% damage to the arena's monsters | 5 |
| Thick Skin | Common | 8% less damage from the arena's monsters | 4 |
| Hearty | Common | +15 health | 5 |
| Deep Lungs | Common | +15 stamina | 5 |
| Second Wind | Common | Stamina comes back 20% faster | 5 |
| Featherweight | Common | Everything costs 10% less stamina | 4 |
| Fleet-footed | Common | +5% jog and run speed | 4 |
| Bloodthirst | Epic | Heal 4% of the damage you deal to the arena's monsters | 2 |
| Mending | Common | Heal 1 health a second | 3 |
| Eitr Well | Common | +25 eitr (offered from the Mistlands waves on, and from the start to mages) | 4 |
| Lucky | Rare | +10% weight for Rare, Epic and Legendary cards in your own offers | 5 |
| All-rounder | Common | +10 to every skill, even past 100, for the run; your own skills are untouched | 5 |
| Arcane Reserve | Common | +10% eitr, food and Eitr Well included (Mistlands on, or from the start for mages) | 4 |
| Spell Saver | Common | 10% less eitr spent (Mistlands on, or from the start for mages) | 4 |
| Iron Hide | Common | +5 armor | 4 |
| Frostbite | Rare | Your hits deal 15% more as frost, which slows monsters down | 3 |
| Venom | Rare | Your hits deal 25% more as poison, which hurts over time | 3 |
| Firebrand | Rare | Your hits deal 20% more as fire, which sets monsters burning | 3 |
| Thorns | Rare | Monsters that hit you take 20% of the hit back | 3 |
| Executioner | Rare | +30% damage to monsters under 30% health | 3 |
| Shield Slam | Rare | A perfect parry knocks down every monster around you (4.5 m, +1.5 m a step) and deals 40% of the parried hit | 3 |
| Battle Cry | Rare | Your kills give you and fighters within 15 m 20 stamina and +10% damage for 6 s | 3 |
| Chain Lightning | Epic | Your hits arc to one more monster nearby (two at first), each struck for 30% of the hit as lightning | 3 |
| Yeeter | Rare | 20% of your hits launch their target into the air (not bosses) | 3 |
| Valkyrie Wings | Epic | Jump once more in the air | 2 |
| Corpse Blast | Legendary | Monsters you kill explode, dealing 25% of their health to monsters within 4 m | 3 |
| Splitting Shot | Legendary | Your arrows and bolts split: two more arrows, fanned out | 2 |
| Jotunn's Blood | Epic | Grow 30% bigger: +50 health and 25% more reach, but 8% slower | 1 |
| Wolf Pack | Epic | A tame wolf fights beside you every wave, tougher in later biomes; no loot | 2 |
| Loki's Trick | Epic | 5% chance per stack per direct damaging hit to turn a monster for up to 10 s. Excludes bosses and the last enemy. The 30 s cooldown per monster is shared by all players. | 3 |
| Polymorph | Legendary | 5% chance per stack per direct damaging hit to turn a monster into a chicken for 10 s; keeps health, no loot, separate 30 s cooldown per monster (not bosses) | 3 |
| Undying | Legendary | Survive one killing blow per wave at 1 HP. Clear poison, burning, spirit, frost, lightning and tar and become immune for 2 seconds. | 1 |
| First Blood | Rare | +20% damage against monsters at 80% health or higher | 2 |
| Last Stand | Epic | Take 15% less direct monster damage when at 35% health or lower | 2 |
| Thunderhead | Legendary | Every 6 seconds, the next direct hit deals 75% extra lightning damage | 1 |
| Bulwark (warrior) | Common | Blocking costs 15% less stamina | 4 |
| Juggernaut (warrior) | Rare | Monsters' hits stagger you and knock you back 40% less | 2 |
| Cleave (warrior) | Epic | Your melee hits also strike every other monster within 3 m of the one you hit, for 25% of the hit | 3 |
| Deadeye (archer) | Common | +8% damage with bows and crossbows | 5 |
| Quickdraw (archer) | Rare | Bows draw 15% faster | 3 |
| Pinning Shot (archer) | Epic | Your arrows and bolts gain 100% stagger and 10% frost damage per rank | 3 |
| Spellweaver (mage) | Common | +8% damage with staves | 5 |
| Arcane Flow (mage) | Rare | Eitr comes back 20% faster | 4 |
| Soul Siphon (mage) | Epic | Your staves' hits give you back 5% of their damage as eitr | 3 |
| Split Cast (mage) | Epic | Each elemental staff projectile splits into two, then three at rank II. Each deals 75% damage, with no extra eitr cost. | 2 |

The last ten are their path's own, offered only on it. Of the rest, Berserker, Thick Skin, Hearty,
Bloodthirst, Thorns, Executioner, Shield Slam, Battle Cry, Yeeter, Iron Hide and Jotunn's Blood are the
warrior's; Featherweight, Fleet-footed, Venom, Valkyrie Wings and Splitting Shot the archer's; and
Eitr Well, Frostbite, Firebrand, Chain Lightning, Corpse Blast, Loki's Trick, Polymorph, Spell Saver and Arcane Reserve the mage's. First Blood, Last Stand and Thunderhead have equal weight across paths.

**Ultimates.** Before wave 10, open **P** and choose your first ultimate from your path.
Before wave 20, choose a different one from that path. Both stay with you for the run.
Late starts offer all unlocked choices in order once you've chosen a path. Bots get neither.

Press **R** and **F** in combat. Each slot has one use per numbered wave. The HUD by your
stamina bar tracks each separately. R takes over from holstering in the arena. F replaces
Forsaken power during wave combat in the arena once you have a second ultimate. Both keys can
be changed locally. A cast that has no valid target leaves the charge ready.

**Ultimate ranks.** Only Valkyrie, Call of the Einherjar, Huginn's Mark, Loki's Ambush and Surtr's Ring scale. They gain ranks on waves **10, 13, 16, 19, 22 and 25**.
Starting at a later wave gives you its rank immediately. The first rank comes at `FirstWave`,
then you gain one every `WavesPerTier` waves until rank 6. You keep all your perk picks.
The HUD shows a rank only for these five powers. Type `arena ult` for the current numbers. The table shows rank 1 → rank 6.

Look for ravens above Huginn's targets, ice cracking before a thaw, and feathers falling
during Valkyrie's last two seconds. A gold rune behind your shoulder means Undying is ready. A green horned helmet means a monster fights for you. When it flickers, stand back.
Twin bosses have Sun and Moon markings so you can call out which one to focus on.

| Path | Ultimate | What it does |
| --- | --- | --- |
| Warrior | Berserker | For 14 s your stamina never runs out and you heal 5% of your health every second |
| Warrior | Berserk Shout | A roar that flings every monster in the arena away from you, to land by the wall behind it (bosses are shoved back). Marks them for 5 s, doubling damage taken (+50% for bosses) |
| Warrior | Skjaldborg | A shield wall: you and every player within 15 m take 75% less damage for 12 s |
| Warrior | Gjallarhorn | Heimdall's horn: every fighter in the arena goes berserk for 9 s, with endless stamina and fast healing. Only offered with another player in the run |
| Warrior | Call of the Einherjar | Four draugr fight for 25 s each. Each has 650 → 1,275 HP and deals 1.25× → 2.5× its usual damage. They start with one star and get a second at rank 3 |
| Warrior | TrollHeim | For 10 s you're a two-star troll carrying a log, nearly twice your size, unhurt by anything, hitting 50% harder, and every hit knocks its target and the monsters round it flat |
| Archer | Ginnungagap | The void pulls every monster in the arena into a heap a few metres in front of you (bosses are dragged closer). Marks them for 5 s, doubling damage taken (+50% for bosses) |
| Archer | Gleipnir | The biggest monster in the arena, boss or not, is bound in chains for 12 s and unable to move or attack |
| Archer | Huginn's Mark | Odin's ravens mark the 3 → 5 monsters with the most health left. For 15 s they take double damage from everything (bosses 50% more), and their names say MARKED |
| Archer | Valkyrie | Fly for 10 → 12.5 s. Jump to rise, crouch to sink. You can't fly out over the walls or higher than 12 m, and the landing never hurts |
| Archer | Loki's Ambush | Spectral arrows pin the 4 → 6 strongest targets for 4 s and deal 55% of max health before modifiers. Bosses take 8% and are pinned for 2 s. |
| Mage | Fimbulwinter | Every monster in the arena freezes solid for 5 s (bosses for 2.5 s) and can't move or attack |
| Mage | Hel's Bargain | The first friend to fall this wave comes back at their tombstone, untouchable for 8 s to grab their gear. Hel takes 30% of your current health for it. Only offered with another player in the run |
| Mage | Thor's Wrath | Lightning strikes every monster in the arena three times, a second apart, each strike for 12% of its maximum health (4% on bosses) |
| Mage | Mana Hoarder | Your staffs cast for free for 16 s |
| Mage | Surtr's Ring | A ring of fire with a 10 → 11 m radius follows you for 12 s. Every monster inside burns each second (4% of its health, 1% for bosses, and the burning on top) |
| Mage | Rune of Unbinding | This wave's curses lift and its traps go harmless for 30 s, then come back. Monsters a Horde curse changed stay changed. Not spent on a wave with no curse or trap |

Frost, fire, poison and lightning go through the monsters' own resistances: frost does little to
the Deep North's creatures, fire nothing to the Ashlands', and poison nothing to skeletons or
Bonemass. A perk's own hits (an arc, a blast, thorns) don't set off other perks, so nothing
chains forever, though a Corpse Blast kill does blow up in turn. Lightning arc kills cannot
trigger Corpse Blast or Battle Cry either; they still count toward your score.

Lucky multiplies each non-Common weight by 1.1 per first stack, adding another 0.1 per stack
(up to 1.5); these are relative weights, not percentage points. With all tiers available,
five stacks raise the first offers' combined Rare-or-better chance from 45% to about 55%.
Luck applies before the challenge tier boost and never rerolls an offer already shown.

Polymorph keeps the monster's wave slot and remaining health. A killed chicken stays dead;
a surviving one becomes its original monster again after 10 seconds. Monster traits pause
in chicken form and return afterward. Bosses, allies, summons and the Golden Fuling are exempt.
All-rounder adds up to 50 to every skill (past 100 too, late in a run), and extends
combat damage rolls above 100; individual movement/cost formulas retain their vanilla caps.
Arcane Reserve scales food eitr plus Eitr Well; Spell Saver discounts both cast
affordability checks and the eitr actually spent.

Curses pay in perks too. Beat a wave with its curse challenge on and everyone gets an extra
pick, and that pick's offer comes a tier better: every card that would have been Common is Rare,
Rare is Epic, and Epic is Legendary. Every curse on a beaten wave, harpooned included, also has a
25% chance to pay off with one more pick for everyone. A run started past wave 1 begins with the picks the waves before it
would have earned. `arena perks` lists yours and what's on offer, and `arena perk 2` or
`arena perk berserker` picks from the console.

On the first launch of 0.24.0, the old default tier odds move to these. Odds you've changed
are kept. Use the same version on every player's machine.

**Traps.** From wave 2 on, the arena has traps, and they hurt monsters as much as fighters.
Every wave has two spike strips across the paths from the pens to the middle. Each wave also
gets fire vents, sweeping logs and lava pools: one at first, then one more every three waves, up to four.

| Trap | What it does | How to handle it |
| --- | --- | --- |
| Spike strip | Stabs whatever stands on it, once a second. | Jump over it, or lead monsters across it. |
| Fire vent | Smoulders for two seconds, then flares for two. Anything in the flames burns. | Step out when it smokes. |
| Sweeping log | A log on a post that turns at knee height and knocks down whatever it hits. | Jump it, or roll through it. |
| Lava pool | A 4.4 m pool of Ashlands lava with a dark rock rim. It bubbles and burns twice a second when armed. | Go round it, and lead monsters through it. |

A wave's traps appear, harmless, at the start of the break before it, so you can plan around
them. They switch on three seconds after the wave starts and go when it ends. Bosses take half
damage and aren't knocked down; the Golden Fuling is never hurt. Armor doesn't soften a trap,
though resistances (a fire resistance mead against a vent, say) still count. The log's post is
solid; the rest you can walk into, and get hurt. The host can add a trap with
`arena trap vent` or clear them with `arena trap none`.

**Black forge shop.** Between waves, alternate-use the arena black forge (Shift+E with
default keyboard controls) to open a menu. Choose a tame wolf for **30 gold coins**,
an asksvin for **45**, a moose for **60**, or a wall ballista for **30**. Normal use still
opens crafting. Purchases require personal gear to be put aside.

A **companion star** (**10 coins**) gives your companion one more star, up
to two, as the game's own starred creatures have: each star adds its own health again and half
its damage (one star: twice the health, 1.5x the damage; two: three times, twice). A companion
that's out gets it at once, with its health filled; one that was killed comes back with it.

Forge companions and Wolf Pack wolves have a ghostly sea-green appearance, including
those belonging to teammates. Monsters turned by Loki's Trick share that look only while
they fight for you. Watch for the flickering horns as the charm wears off.

Companions wait inside the arena and join each wave. They seek out nearby wave enemies
and follow their buyer when they have no target. They return at full health each break, even after being killed.
They disappear when the run ends. They remain fed, drop no loot, cannot breed, and
cannot damage players or other tame allies. Each fighter can buy one companion at a time across all species.
It keeps its slot while waiting to come back. Wolf Pack and ultimate summons are separate. To make room
for a different one, look at your own companion and press **Shift+E twice**: it leaves for
good, with no coins back, and its place is free for another purchase.

Each animal is sold from two biomes before its home: **wolves from the Black Forest** (home:
the Mountains), **asksvin from the Plains** (the Ashlands) and **moose from the Mistlands**
(the Deep North). Up to its home it has its own strength; for each biome after that it has
**50% more health and damage**, compounding, so a wolf bought early still holds its own later
(`4 - Armory / CompanionGrowth`; 0 turns the growth off). Ballistas are sold from the start,
and their bolts hit harder each wave through wave 36.

There are four shared wall mounts; each ballista is unbreakable, has unlimited ammunition,
and lasts until the run ends. It fires only at wave enemies.
**Tempered bolts** cost **20 coins** per team rank once you have a ballista.
Base pierce damage starts at 25 and grows by 7 per wave through wave 36. The first rank adds
25% of base damage and the second brings the total bonus to 50%, rounded down. Both apply to
existing ballistas and new ones. At wave 20 that's 158, 197 or 237 damage per bolt.
The host can change prices and companion limits under `4 - Armory`; a price of zero
disables that offer. All players need 1.6.x.

**Golden Fuling.** From wave 2 on, each wave has a 25% chance of a glowing gold Fuling appearing
partway through. It runs away from fighters and never attacks. Kill it within 30 seconds and
every player gets 15 coins from its hoard. It is separate from the wave's required monsters; it
vanishes if its time runs out or the wave ends first.

**Sound and music.** A war horn marks each wave's start, and a victory call marks its defeat.
Near the arena during a run, music follows the wave's biome, with the boss's music during boss
waves. Each player can disable arena music or horns, or adjust horn volume, in `11 - Sound`.
The game's own music and sound effects volume controls still apply.

**The break room.** The armory counts as a warm shelter, roof or no roof. Stay in it between
waves and you get Resting, then Rested. The rugs, seats and banners make Rested last
longer. Rain doesn't reach it either, and being wet stops you resting.

**Bukeperries.** The barrel by the gate, under the **Buke Bucket** sign, holds three Bukeperries per fighter, topped up every
round. Eat one to throw up your food, then eat something better from the table.

**The armory** restocks before every wave, one set per player:

- **Gear** for your path, in your wardrobe: all of a biome's at once, before its first wave
  (waves 1-3 are the Meadows, and all its gear comes before wave 1; waves 4-6 the Black Forest,
  and all of it comes before wave 4). It goes on up to the Deep North's gold. Whatever you
  leave in your wardrobe stays there. Restocks pack items together from the first row so
  weapons, armor, arrows and food are easy to find: put what you've outgrown in your obliterator and use it.
  If your wardrobe is full, the rest goes on the floor in front of it, and is cleared away at
  the next restock.
- **Oatmeal with lingonberry jam** can appear both on the Deep North food table and in mage wardrobes.
- **Staves** for mages from wave 1. Before the Mistlands they're the arena's own: the Staff of
  Cinders (fire) or the Staff of Rime (frost). They start at 30% of their Mistlands counterparts'
  damage and gain 13 percentage points per star. They cost 40% less eitr and
  don't wear out. From the Mistlands on, mages get the biome's own staves as well.
- **Rock Slinger** comes with your first Meadows mage kit. Spend 8 eitr to sling a stone in a low arc.
  Each cast hits one target for 40 base blunt damage. Aim a little higher at range. Galdr table
  upgrades add 14 blunt damage per star. The staff uses Elemental Magic and works with Split Cast.
- **Apprentice robes** for mages before the Mistlands: a robe, trousers and hood at one star
  per biome. Each piece has 2/4/6/8/10 armor from Meadows through Plains, and +5% eitr
  regeneration (15% for the set). They do not wear out. Mistlands and later use the existing
  biome robes.
- **Arrows**, 40 a round for archers and 20 for warriors by default.
- **Eitr food** for mages: up to two different eitr foods in your wardrobe every round, from wave 1 (the
  Mistlands' lightest before then: stuffed mushrooms, porridge, aspic).
- **The three tables:** food is spread across them to reduce crowding. Three different foods from the current biome for each player, a healing mead
  each, and sometimes a bonus mead.
- **Meads against the boss:** before Bonemass's wave, everyone gets a Poison Resistance mead.
  Before Yagluth's and Fader's, everyone gets a Fire Resistance barley wine. In the two waves
  before each of those, there's a 50% chance of them too. You're told when they're on the table.
- **Spoils**, after every beaten wave: two random extras in every player's wardrobe, the same
  number each. They are the biome's other armor sets (berserker, root, fenris, lox,
  eitr-weave...), odd weapons, bombs, arrows and meads, or a 2-3 star copy of the biome's gear.
- **Repairs:** the workbench, forge, black forge and galdr table work at full level with no
  roof or fire, and every piece of armory gear can be repaired at one of them.
- **Upgrades for coins:** in a run, the Upgrade tab at those stations costs coins instead of
  materials, even for gear your character has never learned to make: 5 coins for 2 stars, 10
  for 3, 15 for 4. Coins come from the Golden Fuling (15 each) and beaten curse challenges (10
  each), go straight into your inventory (or come when you're back, if you're down), and keep
  until you spend them: upgrade now, or save them for the next biome's gear. They go with the
  rest of the run's things when it ends. In a run the stations count as level 8, so every star
  is in reach, even for the Deep North's gear.
- **Magic gear** is upgraded at the Galdr table: the Mistlands' and later staves and eitr-weave,
  and the arena's own staves and apprentice robes too. Those come a star higher each biome
  anyway, so upgrades take them at most one star past what the armory hands out for the biome.

Arena monsters drop nothing, and beating an arena boss doesn't count as defeating it in your
world.

## Bots

No friends online? `arena bots 3` before `arena start` adds three AI Vikings to the run. Each
one takes a locker of its own and the waves are sized as if three more players had
joined, so it's a way to try a bigger fight alone or fill out a small group.

- Bots are warriors. They wear their gear as it's handed out (their wardrobe stays empty) and
  fight the wave alongside you. Between waves they wait in the armory.
- A bot that falls is back at the next intermission, healed and re-geared.
- Bots can't block, dodge or drink meads, so they're given more health than a player and take
  half damage from monsters (`5 - Bots / BotDamageTaken`). You and your bots can't hurt each
  other.
- The armory has one locker per fighter, so with the default 10 lockers that's you and up
  to nine bots. `arena bots 0` turns them off; the count resets when you restart the game.

## Installing

Everyone who plays (the host and every friend) needs Valhalla Gauntlet and its
dependencies:

- [BepInExPack_Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/)
- [Jotunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) 2.30.3 or newer

With r2modman or Thunderstore Mod Manager, install Valhalla Gauntlet and the rest comes along.
By hand, put `ValhallaGauntlet.dll` in `BepInEx/plugins/ValhallaGauntlet/`.

Players without the mod, or with a different version, can't join a world that runs it.

## Console commands

You don't need the console to play: the gauntlet panel (F7) sets up the arena and its portal. The
commands below are for testing and fine control. Open the console with F5 (start Valheim with
`-console` to enable it). On a dedicated server,
"host only" means the run's leader, who must also be an admin (see [Dedicated servers](#dedicated-servers)).

| Command | What it does |
| --- | --- |
| `arena build` | Builds the arena around you, with the armory the way you're facing. Host or admin only. |
| `arena rebuild` | Rebuilds the arena in place with the current layout (for arenas built with an older version). Host or admin only. |
| `arena clear` | Removes the arena within 150 m of you. The ground stays level and paved. Host or admin only. |
| `arena portal [remove]` | Puts up the far end of the armory's portal a few metres ahead of you, facing you (moving it if it stood elsewhere), or takes it down. Host or admin only. |
| `arena info` | Shows where the arena is and how much of it is loaded. |
| `arena start [wave] [easy\|normal\|hard]` | Starts a run with everyone in the arena, at wave 1 or the wave you give (with that biome's gear for each path), on the difficulty you give or the default. Host only. |
| `arena difficulty [easy\|normal\|hard]` | Sets the difficulty runs start on when `arena start` doesn't say, or shows it. Host only. |
| `arena stop` | Ends the run. Host only. |
| `arena skip` | Ends the intermission now, or abandons the current wave and moves to the next (the run then can't set the arena's record). Host only. |
| `arena status` | Shows the wave, phase, monsters left, kills and fighters. |
| `arena score` | Shows the last run's score screen again, or hides it. |
| `arena path [warrior\|archer\|mage]` | Shows your path, or chooses it, like the panel does. Once a run, between the waves at its start. |
| `arena perks` | Shows your perks, your picks to spend, your health, stamina and eitr, and the three perks on offer. |
| `arena perk <1-3\|name>` | Picks a perk from the offer, like the perk panel does. Between waves only. |
| `arena perk give <name>` | Host only, for testing: gives you a step of any perk outright (up to its cap), without a pick or an offer. |
| `arena ult` | Shows your ultimate, rank, current effects and readiness, or your path's choices. |
| `arena ult <number\|name>` | Chooses an ultimate from the offer (your path's), like the perk panel does. Between waves only. |
| `arena ult use` or `arena ult use2` | Casts the first or second ultimate. |
| `arena ult give <name>` | Host only, for testing: makes any ultimate yours at once, ready to use, whatever the wave. |
| `arena bots [count]` | Sets how many bots join the next run, or shows the count. Host only. |
| `arena chain [none]` | Harpoons the next wave whatever the odds, or keeps the harpoon off it. Works before a run, during a wave or in the break before the wave. Host only. |
| `arena curse [name\|random\|none]` | Curses the next wave whatever the odds (run it twice for two curses), picks a random curse, or keeps the curses off it (`none`, then a name, gives only that curse). Works before a run, during a wave or in the break before the wave. On its own it lists the curses and the odds. Host only. |
| `arena trap [spikes\|vent\|log\|lava\|random\|none]` | Adds a trap to the next wave (run it again for more), picks a random one, or keeps the dice's traps off it. In the break before a wave, it changes that wave's traps straight away. On its own it lists the traps and how many come. Host only. |
| `arena restore` | Gives back the gear and skills a run put aside, if they didn't come back on their own. |
| `arena plan [wave] [easy\|normal\|hard]` | Shows what a wave would bring and in how many groups, and the gear handed out before it. |
| `arena items [filter]` | Lists item names and types, and any armory item the game doesn't have. |
| `arena pieces [filter]` | Lists building pieces with their size and material. |

## Configuration

`BepInEx/config/com.valhallagauntlet.valheim.cfg`. The host's values apply to everyone, and
only admins can change them in game. The `11 - Sound` settings, `12 - Perks / PerkKey` and
`15 - Ultimates / UltimateKey`, `SecondUltimateKey`, `16 - Score screen / CloseKey` and the `17 - Gauntlet panel` settings are the exception: each player
chooses their own, and they are not synced from the host.

| Setting | Default | What it does |
| --- | --- | --- |
| `1 - Arena / WallSegments` | 6 | 4 m wall pieces per side of the octagon, 6 to 12 (6 makes it about 58 m across). |
| `1 - Arena / WallRows` | 6 | Wall height in 2 m rows, 5 to 10. 6 is 12 m, too high to jump out of under Moon Gravity. |
| `1 - Arena / Stations` | 10 | Lockers in the armory (a wardrobe and an obliterator each), so the most players a run supports, up to 10. |
| `2 - Waves / WavesPerTier` | 3 | Waves in each biome before the next biome's monsters and gear. |
| `2 - Waves / BossWaves` | true | The last wave of each biome is led by its boss. |
| `2 - Waves / TwinBossChance` | 0.25 | Chance of two copies of the boss sharing the usual starting health and boss budget. 0 disables; 1 guarantees twins when two fit. |
| `2 - Waves / RagnarokEvery` | 5 | Every Nth wave mixes unlocked biomes once the Black Forest tier is available; boss waves take precedence. 0 disables it. |
| `2 - Waves / RagnarokBiomes` | 3 | Maximum biomes in a Ragnarök wave (2–8), limited by unlocked creatures, budget and spawn cap. |
| `2 - Waves / BossHealth` | 1 | Health of Eikthyr as a share of the usual (up to 5), divided equally between twins. Bosses start full. |
| `2 - Waves / BossHealthDropPerBoss` | 0.1 | How much less each later boss has: the Elder 90%, Bonemass 80% ... Kall 30% (never under 5%). |
| `2 - Waves / BossHealthPerExtraFighter` | 0.25 | More boss health (a share of its own) for each fighter the game leaves out of its own crowd toughness: bots, and players past 5. 0 turns it off. |
| `2 - Waves / BaseBudget` | 20 | Size of wave 1 for one player (a Greyling costs 1, a Troll 18). |
| `2 - Waves / BudgetGrowth` | 1.15 | Each wave is this many times bigger than the last. |
| `2 - Waves / PerExtraPlayer` | 0.5 | Extra wave size per player after the first. |
| `2 - Waves / MaxStars` | 2 | Most stars a monster can have. |
| `2 - Waves / StarChancePerWave` | 0.04 | Chance per wave number of each extra star, up to `MaxStarChance`. |
| `2 - Waves / MaxStarChance` | 0.85 | Base ceiling per star roll. Values above 60% phase in over waves 21–30. Boss waves add 15 percentage points up to 95%. |
| `2 - Waves / MaxSpawnsPerWave` | 60 | Most monsters in a wave (Easy and Hard scale it by `EasyWaveSize` and `HardWaveSize`); budget beyond that buys stars instead. |
| `2 - Waves / Difficulty` | Normal | What a run starts on when `arena start` doesn't say. `arena difficulty` sets it in game. |
| `2 - Waves / HardWaveSize` | 1.5 | How many times more monsters a Hard wave has. |
| `2 - Waves / EasyWaveSize` | 0.6 | Share of a Normal wave's monsters an Easy wave has. |
| `3 - Timing / FirstIntermission` | 120 | Seconds in the armory before wave 1. |
| `3 - Timing / Intermission` | 120 | Seconds between a beaten wave and the next. |
| `3 - Timing / GroupsPerWave` | 4 | A wave comes out in this many groups, one at a time. 1: all at once. |
| `3 - Timing / GroupInterval` | 20 | Most seconds between groups. |
| `3 - Timing / NextGroupWhenLeft` | 0.25 | The next group comes early once what's left in the arena is no more than this share of a group. |
| `3 - Timing / MaxAlive` | 20 | Most of a wave's monsters in the arena at once with one fighter. Company they bring, like the Elder's roots, doesn't count. |
| `3 - Timing / MaxAlivePerExtraFighter` | 3 | How many more can be out at once for each fighter after the first (bots count): 29 for four, 47 for ten. 0 keeps it at `MaxAlive`. |
| `3 - Timing / WipeGraceSeconds` | 10 | Seconds with nobody alive in the arena before the run ends. Fighters outside the walls are warned. |
| `3 - Timing / ReadySeconds` | 5 | Countdown once every living player has rung the ready bell; never lengthens a shorter countdown. |
| `4 - Armory / FoodsPerPlayer` | 3 | Different foods on the table per player. |
| `4 - Armory / EitrFoodsPerPlayer` | 2 | Different eitr foods in each mage's wardrobe every round, on top of the food on the table. |
| `4 - Armory / ExtraMeadChance` | 0.35 | Chance per player of a bonus mead. |
| `4 - Armory / BossMeadChance` | 0.5 | Chance of the mead against Bonemass, Yagluth or Fader in each of the two waves before theirs. Before the boss's own wave it's always there. |
| `4 - Armory / Arrows` | 40 | Arrows per archer every round. Warriors get half, rounded up. Zero disables both supplies. |
| `4 - Armory / SpoilsPerPlayer` | 2 | Random extras in every player's wardrobe after every beaten wave, the same number each. |
| `4 - Armory / UpgradeCoins` | 5 | Coins an upgrade costs at the armory's stations in a run: this for 2 stars, twice it for 3, three times for 4. 0: the usual materials. |
| `4 - Armory / BallistaCoins` | 30 | Run coins per wall ballista; four shared mounts. 0 disables buying. |
| `4 - Armory / BallistaUpgradeCoins` | 20 | Coins per team bolt rank. Set to 0 to disable. |
| `4 - Armory / StarCoins` | 10 | Run coins per companion star: one more star (up to two) for your companion with the fewest. 0 disables buying. |
| `4 - Armory / WolfCoins`, `AsksvinCoins`, `MooseCoins` | 30 / 45 / 60 | Run coins per tame companion, which stays for the run and comes back at the next break if killed. 0 disables the offer. |
| `4 - Armory / TeamCompanions` | 12 | Team ceiling. Each player has one companion slot, even when the animal is waiting to return. |
| `4 - Armory / CompanionGrowth` | 0.5 | Health and damage a bought companion gains for each biome past its home, compounding (wolves: the Mountains, asksvin: the Ashlands, moose: the Deep North). Each is sold from two biomes before its home. 0: its own strength everywhere. |
| `4 - Armory / CreatureLoot` | false | Monsters drop their usual loot. |
| `5 - Bots / BotDamageTaken` | 0.5 | Share of the damage bots take from monsters. Raise it to make them more fragile. |
| `6 - Fighters / StartSkill` | 25 | Every fighter's skills are set to this for the first wave (whatever they were), and put back when the run ends. 0 leaves skills alone. |
| `6 - Fighters / SkillPerWave` | 5 | Every skill goes up this much with each wave after the first, up to 100. |
| `6 - Fighters / FifthInventoryRow` | true | A fifth inventory row for the run (with PutGearAside), gone when it ends. |
| `6 - Fighters / PutGearAside` | true | Fighters' own inventories are put aside for the run. Off: they bring their own gear and keep what they take. |
| `7 - Harpooned / HarpoonedChance` | 0.5 | Chance that a wave is harpooned. 0 turns harpoons off, 1 harpoons every wave. |
| `7 - Harpooned / FirstHarpoonedWave` | 2 | The first wave that can be harpooned. |
| `7 - Harpooned / ChainLength` | 8 | Length of a chain in metres. |
| `7 - Harpooned / Clothesline` | true | A chain swept into a monster knocks it down. |
| `7 - Harpooned / ClotheslineSpeed` | 2 | How fast (m/s) the chain and a monster must meet to knock it down, counting the monster's own run at the chain. Each part of the chain moves as fast as the partners either side of it; players jog at 4 and sprint at 7. |
| `7 - Harpooned / ClotheslineDamage` | 0.05 | Damage of a knockdown, as a share of the monster's full health. |
| `8 - Curses / CurseChance` | 1 | Chance that a wave is cursed. 0 turns curses off, 1 curses every wave. |
| `8 - Curses / FirstCursedWave` | 2 | The first wave that can be cursed. |
| `8 - Curses / DoubleCurseChance` | 0.33 | Base chance of a second curse. Set to zero to disable automatic doubles. |
| `8 - Curses / FirstHordeCurseWave` | 7 | First wave a curse on the horde (the five Horde curses and Seeing Stars) can be rolled or offered in the vote. A wave gets one of them at most; `arena curse` still adds any. |
| `8 - Curses / CurseVote` | true | The curse challenge: an extra curse each break that the players can vote to take on for coins and perk picks. |
| `8 - Curses / CurseVoteFirstWave` | 2 | The first wave the curse challenge is offered for. |
| `8 - Curses / ChallengeCoins` | 10 | Coins each player gets for beating a wave with its curse challenge on, on top of its perk picks. |
| `8 - Curses / MusicalChairsSeconds` | 30 | Musical Chairs: seconds between swaps. |
| `8 - Curses / PolymorphEvery` | 20 | Polymorph: seconds between changes, the first this long into the wave (10 to 120). |
| `8 - Curses / PolymorphLength` | 3 | Polymorph: seconds the fighters stay animals each time (1 to 10). |
| `8 - Curses / IceSlide` | 1.8 | Ice Rink: seconds to get two thirds of the way to full speed, or to a stop. Higher is slipperier. From a jog you glide about 4 m per second of it. |
| `9 - Curse list / <curse>` | true | Each curse has a switch (`Blizzard`, `Rain`, `Hiccups`, `Drunk`, `Butterfingers`, `IceRink`, `MoonGravity`, `Yeet`, `Delicious`, `MusicalChairs`, `Gale`, `GlassCannon`, `Blackout`, `Mirror`, `Vampire`, `FloorIsLava`, `FastHorde`, `ArmoredHorde`, `ExplosiveHorde`, `VampiricHorde`, `VomitingHorde`, `SeeingStars`, `Polymorph`, `DeepSnow`). Set it to false to remove that curse from rolls and votes. `arena curse` can still force it. |
| `10 - Golden Fuling / Chance` | 0.25 | Chance of a runner with a hoard of coins partway through a wave. 0 disables it. |
| `10 - Golden Fuling / FirstWave` | 2 | First wave that can have a Golden Fuling. |
| `10 - Golden Fuling / Seconds` | 30 | Time to kill it before it escapes. |
| `10 - Golden Fuling / Coins` | 15 | Coins each player gets when it's caught. |
| `11 - Sound / ArenaMusic` | true | Play the wave's biome or boss music near the arena during a run. Local to your game. |
| `11 - Sound / Horns` | true | Play the wave-start horn and victory call. Local to your game. |
| `11 - Sound / HornVolume` | 0.8 | Horn volume from 0 to 1, in addition to the game's sound effects volume. Local to your game. |
| `12 - Perks / Perks` | true | Perks between waves. False turns picks, the panel and the perks off. |
| `12 - Perks / PicksPerWave` | 1 | Perk picks each player earns for every wave beaten (0 to 3). |
| `12 - Perks / ChallengePerkPicks` | 1 | Extra perk picks each player earns for beating a wave with its curse challenge on (0 to 3). Their offers come a tier better. |
| `12 - Perks / CursePerkChance` | 0.25 | For each curse on a beaten wave (harpooned counts), the chance that it pays off with one more perk pick for everyone. 0 turns it off. |
| `12 - Perks / TierOdds` | 55, 24, 15.5, 5.5 | How often a card offered is Common, Rare, Epic or Legendary, in the first offers. Any numbers: they're shares of their sum. A config still on the old defaults (35, 30, 25, 10) moves to these once. |
| `12 - Perks / LateTierOdds` | 42.5, 27, 19.5, 11 | The same, from wave 20 on. The odds move a little every wave from the first towards these. |
| `12 - Perks / PathPerkWeight` | 3 | How many times likelier a perk of your own path is than any other of its tier. 1: no lean. |
| `12 - Perks / PerkKey` | P | Opens and closes the perk panel between waves. Local to your game. |
| `13 - Traps / Traps` | true | Traps in the arena. False: none, though `arena trap <name>` still adds one. |
| `13 - Traps / FirstTrapWave` | 2 | The first wave with traps. |
| `13 - Traps / SpikeStrips` | 2 | Spike strips on every wave from `FirstTrapWave` (0 to 4). |
| `13 - Traps / MaxTraps` | 4 | Most fire vents, sweeping logs and lava pools on a wave (0 to 8). 0 leaves only the spike strips. |
| `13 - Traps / MoreTrapsEvery` | 3 | Waves between one more fire vent, sweeping log or lava pool and the next. |
| `13 - Traps / LavaPools` | true | Lava pools among the traps the dice pick. False: only vents and logs, though `arena trap lava` still adds one. |
| `13 - Traps / TrapDamage` | 1 | Multiplies trap damage, which grows with the wave's biome (0 to 5). 0 makes the traps harmless. |
| `14 - Monster traits / Chance` | 0.2 | Chance on `FirstWave` that a non-boss wave monster gets a random trait (Fast, Armored, Explosive, Vampiric, Giant, Regenerating, Fiery, Unstoppable or Vomiting). 0 turns random traits off; the Horde curses still work. |
| `14 - Monster traits / FirstWave` | 4 | The first wave with random traits. The Horde curses can bring traits earlier. |
| `14 - Monster traits / ChancePerWave` | 0.02 | How much the chance climbs each wave after `FirstWave`. 0 keeps it at `Chance`. |
| `14 - Monster traits / MaxChance` | 0.9 | The most the chance climbs to. |
| `14 - Monster traits / SecondTraitWave` | 10 | From this wave, a monster with a random trait can get a second one. |
| `14 - Monster traits / SecondTraitChance` | 0.5 | Late chance of a second trait. Zero disables it. |
| `15 - Ultimates / Ultimates` | true | Ultimates: a big move each player chooses once and uses once a wave. False turns them off. |
| `15 - Ultimates / FirstWave` | 10 | Choose your ultimate before this wave. Scaling ultimates gain a rank every `WavesPerTier` waves from here, up to rank 6. |
| `15 - Ultimates / SecondWave` | 20 | Choose a different ultimate from your path once the first one is chosen. |
| `15 - Ultimates / SecondUltimateKey` | F | Second ultimate during combat. Local to your game. |
| `15 - Ultimates / UltimateKey` | R | Unleashes your ultimate in the fight. In the arena it takes the key over from the game. Local to your game. |
| `16 - Score screen / CloseKey` | LeftShift | Closes the score screen at the end of a run, after its first second. Local to your game. |
| `17 - Gauntlet panel / Key` | F7 | Opens and closes the gauntlet panel: arena setup (host and admins), how to play, the way to an arena, the last run's results and feedback links. Local to your game. |
| `17 - Gauntlet panel / ShowOnLoad` | true | Opens once per world on this device. Check "Don't welcome me in new worlds" to disable automatic welcomes. F7 still works. |

## License

MIT. Source and issues: https://github.com/ScottElastic/ValhallaGauntlet
