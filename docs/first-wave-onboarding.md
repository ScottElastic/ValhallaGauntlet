# First wave onboarding checks (1.6.3)

The goal is to get a new party through the portal and into wave one without using the console.

- **Gauntlet panel** (`Ui/GauntletPanel.cs`) opens once per world on the device. F7 opens
  Home, Arena Setup (host and admins only), How to Play and Join an Existing Arena.
- **Entrance and recovery** (`Arena/ArenaPortal.cs`) puts the entrance before the walls in F7.
  If an older arena has no working portal, idle players inside can look for a safe way out.
- **Placement preview and spot finder** (`Arena/ArenaPlacement.cs`, `Arena/SiteSearch.cs`):
  the arena's edge drawn on the ground around the host, green or red with the reason, and a
  search of the ground within 64 m for the flattest spot that fits.
- **Results screen** (`Ui/GauntletHud.cs`, `Run/RunHighlights.cs`): highest wave beaten,
  difficulty, party, time, kills, bosses defeated, curses survived, secret rooms won, MVP and
  other awards, the fighters' table, a feedback invitation and the version, for screenshots.

Run the setup, site selection, compass and awards tests outside Valheim with
`dotnet run --project tests/Onboarding.Tests -c Release`.

## Network compatibility

Test with 1.6.3 throughout the party first. The mod checks the minor version, and 1.6.2 keeps the 1.6.1 wire format. The results
screen's new numbers ride after everything 1.6.0 sends in the score message: a 1.6.0 game stops
reading before them, and a 1.6.1 game reading a 1.6.0 host's score finds none and shows the
1.6.0 numbers. The awards and party line are worked out on each game from the fighters' table
that both versions send.

## In-game checks

These are validation steps, not a claim that they've been done.

**Welcome, as a new player**

1. Use a fresh profile with only the mod and its dependencies and no `-console`. Load a new
   disposable world. About four seconds after you appear, once the intro ends, the panel opens.
2. Respawn, teleport, log out and reload that world. The panel stays closed. F7 opens it.
   A second, unseen world gets a welcome. Mod manager profiles may share Unity preferences.
3. Tick "Don't welcome me in new worlds". Visit another new world and check F7 still works.
   Untick the box and check the next unseen world.
4. Esc closes the panel without opening the game menu. While it's open you can't walk or
   swing, and the mouse works.
5. P with the panel open does nothing; opening the perk panel or the black forge shop closes it.

**Host or admin building without the console**

1. Check **Create an Arena** appears for the host or admin only. Preview, search and build
   should be disabled until there's an entrance.
2. Near the world spawn stones, face dry ground and choose **Place Portal Here**. Check it appears 4 m ahead
   and the unlinked portal explains that the arena still needs building. Cancel a move and
   verify the original entrance remains. Confirm a move and check that only one portal remains.
3. Travel to open ground and use **Preview Here**. Walk and turn. Check the octagon, armory
   and pens follow. Try a site with the entrance within 40 m of the armory or a pen corner.
   Verify the rejection also applies when rebuilding into a larger footprint.
4. Test the red messages near buildings, spawn stones, steep hills, water and another arena.
   On a green site, press F7 and choose **Build the Arena**. Check the site details and
   terrain warning. Cancel and verify the ground, trees and ruins are unchanged.
5. Try **Find a Spot Near Me**. Check the progress counter, distance, direction, beacon and
   green outline. If no site fits within 64 m, check the explanation and following preview.
   Change the site or settings before confirming and check that an invalid build is refused.
6. On a valid site, choose **Confirm Build**. Verify the preview stops and you arrive on
   the floor. Travel both ways via the upstairs portal. Have a guest enter from world spawn, go
   downstairs and turn right through the gate. Gather, use E at the rune stone, choose with
   P, gear up and ring the bell. During the run check that setup and moving are disabled.
7. On a copy of a 1.5.x world, empty the containers, check the rebuild warning, confirm twice
   and verify the records survive. A 1.6.x arena should work without rebuilding.

**Outside armory doors**

1. On a new build, approach on foot. Use **F7 → Join an Existing Arena → Mark It on My Map**.
   Check the Armory doors pin, the torches, the sign and both hinges. Walk through both ways.
2. Leave both doors open. Start at the rune stone. Check both close immediately on host and
   guest. Try opening them during initial gearing, a wave, a break and a secret room.
   Confirm the inner gate still opens between waves and the upstairs portal still works.
3. Verify both doors unlock after a manual stop and a wipe. Rejoin after an interrupted run
   and verify the orphan cleanup releases both locks. Check ordinary player doors still work.
4. Test an existing 1.6.2 arena before a rebuild. It should work and show no exterior pin.
   End the run and empty containers. Rebuild and verify the entry, portal, records and pin.

**Recovering from a missing entrance**

1. In a separate disposable world with the console enabled, use `arena build` before placing
   any entrance. Check **F7 → Leave Arena** from inside. Verify a clear, dry landing outside
   the walls. If no safe landing exists, the player should stay put and see a reason.
2. Check the option is unavailable outside, during combat or with a linked armory portal.
   Place the missing entrance near world spawn and verify normal travel resumes.

**Joining, as a friend**

1. Away from the arena, **Join an Existing Arena** names the portal, says how far and which way
   the portal and arena are (once your game knows of them) and **Mark It on My Map** pins them.
2. In the arena it tells you to press E at the rune stone.
3. On a dedicated server, an admin sees setup; a player who isn't one doesn't.

**Returning after a wipe**

1. With no bed claimed, let the whole party fall. Check you can see the portal from world spawn
   and walk back through to the armory. Repeat with a claimed bed and verify normal bed respawn.

**Results screen**

1. Finish a run with two players and a bot: the screen shows the highest wave beaten,
   difficulty, "2 Vikings + 1 bot", time, kills, bosses, curses survived, secret rooms won,
   the awards and the table. It fits on a 1080p screen with ten fighters.
2. Solo: no awards. A dead heat: no MVP, shared names on the others.
3. The feedback line names F7. F7 opens the panel over the results screen (which steps aside),
   **Share Feedback** opens [How far did you get?](https://github.com/ScottElastic/ValhallaGauntlet/discussions/17) and **Report a Bug** a new issue.
4. After the 30 seconds are up, **Last Run's Results** on the panel's Home shows them again.
5. A 1.6.0 host with a 1.6.2 friend: the friend's screen shows the 1.6.0 numbers and the
   awards, with no errors in the log. A 1.6.2 host with a 1.6.0 friend: the friend's old
   score screen shows as before.
