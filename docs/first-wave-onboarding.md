# First wave: onboarding checks (1.6.1)

1.6.1 adds no gameplay. It is about getting someone from installing the mod to fighting the
first wave in a few minutes, without the console, and asking them what they thought.

- **Gauntlet panel** (`Ui/GauntletPanel.cs`): opens once each time a player loads into a world
  (until they tick "Don't show this when I load a world"), and with F7 any time. Home, Arena
  Setup (host and admins only), How to Play and Join an Existing Arena.
- **Placement preview and spot finder** (`Arena/ArenaPlacement.cs`, `Arena/SiteSearch.cs`):
  the arena's edge drawn on the ground around the host, green or red with the reason, and a
  search of the ground within 64 m for the flattest spot that fits.
- **Results screen** (`Ui/GauntletHud.cs`, `Run/RunHighlights.cs`): highest wave beaten,
  difficulty, party, time, kills, bosses defeated, curses survived, secret rooms won, MVP and
  other awards, the fighters' table, a feedback invitation and the version, for screenshots.

The awards, the search order and the compass words have tests that need no game:
`dotnet run --project tests/Onboarding.Tests -c Release`.

## Network compatibility

Peers only have to match the minor version, so 1.6.0 and 1.6.1 play together. The results
screen's new numbers ride after everything 1.6.0 sends in the score message: a 1.6.0 game stops
reading before them, and a 1.6.1 game reading a 1.6.0 host's score finds none and shows the
1.6.0 numbers. The awards and party line are worked out on each game from the fighters' table
that both versions send.

## In-game checks

These are validation steps, not a claim that they've been done.

**Welcome, as a new player**

1. Fresh profile with only the mod and its dependencies, no `-console`. Load a world: about four
   seconds after you appear (after the Valkyrie intro for a new character) the panel opens.
2. Dying and respawning, teleporting, or opening the map doesn't open it again. Logging out to
   the menu and loading a world does.
3. Tick "Don't show this when I load a world", close, log out and back in: it stays closed.
   F7 still opens it, and the box is still ticked. Unticking it turns the welcome back on.
4. Esc closes the panel without opening the game menu. While it's open you can't walk or
   swing, and the mouse works.
5. P with the panel open does nothing; opening the perk panel or the black forge shop closes it.

**Host or admin: building without the console**

1. Home says there's no arena yet and offers **Create an Arena**. A friend who isn't an admin
   sees no setup button, and the line saying only the host or an admin can create one.
2. **Preview Here** closes the panel and draws the edge round you: the octagon, the armory
   (towards where you look) and the four pens. It follows you as you walk and turn.
3. Red reasons to try: next to your own buildings, at the spawn stones, on a steep hillside,
   at the shore, within 150 m of an existing arena. Each says what's wrong in plain words.
4. Green: F7 opens Arena Setup with **Build the Arena** enabled. Building puts you in the
   middle of the new floor and turns the preview off. Home now says where the arena is.
5. **Find a Spot Near Me** in rough or wooded ground: the top of the screen counts places
   checked, then a beacon and green edge mark the spot with its distance and direction.
   **Build the Arena** works from where you stand, without walking there.
6. Nowhere within 64 m works (deep in mountains, say): it says so, with the reason where you
   stand, and the preview goes back to following you.
7. **Place Portal Here** at spawn: the portal goes up a few metres ahead, and the setup page
   says where it stands. Walk through it: you come out upstairs in the armory.
8. Near an arena built with 1.5.x: the setup page says it needs a rebuild. **Rebuild** asks for
   a second click, then rebuilds in place and keeps the records.
9. During a run, the preview turns off and the setup buttons are disabled.

**Joining, as a friend**

1. Away from the arena, **Join an Existing Arena** names the portal, says how far and which way
   the portal and arena are (once your game knows of them) and **Mark It on My Map** pins them.
2. In the arena it tells you to press E at the rune stone.
3. On a dedicated server, an admin sees setup; a player who isn't one doesn't.

**Results screen**

1. Finish a run with two players and a bot: the screen shows the highest wave beaten,
   difficulty, "2 Vikings + 1 bot", time, kills, bosses, curses survived, secret rooms won,
   the awards and the table. It fits on a 1080p screen with ten fighters.
2. Solo: no awards. A dead heat: no MVP, shared names on the others.
3. The feedback line names F7. F7 opens the panel over the results screen (which steps aside),
   **Share Feedback** opens the GitHub Discussions page and **Report a Bug** a new issue.
4. After the 30 seconds are up, **Last Run's Results** on the panel's Home shows them again.
5. A 1.6.0 host with a 1.6.1 friend: the friend's screen shows the 1.6.0 numbers and the
   awards, with no errors in the log. A 1.6.1 host with a 1.6.0 friend: the friend's old
   score screen shows as before.
