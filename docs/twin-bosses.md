# Twin boss waves

## Behavior and integration

`TwinBossChance` defaults to 0.25 and is synced with the host's wave settings. Only a real boss
wave rolls it, once after selecting the boss; missing bosses still use the existing elite or
champion fallback. At zero there is no extra random draw. A difficulty-scaled spawn cap below
two forces a single boss without dividing its health. Normal and Ragnarök waves do not roll.

The planner reserves one or two leader slots before filling the escort. The boss budget share
is charged once, regardless of the number of copies. Each leader has its own spawn order,
stable index and a planned starting health fraction. The configured health share (early bosses
0.5, from Bonemass 0.25) is clamped to its allowed 0.05–1 range BEFORE division. Thus the lowest
configured share produces twins at 2.5%, not two bosses clamped back up to 5%. Config changes
mid-wave cannot alter the second twin or a requeued order. Health uses the actual boss's tier,
including when a restricted boss roster falls back to an older boss.

Twins are inserted adjacently at the midpoint of the escort, then use the existing group and
MaxAlive rules. They can arrive in separate groups; no live or per-wave cap is bypassed.
The first entry pen is remembered for the wave, and the second twin uses a roughly opposite
loaded pen. With only one active pen, their spawn centers are offset to either side of its
mouth. Each index gets its own arrival announcement, once per wave. A requeue preserves the
index and health fraction; it does not roll a new twin chance or create another pair.

`GauntletSpawner` applies the planned current-health fraction on the owning host. Health then
uses the game's existing ZDO replication. Maximum health, damage, abilities and creature loot
rules are unchanged. The existing mob list and queue track both bodies, so completion waits
for both and the escort, and stop/skip/wipe cleanup removes both. Per-wave rewards remain
per-wave. No new RPC or HUD serialization fields are needed.

## Verification

`dotnet run --project tests/TwinBoss.Tests -c Release` checks 3,000 forced-twin plans over ten
boss waves, five difficulty multipliers, three party sizes and twenty seeds. Assertions cover
identity, adjacency, stars, combined health, budget accounting and spawn caps. Targeted checks
cover the requested 25% and 12.5% examples, the 2.5% minimum case, custom health, frozen orders,
one-/two-body caps, empty rosters, restricted boss rosters, disabled bosses, non-boss regression
and deterministic chance. A 1,000-seed sample also exercises both chance outcomes.

The Ragnarök regression suite passes. Release builds package locally; Debug verification must
use a staging `MOD_DEPLOYPATH`. No live game/config changes or game control are needed.

Manual checks still required before merging:

- Force chance 1 and test Eikthyr (wave 3), Elder (6), Bonemass (9) and later bosses. Confirm
  two bodies, distinct entrances and correct health on both host and remote client.
- Check the normal chance and disabled setting, custom health values, one-/two-body spawn
  caps, small groups and MaxAlive 1; the wave must not finish while the second boss is queued.
- Move so only one pen is loaded; inspect spacing for large bosses. Move between arrivals.
- Requeue a runaway and change health config mid-wave; the same split must be retained.
- Kill one boss, then the other; inspect health bars, music, summons, score, restock and rewards.
- Stop, skip, wipe and quit with both bosses alive. Check both are removed, portals are not
  left blocked by boss counts, and arena bosses do not grant world boss-progression keys.

Stacked on the Ragnarök PR and separate from Claude's traps branch. Version numbering is
left to integration with the pending feature releases.
