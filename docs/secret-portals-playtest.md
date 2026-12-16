# Secret portals and combat playtest

Use a test world with the same five-portal build on every client and the server.
The first two-portal build has the same version number. Stop between runs with `arena stop`.
Only the host or an admin leading a dedicated run should issue these commands.
A late start is fine. Clear the target wave in combat to earn the portal.

In the rebuilt candidate, check that a center trap stays hidden while the portal is open.
Try a break with a sweeping log in the middle. Ignore the portal, then verify the log
returns when the next wave begins. Separately, enter a trial and check that the same
trap returns on the resumed break without hitting anyone until combat starts.

| Start | What to try | Expected result |
| --- | --- | --- |
| `arena start 5` | Ignore the center portal and ring the bell. | The portal vanishes when wave 6 begins. No penalty. |
| `arena start 5` | After the clear, press E at the portal. Fight solo on Normal. | Three packs of eight. Eight two-star boars overall. Win 10 coins and one extra perk pick. |
| `arena start 5` | Enter with coins and let the boars win. | The run ends. Check the score screen, restored personal gear and absence of a vault tombstone. |
| `arena start 10` | Clear the wave, enter the tar and circle the vault. | You slow down. Twelve leeches in three packs swim, pursue and bite. Check they stay visible and hittable at the walls. Win 10 coins and one pick. Movement returns to normal on exit. |
| `arena start 15` | Defend the camp. Watch one Dvergr shoot, then stand between it and a barrel. | Shots that hit barrels reduce integrity. A barrel turns red at two hits. Protect one through the last kill to earn 10 coins and one pick. |
| `arena start 15` | Let the barrels break. Separately, let the team fall. | Lose all carried and stashed run coins if the barrels break. Wave 16 follows with companions, ballistas and bolt ranks intact. A full wipe ends the run. |
| `arena start 20` | Choose Archer, Loki's Ambush and Valkyrie. Try F first, then R. | Both show rank 4. Flight lasts 11.5 seconds. F does not trigger Forsaken power. Each charge works once, both return next wave. Check `arena ult`. |
| `arena start 10` | As Archer, cast Ambush before enemies arrive, then against a group. | No charge lost on an empty arena. Four targets at rank 1. Against bosses, check the shorter pin. |
| `arena start 20` | Take the portal, step on and off the altar, then let a berserker hit you. | Check the stone model and glow. Hold for 25 seconds total in 60. Knockback should interrupt progress. Two players together earn no extra time. Win 10 coins and one pick. |
| `arena start 25` | Run past an unmarked brazier first. Then follow the turquoise rings. | Only the next brazier counts. After six distinct circles, return to the center before 30 seconds. Check wolves and fenrings pursue. Win 10 coins and one pick. |
| `arena start 20` or `arena start 25` | Stay alive away from the objective until the timer expires. | Lose all run coins, including stashes. No extra pick. Continue with your gear and purchased defenses. |
| `arena start 30` | Clear the wave. | No more optional rooms. |

## Follow-up checks

- Start in the arena that had stuck Gammeltrolls. Old stone bodies and thrown logs should
  clear as the run starts. During a Deep North wave, watch a Gammeltroll throw a log and
  turn to stone. After landing or dying, the leftover props should clear on the next
  one-second check. Ordinary tree logs and anything outside the arena should stay put.
- With Loki’s Trick, hit the last wave enemy repeatedly. It should stay hostile even
  with summons in the arena. If you kill the last hostile while another monster is
  charmed, the charm should drop within a second once the spawn queue is empty.
- With Armored Horde, compare waves with and without Chain Lightning. Arcs should
  still jump between targets. Only Thor’s Wrath should light up the point of impact
  with a separate lightning flash.

- During a break, run `arena curse none`, then `arena curse snow`. Make a loop, double back,
  and follow a monster. Compare speed in fresh and packed snow. Check traps, raised steps,
  the armory and the next break. Compare tracks on two clients, including a late join.
  Look for “Snow surface active” and “Fresh snow movement” in the BepInEx log.
- Compare the Asksvin and moose with a wolf. Stand still, then move away while an enemy
  passes. Check pursuit, actual damage, switching targets after a kill and returning to
  follow. Verify they ignore players and tames, and stand down during breaks and trials.
- On wave 15, watch Yagluth before casting Thor’s Wrath, then cast it with several targets.
  Note whether the flashes start before the cast, persist after the lightning or appear
  inside the vault. A timestamp or clip would narrow down the source.

For a funded raid test, start earlier and bank curse challenge and Golden Fuling rewards.
Buy a companion and ballista, then Tempered bolts at the black forge. Check the shop damage
at wave 16, which should read 130, 162 and 195 across the three levels. Check a second
ballista inherits the team bonus. Compare time to clear with and without bought defenses.

In each room, check footing, torch visibility, camera clipping, enemy pathfinding and the
return to daylight. Check that the original curse vote and gear survive. If a creature gets
stuck, `arena skip` during the trial cancels it without paying or charging the team.

With two players, try withdrawing before the second player agrees. Then enter together,
let one fall and win with the other. Check both rewards. Repeat with both falling and verify the run ends. Try stopping during the fight
and disconnecting the dedicated leader. Everyone should return to solid ground with
their original gear on run end. Record difficulty, player count, time, remaining health
and barrels, and the affected client's log for any unexpected result.
