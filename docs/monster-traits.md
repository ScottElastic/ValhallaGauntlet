# Monster traits and Horde curses

Built on merged main at 0.14.0, including Claude's traps, portal and playtest fixes. The trap,
portal, teleport, hazard and feature integration paths were reviewed before implementation;
the trap planner passed 5,901 assertions. No blocking issue was identified in those reviewed
paths. Runtime behavior has not been retested; this change was developed without launching or
deploying to Valheim.

## Assignment and curses

The four bit flags are Fast, Armored, Explosive and Vampiric. `MonsterTraits.Roll` applies the
guaranteed curse flags, then may add one different random flag. Random traits default to 20%
from wave 4; curse traits ignore that gate. Boss orders always get None. Only planned wave
creatures receive tags: adopted summons, wild creatures, bots and the Golden Fuling have none.

`CurseTraits.From` maps four appended curse enum values to flags. Original enum numbers and
the player Vampire aliases are preserved. The standard curse list, eligibility settings,
forced commands, HUD announcements, majority vote and curse rewards all see the new values.
`BeginWave` resolves the vote before copying guaranteed traits from `nextCurses` into the wave
settings. No separate vote or reward path is added. A random trait alone is not a curse and
does not award a curse bonus. A Horde curse applies to escorts/champions, never boss bodies.

Trait assignment occurs after the usual creature, star and boss plan. It cannot alter that
wave's budget or roster. Each `SpawnOrder` carries its immutable-for-the-wave selection; a
requeued creature keeps it. The host writes the final mask into the spawned creature's ZDO,
which every client reads. No prefab fields or persistent character stats are multiplied.

## Effects and authority

- Fast patches the movement factor implementations on Character and Humanoid; the latter
  overrides without calling base. This affects walk/run/swim/flight movement, not animation.
- Armored modifies `Character.ApplyDamage` on the victim's owner, after RPC resistance/block
  handling. Elemental damage that becomes a DoT is reduced on its ticks rather than both on
  its initiating hit and again on each tick.
- Vampiric measures actual fighter health loss around `RPC_Damage` on that fighter's owner,
  clamps away overkill, then uses vanilla `Heal` to reach the monster's owner. Zero-damage,
  blocked/dodged hits and subsequent DoT ticks cannot grant extra healing.
- `GetHoverName` adds trait tags on every client, including after ownership or streaming changes.

Explosive death is reported from the dying monster's owner before destruction. The host checks
the active run/phase, a tracked explosive source, connected sender, ownership when the ZDO
still exists, and position within the arena leash. A removed ZDO is allowed because deletion
can reach the host before the report, matching the existing Golden Fuling reporting pattern.
The source is consumed once; requeue, cleanup and next-wave setup invalidate old source IDs.
Only the host broadcasts the warning. Clients accept only host broadcasts and deduplicate them.

Each client shows an orange ring for 1.25 seconds, then handles its own participating player.
The host handles bot hits through vanilla Damage RPCs, avoiding duplicated bot damage during
ownership transfer. Bursts carry no dead attacker ID (vanilla rejects hits from missing
attackers), so they are hazards, not vampiric hits. They use the new armor-piercing Hazards
helper, check range/line of sight, exclude the armory and bystanders, and never target structures
or other monsters. HUD phase/wave checks, active-run checks and host run checks prevent damage
after a break, stop, wipe or replacement run. Bursts from the last killed monster can therefore
be cancelled as the wave ends. Delayed reports from previous waves are discarded.

## Verification and remaining checks

The pure trait suite tests all 16 guaranteed masks, random off/on/chance, first-wave gating,
curse mapping and numeric stability, duplicate suppression, boss exemptions, leech accounting,
damage bounds and distribution. It compares 1,440 seeded wave plans with random traits enabled
versus disabled to prove composition, budget, stars and twin health remain identical. The
existing Ragnarök, twin-boss, trap, perk-sheet and gallery suites also pass. The existing
curse-ballot executable was blocked by Windows Application Control, so it was not run.
Debug builds pass with no warnings using a workspace staging destination. Release builds
pass with the pre-existing CS0649 warning for the debug-only `LiveTrap.Hits` counter.

Before merging, with all participants on 0.15.x:

- Force each Horde curse and verify the effect/name tag, ordinary random selection, curse
  voting, cancelling a vote, mixed curses and their rewards. Test random Chance 0 and 1.
- Check Fast on ground/flying creatures and Armored against direct hits, elemental DoTs,
  traps, Glass Cannon and player perks. Ensure no repeated speed multipliers after reload.
- Check Vampiric against players and bots: blocked/dodged hits, resistance, overkill, poison,
  fire and the player Vampire curse. It must never resurrect a dead monster or heal from bursts.
- Kill Explosive monsters by attacks, DoT and traps. Verify warning visibility, radius, cover,
  armory immunity, dodging, bystander safety and no structure/monster damage.
- Transfer creature/bot ownership between two real players, kill remotely, and exercise
  delayed/duplicate reports. Each death should produce at most one warning and one hit per target.
- Stop/skip/wipe/quit during a warning; restart at the same wave number. Requeue a runaway.
  Confirm no cleanup explosions, old-run damage, lingering rings or stale trait state.

Release builds only package locally. Debug verification must use a workspace staging
`MOD_DEPLOYPATH`. No game, desktop, save or live configuration access is needed for this work.
