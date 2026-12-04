# Valhalla Gauntlet

An open-source Valheim mod: an arena survival mode. Players are chained together in a walled
octagon and fight wave after wave of monsters, restocking gear and food from the armory
between waves.

**Status: 0.1.0, the arena builder.** Everyone who plays needs the mod. The player-facing
description lives in [ValhallaGauntlet/README.md](ValhallaGauntlet/README.md) (it doubles as
the Thunderstore page).

## Project layout

```
ValhallaGauntlet.sln
ValhallaGauntlet/              the BepInEx plugin
  ValhallaGauntletPlugin.cs    entry point: binds config, registers the console command, applies patches
  ArenaCommand.cs              `arena` console command
  GauntletConfig.cs            tuning knobs (server-synced, admin-only)
  Arena/
    ArenaLayout.cs             where every piece goes: pure geometry, no world access
    ArenaBuilder.cs            `arena build / clear / info`: site check, clearing, terrain, placement
    ArenaPieces.cs             marks arena pieces and keeps them intact (Harmony patches)
  Package/                     Thunderstore manifest + icon
scripts/publish.ps1            post-build: deploy (Debug) or package (Release)
```

## Setup

You need:

- Valheim (Steam), with [BepInExPack_Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/)
  and [Jotunn 2.30.3](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) installed into the game
  folder (or an r2modman profile, see below)
- [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer (no Visual Studio required; Rider or VS work too)

Then:

```powershell
Copy-Item Environment.props.example Environment.props   # edit VALHEIM_INSTALL if needed
dotnet build ValhallaGauntlet.sln
```

The first build runs Jotunn's pre-build task, which writes "publicized" copies of the game
assemblies to `valheim_Data/Managed/publicized_assemblies` (regenerated after game updates),
so the mod can use the game's private members. A Debug build then copies
`ValhallaGauntlet.dll` to `BepInEx/plugins/ValhallaGauntlet/`.

Using an r2modman profile instead of the game folder? Set `BEPINEX_PATH` (and `MOD_DEPLOYPATH`)
in `Environment.props` to the profile's BepInEx folder.

Always build the **solution**, not the `.csproj`: Jotunn finds `Environment.props` through the
solution directory.

## Testing

Start Valheim with `-console`, load a world and press F5. A Debug build logs to
`BepInEx/LogOutput.log`.

A Release build (`dotnet build ValhallaGauntlet.sln -c Release`) writes a Thunderstore zip
to `ValhallaGauntlet/bin/Release/`.

## Design

- **Everyone runs the mod** (`NetworkCompatibility: EveryoneMustHaveMod`, minor version must
  match). That allows custom pieces, client-side physics for the tethers, and client UI.
- **The arena is built from vanilla pieces** by `arena build`: the ground is levelled and paved
  through the game's own terrain operations, then walls, cover, gates and the armory are placed
  around the player. Arena pieces are tagged so they can't be damaged or dismantled.
- **Runs are temporary:** skills and inventory are saved when a run starts and restored when it
  ends, so a run at skill 100 doesn't touch a character's real progress.
- **Tethers** are a distance constraint between partners, solved on each player's own machine
  for their own character, drawn like a harpoon line.

## Roadmap

1. Repo skeleton, `arena build` / `arena clear`, armory and gates
2. Round loop: waves, gear and food restocks, per-player scaling
3. Skill and inventory snapshot/restore, death rules, reset
4. Tethers: prototype against a tame creature, then with a second player
5. HUD, scoring, polish

## Contributing

Issues and pull requests are welcome. Keep changes small and say what you tested in game.

## License

MIT, see [LICENSE](LICENSE).
