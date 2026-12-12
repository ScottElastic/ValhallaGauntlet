# Black forge shop (0.28.0)

Built on `feature/black-forge-companions` from main's 0.27.0 Seeing Stars update.
Installed locally and smoke-tested successfully by Scott before approval to merge
to main. The extended multiplayer and lifecycle checklist below remains available
for further QA.

## Player flow

Between waves, Shift+E (alternate use) at the arena's black forge opens a shop.
Normal E still opens crafting. Opening the menu spends nothing. Each offer has its
own Buy button, and the panel shows your coin balance and the current capacity.

| Purchase | Default gold coins | Capacity |
| --- | ---: | --- |
| Wolf | 15 | Shared companion limits |
| Asksvin | 25 | Shared companion limits |
| Moose | 40 | Shared companion limits |
| Ballista | 30 | Four shared wall mounts |

Companions appear inside the arena when bought. They wait between waves and follow
their owner into combat. Living animals carry their existing health into subsequent
waves; there is no full heal or free respawn at a wave boundary. They remain fed,
so normal tame-animal recovery still applies. A killed animal frees a place for a
new paid purchase. Purchases are for the current run only.

The default limits are three living/reserved companions per player and twelve for
the team, across all animal species. Animals have native level-one stats, drop no
loot, cannot breed, and do not damage players, bots or other tame allies. They stay
in the fighting arena and disappear when the run ends. Wolf Pack summons remain
separate and keep their existing per-wave lifetime.

Ballistas retain their tested targeting, unlimited ammo and unbreakable behavior.
Their default price is now 30. A saved price of 50 migrates to 30 once; other custom
prices remain unchanged.

## Configuration

All gameplay settings below are server-synced under `4 - Armory`:

- `BallistaCoins`: 30
- `WolfCoins`: 15
- `AsksvinCoins`: 25
- `MooseCoins`: 40
- `PersonalCompanions`: 3 (1–10)
- `TeamCompanions`: 12 (1–30)

A price of zero disables that offer. An animal with a missing or incompatible game
prefab is shown as unavailable and cannot charge coins. Everyone needs matching
0.28.x builds; the menu uses a new shop RPC. No arena rebuild is required.

## Multiplayer and lifecycle

The host checks the participant, run, phase, distance and actual arena forge before
reserving a place. The inventory owner pays once, then retries its acknowledgement
until the host returns a final result. Offers and prices are frozen at reservation.
Reserved places count toward limits before payment. Failed/expired purchases refund
charged coins once; receipts for completed purchases stay final after the animal
dies, so a late message cannot resurrect it or refund a successful purchase.

Companion ownership follows the fighter's station across peer reconnects. A
reservation made between waves may finish just after the wave begins. Run-end
receipts cannot put run coins into restored personal inventories. Transactions and
rosters are in memory for the run; loaded leftovers after a restart are removed.

## Local validation

- Release build against the installed game assemblies.
- Forge purchase tests: 65,583 assertions covering old ballistas, mixed offers,
  personal/team limits, reconnects, death/replacement, duplicate messages, expiry,
  failed spawning and randomized multiplayer orderings.
- Existing armory, perk-hit, perk-sheet, wave, curse, gallery, trait and trap suites.
- Scott reported the local build working in-game. Extended multiplayer and
  lifecycle scenarios below have not all been independently verified.

## In-game QA

1. Open with Shift+E; verify all five choices, balance/counts, low-coin/disabled
   buttons, Escape/Close, ordinary E crafting and no shop at a non-arena forge.
2. Buy each animal: pay 15/25/40 once, see a named tame ally inside the arena, and
   confirm it engages monsters during a wave. Verify the installed Moose prefab, and that
   the moose charges monsters rather than backing away.
   Buy a companion star: the companion with the fewest stars gains one (health filled),
   keeps it when it dies and comes back, and the offer shows "No companion" once all
   yours have two.
3. Damage a companion and finish two waves: it should remain the same animal,
   be back to full health at each break, wait safely between waves, and join
   the next fight. Verify asksvin jumps and moose movement stay inside the arena.
4. Kill a companion: no loot, and it comes back at the next break, at full health and
   in its place, still counting toward the limits. Wolf Pack summons should still expire normally.
   Press Shift+E twice on your own companion: it goes, and its place is free to buy another.
   Another player's companion shows no release, and can't be released.
5. With real clients, compete for the last companion place and ballista mount,
   mix animal species, reconnect a buyer, and repeat clicks during network delay.
   Counts, debits, refunds and spawning must agree on all peers.
6. Cross players, bots, tame animals and summons through companion attacks and
   ballista fire. Verify no friendly damage and no perk procs from ballista bolts.
7. Pause, leave/rejoin, wipe, stop, restart the host and start a new run: no animals
   or purchases carry into another run. Verify native world tames are unaffected.
8. Test at different UI resolutions and with all three companion types together;
   prices, limits and native combat strength remain initial tuning values.
