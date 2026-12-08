# Ragnarök waves

## Design

Normal waves already permit older creatures, weighted down by tier falloff. Ragnarök makes
the mix deliberate: each participating biome gets representation, and subsequent picks go to
the affordable biome with the least threat budget spent so far. Star costs count towards that
allocation. Within a biome, the catalogue's species weights apply; a biome with many species
does not automatically dominate a smaller roster. Final spawn order uses the existing shuffle
and staggered group spawning.

`WavePlanner.KindFor` schedules the event every `RagnarokEvery` waves (default 5, 0 off), after
at least two progression tiers have unlocked. Priority is Boss, Ragnarök, Champion, Elite,
Normal. Boss slots are preserved rather than postponing events to a different wave. An empty
boss roster continues to use the original elite/champion fallback behavior.

`RagnarokWave.Begin` selects the newest available eligible tier plus randomly chosen older
tiers, up to `RagnarokBiomes` (default 3). It reserves the cheapest representative from each
selected tier before rolling their stars, ensuring the budget and body cap can accommodate
every tier. If two tiers cannot fit, the planner returns an ordinary wave. Only the selected
tiers participate in the subsequent weighted fill. The normal leftover-budget star upgrades
and cap are shared with other wave types.

Ragnarök is appended to the enum, preserving existing numeric values. It does not inherit
elite budget/star bonuses or champion leaders. The host owns the plan as before; existing
creature ZDOs replicate the results. No new RPC or HUD package fields are needed: the existing
biome label flags the event, while the start announcement and preview enumerate actual tiers.
The numeric progression tier still governs armory, perks, spoils and music. GauntletSpawner
already applies a shared faction on all clients, so cross-biome monsters fight the players.

## Validation

`dotnet run --project tests/RagnarokWave.Tests -c Release` exercises 1,980 mixed plans over
five difficulty multipliers, three party sizes, waves through 80 and multiple seeds. It checks
actual diversity, newest-tier inclusion, no future tiers, budgets, spent accounting, star limits
and spawn caps. Targeted cases cover schedule collisions, disabling, seeded determinism,
custom progression, roster-size bias, missing tiers, tiny/exact budgets, tiny caps, empty rosters,
custom star costs and settings for two/eight biomes. Non-event and boss plans are compared
with mixing disabled to verify their seeded output is unchanged.

Manual playtesting remains pending. No game or desktop control is needed to build this feature;
use Release, or point `MOD_DEPLOYPATH` at a workspace staging folder for Debug.

- Preview/start waves 5 and 10, then check 15 still brings its normal boss; repeat on Easy/Hard.
- Check intermission HUD, start announcement, staggered groups, kills, completion and restock.
- With two players, confirm both see the same event and creatures, and creatures remain allied
  after network ownership moves between players. Exercise a curse challenge and a fallen spectator.
- Disable the event, change its frequency/biome count, and verify the host's settings sync.
- Assess combat balance across early/late mixtures, especially large creatures in spawn pens.

This PR is stacked on the gallery branch and independent of Claude's traps work. Release
numbering is left for integration with the other pending feature PRs.
