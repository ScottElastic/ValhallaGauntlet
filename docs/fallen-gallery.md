# Fallen fighters' gallery

## Lifecycle

The host records the wave on which each fighter dies. Its existing HUD heartbeat sends a
separate, versioned gallery message only to run participants. Permission is granted only
during Spawning/Fighting, for a fighter who died on that wave and is still dead. The packet
contains the run ID, increasing sequence, arena bounds, overlook and living fighter ZDO IDs.
Remote clients accept only the server; the host uses the same receiver locally.

`GalleryLease` rejects other runs and duplicate/out-of-order packets. Permission expires after
six seconds of game time without renewal (a paused solo game does not time out). No client
requests can grant permission. Ending a run explicitly sends a release, and leaving the run
or starting another world clears local state.

`FallenGallery` substitutes camera positioning only while the local player is dead and has
permission. It suppresses `Game._RequestRespawn` before vanilla destroys the dead player and
changes streaming focus to the bed. This keeps the arena simulated, including when the host
dies. It does not change the player's transform, inventory, home point, debug camera flag or
death rules. The normal tombstone, skill loss, scoreboard and wipe detection remain intact.

Once permission ends, a consumed respawn request is reissued exactly once. If the normal
ten-second death delay has not elapsed, its original request is left alone. The normal respawn
and existing `GauntletRun.Respawned` teleport then return the fighter to the armory. Shutdown
never starts a new respawn. A respawn already loading cannot be intercepted by a late packet.

The camera starts above the armory wall, facing the arena. Free movement is bounded horizontally
and vertically and sphere-casts against the game's camera collision mask. Follow mode accepts
only the host's living roster and loaded, living characters, including bots. Losing a target
cycles to another or the overlook. The audio listener follows the view; the normal death fade
is hidden only while spectating. Vanilla camera, listener and fade behavior resume automatically.
No constructed seats or arena layout changes are required, keeping this independent of traps.

## Validation before merging

No game was launched, controlled or modified for this PR. Release builds package locally;
Debug verification must override `MOD_DEPLOYPATH` to a staging folder outside the game.
The lease test project is independent of Valheim and Unity. Runtime checks still required:

Verified during implementation: Release and staged Debug builds completed with zero warnings
or errors; `dotnet run --project tests/GalleryLease.Tests -c Release` passed all 21 assertions.
The remaining manual checks are:

- Two real players: kill the host while the remote player survives, then reverse roles.
  Confirm waves keep spawning, monsters remain simulated, and the camera/audio work.
- Exercise seat/free/follow, walls and floor bounds, a bot target, target death, disconnect,
  no available targets, chat, console, menus, solo pause, and different arena sizes/rotations.
- Beat a wave before and after the vanilla ten-second respawn delay. Confirm exactly one
  respawn, correct armory teleport, station restock, perks and tombstone behavior.
- Kill everyone; confirm the normal wipe ends the run. Stop and skip while someone watches.
  Die between waves and outside a run; those deaths must remain vanilla.
- Lose the host connection, quit while watching, reconnect, start a new run and load another
  world. Confirm no stuck camera/fade, respawn loop or failure to restore gear and skills.
- Check Mirror/Blackout and other camera mods, and test camera keys with the player's bindings.

Gamepad bindings and a physical gallery structure are outside this implementation. Release
numbering is intentionally left to integration with the concurrent traps feature.
