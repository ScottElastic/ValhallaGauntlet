# 0.24.0 perk validation

Scott reported that a three-player 0.16.0 session worked well, with repeat Loki charms,
lightning triggering perks, and wolves dropping loot. This update addresses those findings.
The new runtime changes have not yet been tested inside Valheim.

## Automated checks

Run from the checkout, with a local `Environment.props` pointing at the installed game:

```powershell
dotnet build ValhallaGauntlet.sln -c Release
dotnet run --project tests/PerkSheet.Tests -c Release
dotnet run --project tests/PerkHit.Tests -c Release
dotnet run --project tests/MonsterTraits.Tests -c Release
```

PerkSheet covers offers, tiers, caps, mage unlocks, migration recognition, per-player luck,
stable network IDs and the cooldown boundary/shared-target behavior. PerkHit loads the game
assemblies in a console test without launching Valheim, round-trips real HitData packets,
checks reserved-byte collisions and verifies hit/kill proc policy plus damage/attacker credit.
MonsterTraits checks wave planning and trait selection. These do not simulate Unity or peers.

Release builds package locally. Do not use an unredirected Debug build: it deploys to the game.

## Network and lifecycle design

- Loki and Polymorph roll on the host from positive, nonlethal primary damage reported by
  the creature owner. Arcs, blasts, thorns, slams and later damage-over-time ticks cannot
  roll them. Each effect has its own host cooldown keyed by the original SpawnOrder,
  shared by all players and preserved across replacement IDs, ownership changes and requeues.
- HitType 250 marks ordinary perk damage; 251 marks lightning damage. Both suppress hit
  perks. Lightning also suppresses kill perks; other hits retain the existing kill behavior,
  including Corpse Blast cascades. Both preserve attacker identity for scoring.
- The hit-report packet now includes hit-proc permission, remaining health, and kill-proc
  permission. The minor version changes to 0.24 so older peers cannot join with an old packet.
- Polymorph swaps the tracked mob's ID to a networked Chicken, leaving its original spawn
  order and the wave budget unchanged. It preserves post-hit health even when the damage
  report arrives before the ZDO update. Subsequent reported damage bounds health on restoration.
  Retired IDs cannot award extra score or cause explosive bursts. Dead chickens stay dead.
- Chicken traits pause, and the original spawn order restores them when the effect ends.
  Replacing a body clears that body's active status effects. The chicken cannot grow, breed,
  be tamed or drop loot. Bosses, adopted creatures, wolves and the Golden Fuling are excluded.
- Wolves use their Ally tag for unconditional loot suppression on spawn, peer load and
  drop generation. They are not tagged as enemy wave mobs.
- Effective skill bonuses never mutate saved XP or the run snapshot. Skill factors and
  combat ranges can exceed 100; game formulas using clamped interpolation retain those caps.
- Original and first-playtest default rarity arrays migrate once to the midpoint odds
  (55/24/15.5/5.5 initially; 42.5/27/19.5/11 by wave 20). Custom arrays remain.
  Luck changes a player's future rolls only, before challenge-tier promotion; existing
  offers and other players' shared dice are not modified.

## Multiplayer checklist

Use identical 0.24.0 builds and dependencies on host and guests. Test both a host-owned and
a guest-owned enemy. Console grants use `arena perk give <name>` on the host; guests can
take perks from normal offers. At three stacks each control effect has a 6% direct-hit chance.

1. **Loki:** grant `lokis trick` three times. Proc on a durable enemy and have multiple
   fighters keep hitting it. It returns hostile after 10 seconds; no player can proc it
   again before 30 seconds from the original proc. A different enemy has its own cooldown.
2. **Polymorph:** grant `polymorph`. Verify a damaged enemy becomes a chicken for 10 seconds,
   without adding a kill or changing monsters-left. Hurt the chicken and check the restored
   enemy retains the damage, stars and traits. Kill another chicken before expiry: one kill,
   no loot, no restoration. Verify bosses, allies, summons and the Golden Fuling stay unchanged.
3. **Network timing:** proc Polymorph while both peers attack. Check for health restoration,
   duplicate bodies/kills, leftover chickens, or premature wave completion. Move the owner
   away or disconnect during the effect. Verify expiry, leash/requeue, stop, wipe and restart
   remove or restore the appropriate tracked body and clear cooldowns for the new run.
4. **Lightning:** combine Chain Lightning with Loki, Polymorph, Bloodthirst, elemental perks,
   Corpse Blast and Battle Cry. Only the primary target/hit can trigger hit perks. An arc's
   killing blow grants score but no blast or cry. Direct kills and ordinary Corpse Blast
   cascades retain their existing behavior.
5. **Wolves:** kill wolves while hosted by either peer, including after ownership changes.
   No meat, pelts or trophies, even with CreatureLoot enabled. Ordinary untagged wolves
   outside the arena retain vanilla loot. Wave end removes surviving perk wolves.
6. **Commons:** All-rounder I shows every skill 10 higher (35 on wave 1 by default), with a
   higher combat damage range. Confirm bonuses survive ordinary respawns but disappear
   at run end and original skills restore. Iron Hide adds 5 armor per stack.
7. **Mages:** from wave 1 on the mage path (Mistlands on for others), combine Eitr Well (+25 per
   stack), Arcane Reserve (+10% to food eitr plus Eitr Well per stack), the mage's Arcane Flow (+20%
   regen per stack) and Spell Saver (-10% cost per stack). Time regen after the normal delay;
   cast with enough eitr for the discounted cost but less than the original cost.
8. **Offers/config:** compare normal and challenge offers; challenge picks still exclude
   Commons when higher tiers remain. Give Lucky and verify only subsequent offers improve.
   On a disposable profile, verify old default arrays migrate once and custom arrays survive.

Record version, host/guest, wave, perks, active curses and both peers' BepInEx logs for failures.
