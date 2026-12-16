# Valhalla Gauntlet

An open-source Valheim mod: an arena survival mode. Players fight wave after wave of monsters
in a walled octagon, sometimes chained together and sometimes under random curses (drunk, on
ice...), restocking gear and food and getting Rested in the armory between waves.

**1.6.3 · Armory doors** — [Download on Thunderstore](https://thunderstore.io/c/valheim/p/scoot_the_hero/ValhallaGauntlet/) · [Player guide](docs/player-guide.md)

**Getting started** — Press **F7** to place the entrance near **world spawn**. After a wipe, Vikings without a bed respawn there and can walk straight back through the portal. Preview the arena away from it and confirm the terrain changes. On foot, look for the torchlit **Armory** doors or mark them with **F7 → Join an Existing Arena**. They lock for the whole run. [Share your first run](https://github.com/ScottElastic/ValhallaGauntlet/discussions/17).

After waves 5, 10, 15, 20 and 25, the party can step through a portal for a bonus challenge. Each win gives everyone 10 coins and a perk pick. A failed objective costs all run coins. A full party wipe ends the run. Ring the ready bell to skip the portal.

Features include support for up to ten players on a player-hosted world or a dedicated server, waves, bosses, warrior, archer and mage paths with their own gear and perks, bots, a wardrobe and obliterator for each player,
repair stations, gear and skills put aside for the run, death rules, harpooned waves whose chains
knock monsters down, twenty-four wave curses, a break room to rest in, waves that come out in groups,
Easy, Normal and Hard difficulty, an on-screen wave display and a score screen. A rune stone
starts runs without the console, a ready bell shortens breaks, horns and biome music follow the
action, a fleeing Golden Fuling pays coins for gear upgrades, tame companions and wall ballistas, each break the players can vote to take
on an extra curse for more coins, and every beaten wave earns a pick of tiered perks. Traps, the
fallen fighters' gallery, Ragnarök waves, twin bosses, the arena portal and nine monster traits
(Fast, Armored, Explosive, Vampiric, Giant, Regenerating, Fiery, Unstoppable and Vomiting, with a Horde
curse for the first four and Vomiting) round it out.
Everyone who plays needs the mod. The player-facing
description lives in [ValhallaGauntlet/README.md](ValhallaGauntlet/README.md) (it doubles as
the Thunderstore page). The [player guide](docs/player-guide.md) includes the full command,
perk and configuration tables. Keep the page's screenshots and animated WebPs in `docs/media/`.

## Project layout

```
ValhallaGauntlet.sln
ValhallaGauntlet/              the BepInEx plugin
  ValhallaGauntletPlugin.cs    entry point: binds config, registers the console command, applies patches
  ArenaCommand.cs              `arena` console command
  GauntletConfig.cs            tuning knobs (server-synced, admin-only)
  Arena/
    ArenaLayout.cs             where every piece goes: pure geometry, no world access
    ArenaProps.cs              the rune stone and ready bell: custom prefabs, interactions and host RPCs
    ArenaBuilder.cs            `arena build / rebuild / clear / info`, and the panel's build and rebuild: site check, clearing, terrain, placement
    ArenaPlacement.cs          the host's placement preview (the arena's edge drawn on the ground, green or red with the reason) and "Find a spot near me"
    SiteSearch.cs              where that search looks, in what order, and how it picks the flattest nearby spot; pure, no Unity
    ArenaDirectory.cs          the arenas and entrance portals this game knows of anywhere in the world, for the panel's status lines and map pins
    ArenaPieces.cs             marks arena pieces, keeps them intact and their fires lit, crafting stations at level 4, the lockers' size and names, the curse signs' text (Harmony patches)
    ArenaSigns.cs              the four curse signs inside the armory gate: titles, and hover text built from the config and the coming wave
    ArenaPortal.cs             `arena portal`: the far end of the armory's upstairs portal, kept clear of the arena; the portals' hover text, and no renaming them
    KnownArenas.cs             the arenas each game has loaded, found by their tables; no wild spawns in or near an arena (patch on SpawnSystem)
    Breakroom.cs               the armory as a warm shelter, so players get Rested between waves (patches on Player cover and rest)
  Run/
    GauntletRun.cs             the round loop, run by the host: intermission, wave, restock, end
    GauntletRun.Gallery.cs     the host's side of the gallery: who may watch, from where, and whom they can follow
    GauntletRun.Perks.cs       the host's side of the rarer perks: Wolf Pack's wolves, Loki's Trick, Corpse Blast, Battle Cry
    GauntletRun.MonsterTraits.cs the host's side of Explosive monsters: checks each death report once, then sends the burst to everyone
    GauntletRun.Paths.cs       the host's side of paths: the path RPC, a warrior for whoever hasn't chosen, stocking a station when its player chooses, and every skill's level for a wave
    GauntletRun.Ultimates.cs   the host's two ultimate slots, offers, validation, timed strikes, summons, crowd control and revivals
    GauntletRun.Trials.cs      opt-in, host checks, secret spawns, knockouts, payout and return
    SecretTrial.cs             entry waves, packs, barrel integrity, timed objectives and outcomes without Unity
    TrialRoom.cs               local dungeon and portal, Dvergr targeting, barrel hits and safe exit
    TrialRoom.Objectives.cs    altar and relay marks, knockback and the leech swim plane
    TemporarySurface.cs        temporary tar and Deep North terrain meshes
    TrollDebris.cs             names and boundaries for clearing Gammeltroll remains and thrown logs
    SnowFloor.cs, SnowTracks.cs movement and packed tracks on the arena floor
    ArenaSite.cs               a built arena found in the world: layout, transforms, gate, lockers and the layout's version
    ArenaGate.cs               locks the inner gate during waves and the exterior doors for a whole run
    ForgeCompanions.cs         run-only tame animals: persist between waves, heal and come back from death each break, released by their buyer (Shift+E twice), clean up at run end
    GauntletSpawner.cs         spawns wave creatures in the pens and keeps them arena creatures
    FlightBoundary.cs          the curved boundary that keeps wave flyers in the arena
    RunHost.cs                 whose game runs the run: the host's, or on a dedicated server the leader's; the server's leader, roster and hand-off RPCs
    GauntletPlayers.cs         players as the host sees them; message, move and join/leave run RPCs; instant moves, stuck-teleport fix
    RunSnapshot.cs             every player's side of a run: puts gear and skills aside, gives them back, raises skills each wave, tags tombstones and drops
    InventoryRows.cs           the fifth inventory row for a run: the player's inventory, the inventory screen and tombstones
    FighterPaths.cs            the three paths: names, what they bring, parsing `arena path`; pure, no Unity
    Curse.cs                   the curse list as numbers sent over the network (append only)
    GauntletCurses.cs          the curse list: names, announcements, parsing `arena curse`, the curses RPC
    CurseTraits.cs             which curses give a wave's monsters a trait (the Horde curses)
    CurseBallot.cs             the curse challenge's vote: who may vote, who's for, majority; pure, no Unity
    CurseEffects.cs            every game's side of the curses: weather, movement, damage, lifesteal, camera mirroring, and the lava and polymorph clocks
    GauntletPerks.cs           the perks: names, tiers, steps and caps, the tier odds, and each player's picks and offer (PerkSheet); pure, no Unity
    PerkEffects.cs             every game's side of its player's perks: pools, stamina, speed, healing, damage taken, thorns, parries, Undying, air jumps, size
    PerkStrikes.cs             what perks add to a player's hits: harder hits, frost, poison and fire, chain lightning, launches, Loki's Trick, split arrows
    Art/                       low-poly arena effects, troll disguise, creature and player cues, and shared appearance flags
    PerkFx.cs                  what the rarer perks and the ultimates look like, on every game: borrowed game effects, drawn arcs and rings
    GauntletUltimates.cs       the ultimates: names, numbers, and each player's choice and offer (UltimateSheet); pure, no Unity
    UltimatePower.cs           the six automatic ranks and their effects based on the wave and synced settings
    UltimateEffects.cs         local R and F bindings, player effects and monster effects on their owner
    MonsterTraitEffects.cs     every game's side of monster traits: name tags, Fast, Armored, Vampiric, Explosive's warning ring and burst, a Giant's size, Fiery's glow and fire, Regenerating, Unstoppable
    TrapPlan.cs                the traps: spots, what each wave gets, damage, the vents' and logs' clocks, words; pure, no Unity
    GauntletTraps.cs           the traps RPC: the host sends where they are and whether they're armed
    TrapEffects.cs             every game's side of the traps: draws and moves them, hurts what it owns that's in them
    TrapModels.cs              the traps' looks: the game's stakes, fire pit and logs, stripped to their looks, and the backup forge material
    LavaSurface.cs             local Ashlands terrain material, basalt rim, warning cracks and magma effects
    LavaFloor.cs               follows the Floor is Lava clock and clears the surface when the curse lifts
    LavaFootprint.cs           upward-facing triangles for the pool and octagon, including pens and the armory threshold
    Hazards.cs                 traps and lava hurt players as much as they say, armor or not
    PerchGuard.cs              every game's own player: no standing up high during a wave (pricks and pushes them down)
    Polymorph.cs               the Polymorph curse on every game: draws fighters as a neck, chicken or boar on the shared clock, no attacking or blocking meanwhile
    FallenGallery.cs           every game's side of the gallery: holds respawn, controls the overlook, free and follow cameras, and lets fallen fighters direct a purchased ballista
    GalleryLease.cs            the host's short, ordered permission to watch; pure, no Unity
    GoldenFuling.cs            the coin runner: fleeing AI, gold appearance and network tags
    GauntletSounds.cs          generated horns, bell and treasure effects, biome and boss music
    GauntletChains.cs          harpooned waves: the host's chain list, the pull on each game's own characters, the drawn line
    ChainClothesline.cs        a chain swept into a monster knocks it down (forced stagger, push, a little damage)
    GauntletScore.cs           HUD and score data sent to players; counts damage and kills (patch on Character.RPC_Damage)
    RunHighlights.cs           the results screen's awards (MVP, most kills, heaviest hitter, unbroken) and party line; pure, no Unity
  Ui/
    GauntletHud.cs             the wave display at the top of the screen and the results screen at the end of a run
    GauntletPanel.cs           the gauntlet panel (F7, and once per world): welcome, arena setup without the console, how to play, joining, feedback links
    MessageWrap.cs             makes the game's yellow centre message wrap, so long announcements stay on screen
    ForgeShopPanel.cs          the black forge shop, six offers, coins, damage and capacity
    PerkPanel.cs               the perk panel (P), `arena perks` / `arena perk`, and the pick RPC to the host
  Armory/
    ForgeShop.cs               host-authorized companion and ballista purchases at the arena forge
    ForgePurchases.cs          reservations, limits, payments and retired companions; pure, no Unity
    ForgeCatalog.cs            offers, names, defaults and creature prefabs
    ArmoryCatalog.cs           each path's gear, the mages' staves, spoils, arrows, food and meads per biome tier
    RunCoins.cs                coins: paid by the host to each player's game, and upgrades priced in coins at the armory's stations during a run
    StaffClones.cs             registers the arena's upgradeable mage staves
    RockSlinger.cs             the Meadows mage's stone projectile, blunt damage, staff appearance and icon
    ArmoryStock.cs             puts it in each player's wardrobe (gear, arrows, eitr food, an even share of spoils), on the table and in the Bukeperry barrel; names the lockers
  Bots/
    BotPrefab.cs               the bot Viking: a Player clone with Humanoid + MonsterAI instead of Player
    GauntletBot.cs             bot orders (ZDO keys), gear, health, fighting and resting; damage patches
  Dev/                         Debug builds only: data dump at the main menu, `gauntletwear`, `gauntletdie`, `gauntlethit`, `gauntletturn`
  Waves/
    CreatureCatalog.cs         creature roster and bosses per tier (shared with HordeMode)
    WavePlanner.cs             wave number -> spawn list; pure, no Unity
    RagnarokWave.cs            a Ragnarök wave's mix of unlocked biomes; pure, no Unity
    MonsterTraits.cs           monster traits: the dice, the numbers, names and summaries; pure, no Unity
  Package/                     Thunderstore manifest + icon
scripts/publish.ps1            post-build: deploy (Debug) or package (Release)
tests/                         console tests, including SecretTrial.Tests, BallistaPurchase.Tests, PerkSheet.Tests and Onboarding.Tests
```

## Setup

You need:

- Valheim (Steam), with [BepInExPack_Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/)
  and [Jotunn 2.30.3](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) installed into the game
  folder (or an r2modman profile, see below)
- [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer (no Visual Studio required; Rider or VS work too)

Then:

```powershell
Copy-Item Environment.props.example Environment.props   # edit VALHEIM_INSTALL if needed
dotnet build ValhallaGauntlet.sln
```

The first build runs Jotunn's pre-build task, which writes "publicized" copies of the game
assemblies to `valheim_Data/Managed/publicized_assemblies` (regenerated after game updates),
so the mod can use the game's private members. A Debug build then copies
`ValhallaGauntlet.dll` to `BepInEx/plugins/ValhallaGauntlet/`.

Using an r2modman profile instead of the game folder? Set `BEPINEX_PATH` (and `MOD_DEPLOYPATH`)
in `Environment.props` to the profile's BepInEx folder.

Always build the **solution**, not the `.csproj`: Jotunn finds `Environment.props` through the
solution directory.

## Testing

See [Secret portals and combat playtest](docs/secret-portals-playtest.md) and [First wave: onboarding checks](docs/first-wave-onboarding.md) for focused checks.
Build Release for the console suites. Debug automatically deploys to the configured game.

```powershell
dotnet build ValhallaGauntlet.sln -c Release
if ($LASTEXITCODE) { throw "Build failed" }
$dll = (Resolve-Path ValhallaGauntlet/bin/Release/net48/ValhallaGauntlet.dll).Path
foreach ($suite in Get-ChildItem tests -Directory -Filter '*.Tests') {
    dotnet run --project $suite.FullName -c Release -- $dll
    if ($LASTEXITCODE) { throw $suite.Name }
}
```

The secret fights suspend the intermission. The vault sits 4,200 m above the floor in the
same loaded sectors so it can work at sea level without terrain edits. The host sends room state
before moving players. Peers build matching local collision and visuals. Dvergr use native
static targets. The leader checks the source of barrel hits against the current raider roster.
A saved exit and logout-point override protect players if the temporary room disappears.

Start Valheim with `-console`, load a world and press F5. A Debug build logs to
`BepInEx/LogOutput.log`.

No second player to test with? `arena bots 3` before `arena start` fills the other stations
with AI Vikings, so stations, restocks and wave scaling run as they would for four players.
They don't exercise the network: bots live on the host, so messages and teleports to real
peers still need a second game.

A Debug build also writes `BepInEx/ValhallaGauntlet-dump.txt` at the main menu (every item
with its type, crafting station and repair station, every food with its health, stamina and
eitr, piece sizes, the comfort of the break room's pieces, how long resting takes and Rested
lasts, and the weather names the Blizzard and Rain curses look for) and adds console commands
for testing:

- `gauntletwear` halves the durability of everything you carry.
- `gauntletdie` kills you on the spot (and turns god mode off), to try the death rules.
- `gauntlethit [damage]` hits the nearest arena creature as if you'd struck it, to check the
  score credits you.
- `gauntletturn [degrees]` turns your view, for when the game is driven by a script that
  can't move the mouse.

The console's own `find tombstone` lists the tombstones nearby, to check a run clears its own.

For 0.7.0, rebuild an existing test arena once with `arena rebuild` to add the rune stone and
ready bell. Back up the test world and config before changing test settings. Check:

- Rune stone: E starts on the displayed difficulty; Shift+E cycles difficulties while idle;
  Shift+E twice within five seconds ends an active run. Check the record for each difficulty.
- Ready bell: ring during a break, verify the HUD's ready count and five-second countdown.
  Bots are already ready. A real second player is needed to check readiness and remote interactions.
- Empty arena: leave the walls during a wave and verify the warning before the run ends.
- Audio: wave-start horn, victory call, bell, biome music and boss music; check the per-player
  sound settings and that ordinary music returns after leaving the arena or ending the run.
- Golden Fuling: temporarily set `10 - Golden Fuling / Chance = 1` and `FirstWave = 1`.
  Check fleeing without attacks, bonus chest loot on a kill, timeout and wave-end cleanup.
  Restore the original config after testing.
- New curses: use `arena curse none`, then `arena curse glass`, `dark`, `mirror`, `vampire`
  or `lava` before the next wave. Check each effect, its boundary and cleanup at wave end.
  Blackout should put torches on the table; Mirror should leave the HUD readable; Vampire
  should drain only to a quarter of maximum health and heal on hits; lava should warn before
  burning grounded fighters and monsters while sparing those in the air or on cover.

These are validation steps, not a claim that the 0.7.0 playtest has been completed.

For 0.8.0's curse challenge:

- The vote's rules (majority, ties, taking a vote back, stale and late votes, voters who leave
  or come back) have tests that need no game: `dotnet build tests/CurseBallot.Tests`, then
  `dotnet tests/CurseBallot.Tests/bin/Debug/net10.0/CurseBallot.Tests.dll`.
- In game, from wave 2: the break announces the challenge and the HUD shows it. At the rune
  stone, E votes and E again takes the vote back; the stone and HUD counts follow. Alone,
  voting for it puts the curse on the wave; not voting leaves it off. Beat the wave and every
  player gets the challenge's coins. `arena curse <name>` during the break calls the
  challenge off.
- With a second player: one vote of two isn't enough; leaving the arena or disconnecting
  drops a vote.

For 0.9.0's perks:

- The picks and offers (caps, tiers, stale offers, carrying picks over) have tests that need no
  game: `dotnet build tests/PerkSheet.Tests`, then
  `dotnet tests/PerkSheet.Tests/bin/Debug/net10.0/PerkSheet.Tests.dll`.
- `arena start 10 easy` begins with nine picks. P opens the panel between waves and says why
  not during one; Esc closes it without opening the menu. `arena perks` shows the pools, so
  Hearty, Deep Lungs and Eitr Well can be read off it.
- A Debug build logs Berserker and Thick Skin hits (before and after) and Bloodthirst's
  healing: `gauntlethit 50` with Berserker I should log 50 -> 55.
- Temporarily set `12 - Perks / CursePerkChance = 1` to see a curse pay off at the end of a
  cursed or harpooned wave, then put it back.
- With a second player: each player has their own offer and picks, and a pick from one doesn't
  touch the other's.

For 0.10.0's traps:

- What each wave gets, and where the traps go, have tests that need no game. The tests check
  that the traps stay clear of each other and of the walls, columns, braziers and gate for
  every arena size. To run them: `dotnet build tests/TrapPlan.Tests`, then
  `dotnet tests/TrapPlan.Tests/bin/Debug/net10.0/TrapPlan.Tests.dll`.
- `arena start 2` shows two spike strips and one vent or log through the break. `arena trap log`
  and `arena trap vent` add more in the break; `arena trap none` clears them. The game log says
  whether any trap had to fall back to plain shapes.
- In the wave: the log turns and the vents smoulder, then flare. A Debug build logs each trap's
  first few hits. Monsters led over the spikes take damage. Jumping the log or the spikes
  avoids them; rolling through the log does too.
- With a second player: both see the same log angle and the same flares, and each takes damage
  on their own game.

A Release build (`dotnet build ValhallaGauntlet.sln -c Release`) writes a Thunderstore zip
to `ValhallaGauntlet/bin/Release/`.

## Design

- **Everyone runs the mod** (`NetworkCompatibility: EveryoneMustHaveMod`, minor version must
  match). That allows custom pieces, client-side physics for the tethers, and client UI.
- **The arena is built from vanilla pieces** by `arena build`: the ground is levelled and paved
  through the game's own terrain operations, then walls, cover, gates and the armory are placed
  around the player. Arena pieces are tagged so they can't be damaged or dismantled.
- **The host runs the round loop.** Creatures, wardrobes and items are ordinary networked
  objects; the host fills each player's wardrobe by taking it over and adding to its inventory,
  the way the game itself does. A dedicated server can't run it: with no player, it never loads
  the arena. There the player who starts a run leads it (`RunHost`): the server hands them the
  run, tells every game who leads, and sends the leader the list of connected players, which a
  player's game can't see for itself. "The host" in these notes is that leader on a dedicated
  server. When the leader leaves, the run ends and every game gives its player's things back. Rules that the network doesn't carry (creature faction, loot,
  the gate lock, no auto-pickup of restocked items) are patched on every player's game, since
  everyone has the mod.
- **Runs are temporary:** skills and inventory are saved when a run starts and restored when it
  ends, so a run's skills (25 at the start, 5 more each wave) don't touch a character's real progress.
  The snapshot lives in the character's own saved data (`Player.m_customData`), so it
  survives a crash or disconnect and is given back on the next spawn.
- **Curses** are rolled by the host at the start of each intermission and sent to every game
  when the wave starts, with the arena's centre and (for Delicious) the bait. The host resends
  them every 2 seconds. A game that stops hearing them for 8 seconds lifts them by itself, so
  nobody stays cursed after a host drops out. Each game applies a curse only to the characters
  it simulates (its own player, the creatures and bots it owns) inside the arena walls, never in
  the armory. Musical Chairs is the exception: the host swaps the fighters with its usual
  teleport.
  - Floor is Lava and Polymorph run on the world's clock, which every game shares, counted from
    the moment the host first sent the curse (that start goes with the curse list). So every game
    agrees when the floor is lava and when the fighters change, with nothing more sent. Polymorph
    is drawn on every game for every fighter in the arena: the fighter's own body is hidden and a
    copy of the game's neck, hen or boar, stripped to its looks and animator, walks in its place.
    Which animal comes from the fighter's id and the round, so every game draws the same one.
  - Ice Rink works on the game's one walking push per physics step
    (`Rigidbody.AddForce` in `Character.UpdateWalking`, swapped by a transpiler): on ice only a
    small share of it gets through, and the character's body loses its grip on the ground. The
    share is set so a character's speed closes two thirds of the gap to what they're trying to do
    in `IceSlide` seconds (1.8).
  - The **curse challenge** is the host's: it picks the curse when the break begins and counts
    the votes, which players send from the rune stone. Each break's vote has its own number, so
    a vote from an earlier break or one that arrives after the wave starts is ignored. Who may
    vote is worked out again whenever the HUD goes out, so players who leave, die or disconnect
    drop out of the count along with their votes. The vote closes when the wave starts.
- **Perks** are the host's to grant: it keeps each player's picks, offer and perks, rolls the
  offers, and checks each pick (the offer's number, the slot, a pick to spend, a break and not
  a wave) before taking it. Each player's own HUD message carries their perks, so every game
  applies its own player's perks where the game works them out: pools and stamina and speed on
  the player's game, damage dealt on the attacker's game before the hit is sent, damage taken on
  the game that owns the player. Berserker, Thick Skin and Bloodthirst only count hits between
  players and the run's monsters. A game keeps its perks through 30 seconds without word from
  the host, so a lag spike doesn't shrink a health pool, and drops them when the run ends.
  Offers roll each card's tier first (odds that move from `TierOdds` to `LateTierOdds` by wave
  20, with a tier that has nothing left giving way), then a perk in it. The rarer perks lean on
  the game's own systems: frost, poison, fire and lightning damage for the elements and arcs,
  the tame flag for Loki's Trick (the host turns a monster with the game's `RPC_SetTamed` and
  back again later) and the wolves, and the game's forced stagger for Shield Slam. A perk's own
  hits carry reserved HitType bytes through RPC serialization, so they cannot trigger hit perks;
  lightning also suppresses kill perks while keeping score credit. The host decides what
  needs the whole run (wolves, turned monsters, blasts, battle cries) from the kills it hears
  of, and every game draws the effects (`PerkFx`). Jotunn's Blood puts the player's size on
  their network object, and every game scales players to it.
  Loki's Trick and the Polymorph perk are rolled by the host from the owner's damage reports, with
  cooldowns kept by spawn order, so players share them and they last through ownership changes
  and requeues. Polymorph swaps a tracked monster for a chicken in place, with its health and wave
  slot, and puts the original back if the chicken lives; Chain Lightning's arcs carry a hit marker
  that keeps them from setting off other perks. See [the perk checks](docs/perk-playtest.md).
- **Ultimates** follow the perks: the host keeps each player's choice and offer (the offer's id
  comes from the same counter as the perks'), sends them with the HUD, and checks every use
  (the wave, a fight on, alive in the arena, not used this wave) before marking it used. What
  happens to a player happens on their own game (Berserker's and Gjallarhorn's stamina and
  healing, Skjaldborg's damage cut, Hel's price and grace). What happens to a monster happens
  on the game that runs it, through RPCs on the monster's own network object: Berserk Shout's
  and Ginnungagap's flings (the host works out where each lands; the owner works out the throw
  from its gravity), Fimbulwinter's and Gleipnir's freeze, which writes until when into the
  monster's ZDO so every game stops its animation and a new owner keeps it frozen, and Huginn's
  Mark, kept the same way and applied where the hit lands. Thor's Wrath is the host's queue of
  timed strikes, each the game's own lightning damage sent to the monster's owner in the
  fighter's name, so the kills count for them; Surtr's Ring burns the same way, once a second,
  round wherever the fighter's network object is. Call of the Einherjar raises four tame draugr
  with rank-based health and damage. The host stores the multiplier on each summon and the
  target's owner applies it only to monsters in the same run. TrollHeim puts until when on the
  player's own network object, and every game scales them up with Jotunn's Blood; their hits
  get the game's forced stagger on the attacker's game, like the perks' hits. Valkyrie switches
  on the game's own debug flight on the player's game, slowed down and held inside the walls
  and under a ceiling, with the fall counted from where they are until they land. The Rune of
  Unbinding has the host send no curses and disarmed traps for a while (the traps keep their
  clock, so they pick up where they were). Loki's Ambush uses the freeze RPC and timed strikes against
  the highest-health live threats. Hel's Bargain takes the first fighter to fall
  this wave out of the gallery (their game then respawns them) and, when they're back, sends
  them to where they fell instead of the armory. R is the game's key for putting weapons away,
  so in the arena, with an ultimate, `Humanoid.HideHandItems` is skipped on the frame it goes
  down.
- **No wild spawns near an arena:** every game knows the arena tables it has loaded, and the
  game's spawner (`SpawnSystem.IsSpawnPointGood`) passes over any spot inside an arena or within
  20 m of its walls. Only creatures inside the walls join a wave.
- **Creatures that join a wave** (the Elder's roots, a Gjall's ticks, anything else hostile that
  turns up inside the walls) are adopted by the host so they follow the arena rules and go with
  the wave. A ZDO flag marks them as joined, so no game counts them: not in the monsters left,
  not in `MaxAlive`, and not as kills, whoever lands the last hit. The wave is beaten when its
  own creatures are.
- **Chains** (on harpooned waves, rolled apart from the curses) are a soft distance constraint
  between partners. The host decides the pairs and sends them to every game. Each game pulls the
  characters it simulates (its own player, and any bots it owns) towards their partners, on top
  of their own movement, and draws every chain like a harpoon line.
- **The clothesline** is watched by the game that simulates a chain's first end, so each chain
  is checked once.
  - It measures both ends' speed from frame to frame, which works the same for its own
    character and a remote one.
  - Where the chain meets a creature, it moves at a mix of the two ends' speeds, weighted by
    how near each end is. When that sweep and the creature's own run at the chain add up to
    `ClotheslineSpeed`, the creature gets an ordinary hit through `Character.Damage`. The chain
    itself has to be moving there, at 1 m/s or more.
  - The hit has a stagger multiplier of 100. The game's own `RPC_Damage` staggers anything hit
    with 100 or more, whatever its stagger bar says.
  - So the owner's game handles the stagger, push, damage and score credit like any other hit.
- **Traps** are rolled by the host at the start of each break, alongside the curses.
  - The host sends every game where they are, how hard they hit, and when the wave started,
    and says it again every second.
  - Every game builds its own models, which aren't networked and have no colliders. They are
    copies of the game's stakes, fire pit and logs, stripped to their looks.
  - The logs and vents run on the network clock from the wave's start, so every game shows
    them in the same place at the same moment.
  - Each game hurts only the characters it owns, with an ordinary hit through
    `Character.Damage`. The log's hit uses a stagger multiplier of 100, like the clothesline.
  - A game that hears nothing for 8 seconds takes the traps away.
- **The break room** works through the game's own rest rules. Every game counts its own player
  in the armory as under a full roof and next to a fire, so the usual Resting and then Rested
  apply. The comfort pieces around them set how long Rested lasts, as they would at home.

## Roadmap

1. Repo skeleton, `arena build` / `arena clear`, armory and gates
2. Round loop: waves, gear and food restocks, per-player scaling
   - 0.3.0: bots, spoils chest, repair stations, Deep North gear
3. Skill and inventory snapshot/restore, death rules, reset (0.4.0)
4. Chains: random chained waves (0.4.0, tried with bots; still to try with a second player)
5. HUD, scoring, polish (0.5.0: wave display, score screen, arena records, Normal and Hard,
   waves in groups, staves and eitr food)
6. Harpoons, curses, Easy and the break room (0.6.0: harpooned waves on their own dice, the
   clothesline, eleven wave curses, Easy difficulty, Rested between waves, weaker late bosses
   and meads against them; tried in game)
7. Rune stone, ready bell, empty-arena warning, horns and biome music, Golden Fuling and five
   more curses (0.7.0).
8. The curse challenge: vote to take on an extra curse for treasure (0.8.0).
9. Perks between waves, and perk picks for curses (0.9.0).
10. Arena traps: spike strips, fire vents and sweeping logs (0.10.0).
11. The fallen fighters' gallery: watch the rest of the wave when you fall (0.11.0).
12. Ragnarök waves: every fifth wave mixes unlocked biomes (0.12.0).
13. Twin bosses: a boss wave can bring two of its boss, sharing its health (0.13.0).
14. Playtest fixes: the arena portal, a roomier armory with a spoils wardrobe, a curse on every
    wave, and traps and lava that hurt through armor (0.14.0).
15. Perk tiers: sixteen Rare, Epic and Legendary perks that change how you fight (0.15.0).
16. Monster traits: Fast, Armored, Explosive and Vampiric monsters, and a Horde curse for each (0.16.0).
17. Ultimates from wave 10: seventeen big moves, from TrollHeim to Loki's Dice, once a wave with R (0.17.0).
18. Paths: warrior, archer or mage, with a biome's gear at once, staves from the Meadows, nine path perks,
    skills that grow from 25 each wave and a fifth inventory row (0.18.0).
19. Coins from the Golden Fuling and curse challenges, spent on upgrading gear at the armory's stations (0.19.0).
20. Ultimates tied to your path: choose any of your path's from wave 10 (0.20.0).
21. Lockers for ten players, an upstairs portal, curse signs and lava pools (0.21.0).
22. The Polymorph curse, and Floor is Lava's countdown (0.22.0).
23. Four more monster traits, traits that grow commoner with the waves, tougher bosses, and waves,
    bosses and harpoon chains sized for ten players (0.23.0).
24. Perk playtest fixes (Loki's Trick's cooldown, Chain Lightning, Wolf Pack's loot), the Polymorph perk,
    five new Commons and rarer high tiers, from ChatGPT's playtest branch (0.24.0).

See [ROADMAP.md](ROADMAP.md) for the next features in priority order and the deferred ideas.

## Contributing

Issues and pull requests are welcome. Keep changes small and say what you tested in game.

## License

MIT, see [LICENSE](LICENSE).

0.17.0 adds six Common perks and legendary Polymorph, lowers high-tier odds, prevents repeated
Loki charms, blocks lightning-triggered perks and removes Wolf Pack loot. Scott reported a
successful three-player 0.16.0 session; the new changes still need multiplayer validation.
