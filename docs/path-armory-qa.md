# 0.25.0 path and armory QA

Reviewed the merged perk PR (#15) and Claude's direct-main updates 0.17.0–0.24.0,
especially path delivery, lockers, inventory rows, custom staves, ultimates and curses.
Claude's newer updates were commits, not additional PRs.

## Findings addressed

The reported session log records successful wardrobe stock for all three paths.
Wave 10 includes archer armor and 40 ArrowSilver; mage includes armor,
YggdrasilPorridge and MagicallyStuffedShroom. The game puts weapons at the top but
armor, ammunition and food at the bottom of inventories. The previous wardrobe
capacity retained a prefab's taller size, and the extra player row moves the
container panel down. These provide a likely explanation for why bots, which receive
equipment directly, could be armored while human players only found weapons.

The fix compacts supplied items into the first occupied rows and reapplies wardrobe
capacity around container initialization/loading. Stocking loads the latest saved
inventory before writing, then saves the compact positions. It does not discard
items or change quantities, qualities or custom data. Live UI/peer reproduction is
still required to confirm the reported symptom is resolved.

Early mage kits used ordinary armor. New apprentice items clone the existing mage
visuals with weaker armor (2 to 10 per piece) and +5% eitr regeneration each.
The source mage items and later kits are unchanged.

Three separate food tables share the same food quantities; the original table keeps
its unique arena identity role. Layout version 3 requires an arena rebuild.
The ready indicator follows the stamina bar as a sibling, so it does not inherit
the bar's fade. Its ready text and background are constant. The wave timer, lava
warning, TrollHeim and Polymorph curse code are unchanged.

## Automated validation

- Release build: passes; existing unused LiveTrap.Hits warning remains.
- Armory.Tests: 149 checks using real game Inventory/ItemData and compiled production
  loadout catalogs. Covers item identity/quantity/quality/custom-data preservation,
  unique compact slots, idempotence, tall/full inventories, all path tiers, arrows,
  eitr food and wave-10 apprentice gear.
- Existing PerkSheet, PerkHit, MonsterTraits, TwinBoss, TrapPlan, RagnarokWave,
  GalleryLease and CurseBallot suites all pass.

Build first, then run:

```powershell
dotnet build ValhallaGauntlet/ValhallaGauntlet.csproj -c Release
dotnet run --project tests/Armory.Tests -c Release -- ValhallaGauntlet/bin/Release/net48/ValhallaGauntlet.dll
```

## In-game checks still required

Use matching 0.25.x builds on host and guests. Between runs, use arena rebuild.

1. Fresh start: pick each path on host and guest. Warrior and archer must find chest,
   legs, helmet and cape alongside weapons; archer also gets 40 arrows. Mage gets
   staff, apprentice robe/trousers/hood and eitr food.
2. Start at wave 10: mage gets four-star apprentice gear and both porridge and stuffed
   mushrooms; archer gets armor and 40 silver arrows. Equip all custom robe pieces
   and verify their appearance on both peers and the 15% total eitr regeneration.
3. Leave gear in a wardrobe; reopen from the owning client after a restock and reconnect.
   Confirm gear persists, no duplicates occur and overflowing supplies land in front.
4. Check three tables for 1, 3 and 10 fighters: all supplies remain reachable,
   without overlap with pillars/lockers. Check the Buke Bucket sign from the armory.
5. Ultimate ready/used/intermission states at different UI scales: below stamina,
   readable, steady and visible when stamina fades. Wave and lava timers still work.
6. Smoke-test TrollHeim and the Polymorph curse with peers.
