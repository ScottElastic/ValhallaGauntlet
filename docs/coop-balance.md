# Co-op balance playtest • 1.6.0

Use a test world and matching builds on both players and the server. Stop the run and empty the arena containers before the host uses `arena rebuild` once. This replaces arena pieces, repairs the floor and preserves arena records.

## Perk review

The [player guide](player-guide.md) lists all 45 perks. Before path filtering, there are 16 Common, 13 Rare, 11 Epic and 5 Legendary cards. The odds of drawing each color are unchanged.

| Decision | Reason to test |
| --- | --- |
| Bloodthirst moves from Common to Epic and caps at 8% healing | Multi-hit builds can heal through a crowd. Watch whether Mending and healing mead matter more now. |
| Lucky moves from Common to Rare | Early Lucky affects every later pick. It should cost a meaningful choice. |
| Yeeter moves from Epic to Rare, Loki's Trick from Legendary to Epic | Both lose value on bosses. Displacement or turning a monster can interrupt the party's focus. |
| Splitting Shot and Corpse Blast move from Epic to Legendary | Full-strength extra arrows and explosions can clear a crowd. Split Cast stays Epic because each projectile deals 75%. |
| Undying stays Legendary with one cleansing save | Check that poison and fire stop ticking, a second lethal hit after immunity kills you and the next wave restores the charge. |
| First Blood, Last Stand and Thunderhead join all paths | Try a target at 80% health, a direct hit at 35% player health and a volley with Thunderhead ready. Only the first eligible hit should spend the six-second charge. |

## Late waves on Normal

The planner ran 250 seeds per row with two fighters, 60 spawns maximum and no forced curse. Counts exclude bosses. Percentages include leftover budget spent on extra stars.

| Wave | Regular monsters before → after | Two stars | Two random traits |
| --- | ---: | ---: | ---: |
| 20 | 41.6 → 41.6 | 45.7% → 45.7% | 12.9% → 12.9% |
| 29 | 48.1 → 45.5 | 34.4% → 65.3% | 15.0% → 41.7% |
| 30 | 26.6 → 26.3 | 50.2% → 82.0% | 15.4% → 44.9% |
| 32 | 59.8 → 59.4 | 54.9% → 87.4% | 15.0% → 45.1% |

The biggest risk is a horde curse on top of two random traits. Compare the same archer and mage pairing at waves 20, 29, 30 and 32. Record kill time, deaths and active curses. If late waves feel exhausting, try lowering SecondTraitChance first.

## Two-player checks

- Check both rows of wardrobes face the aisle and the hinges sit on the outer jambs. Bring a pet and summons through the middle of the open double gate. Both leaves should close when the wave begins and reopen at the break. Check the floor after a boss slam and reload.
- Use `arena curse mirror` and strafe past each other. Nameplates should stay over heads and read normally. Use `arena curse fast` separately to look for blue flashes.
- Buy an animal and a star. The buyer cannot buy another species while the first is dead. A teammate can still buy one. Verify dismissal frees the slot.
- Buy a ballista and let one Viking fall. Press **4** and wait. Check the ballista stays still and holds fire. Aim at empty ground near a monster and left-click. Check for a deliberate miss with no lock-on. Fire with **Space** after the gray crosshair turns white. Verify a moving target requires leading and a held button never repeats. With two fallen players, press **4** together on a single mount and confirm only one gets the camera. Switch mounts or press **1** and check automatic targeting resumes. Test friendly targets and respawn at the break. Repeat with the other player hosting.
- Start in the Meadows as a mage. Check the Rock Slinger icon, stone crown and casting effects on both clients. Fire at grouped enemies without damage perks and look for a single blunt hit, no burning or splash, and no dropped stones. Check the Galdr upgrade, Split Cast and the usual fire or frost staff separately.
- Check the Plains archer wardrobe, Deep North mage wardrobe and food rotation. Look for wood left by Gammeltroll throws.
