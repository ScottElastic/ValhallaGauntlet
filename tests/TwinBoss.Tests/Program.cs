using ValhallaGauntlet.Waves;

int checks = 0, plans = 0;
void Check(bool condition, string why)
{
    if (!condition) throw new Exception(why);
    checks++;
}
WavePlan Plan(int wave, WaveSettings settings, int seed = 1, int players = 1,
    IList<WaveCreature> roster = null, IList<WaveBoss> bosses = null) =>
    WavePlanner.Plan(wave, players, roster ?? CreatureCatalog.Default.ToList(), bosses ?? CreatureCatalog.Bosses.ToList(), settings, new Random(seed));
List<SpawnOrder> Bosses(WavePlan plan) => plan.Orders.Where(o => o.Boss).ToList();
string Signature(WavePlan p) => $"{p.Kind}/{p.Tier}/{p.Budget}/{p.Spent}/{p.StarChance}/" +
    string.Join(",", p.Orders.Select(o => $"{o.Creature.Prefab}:{o.Level}:{o.Boss}:{o.Champion}:{o.BossIndex}:{o.BossHealthFraction}"));

foreach (int wave in new[] { 3, 6, 9, 12, 15, 18, 21, 24, 30, 60 })
foreach (float size in new[] { 0.2f, 0.6f, 1f, 1.5f, 3f })
foreach (int players in new[] { 1, 2, 8 })
foreach (int seed in Enumerable.Range(0, 20))
{
    var settings = new WaveSettings { TwinBossChance = 1f, SizeMultiplier = size, MaxSpawnsPerWave = 60 };
    WavePlan plan = Plan(wave, settings, seed, players);
    var bosses = Bosses(plan);
    string context = $"wave {wave}, size {size}, players {players}, seed {seed}";
    Check(plan.Kind == WaveKind.Boss && bosses.Count == 2, "Two bosses: " + context);
    Check(bosses[0].Creature.Prefab == bosses[1].Creature.Prefab && !ReferenceEquals(bosses[0], bosses[1]), "Separate copies of same boss: " + context);
    Check(bosses.All(b => b.Level == 1 && !b.Champion && b.BossCount == 2), "No stars or champion upgrades: " + context);
    Check(bosses[0].BossIndex == 0 && bosses[1].BossIndex == 1, "Stable twin identities: " + context);
    Check(plan.Orders.IndexOf(bosses[1]) == plan.Orders.IndexOf(bosses[0]) + 1, "Twins adjacent in spawn queue: " + context);
    float totalHealth = WavePlanner.BossHealthFor(bosses[0].Creature.Tier, settings);
    Check(bosses.All(b => b.BossHealthFraction == totalHealth / 2f), "Exactly half health each: " + context);
    Check(plan.Orders.Count <= WavePlanner.SpawnCap(settings), "Both count against spawn cap: " + context);
    float escortCost = plan.Orders.Where(o => !o.Boss).Sum(o => WavePlanner.CostOf(o.Creature, o.Level, settings));
    float expectedSpent = escortCost + plan.Budget * settings.BossBudgetShare;
    float tolerance = Math.Max(0.001f, plan.Budget * 0.00001f);
    Check(Math.Abs(plan.Spent - expectedSpent) <= tolerance && plan.Spent <= plan.Budget + tolerance, "Boss budget charged once: " + context);
    plans++;
}

Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 1 })).All(b => b.BossHealthFraction == 0.75f), "Two Eikthyrs at 75%");
Check(Bosses(Plan(6, new WaveSettings { TwinBossChance = 1 })).All(b => b.BossHealthFraction == 0.75f), "Two Elders at 75%");
Check(Bosses(Plan(9, new WaveSettings { TwinBossChance = 1 })).All(b => b.BossHealthFraction == 0.375f), "Two Bonemasses at 37.5%");
Check(WavePlanner.Describe(Plan(9, new WaveSettings { TwinBossChance = 1 })).Contains("2x Bonemass (boss, 37.5% health)"), "Preview preserves fractional health and count");
var strong = new WaveSettings { TwinBossChance = 0, BossHealth = 3f, LateBossHealth = 9f };
Check(Bosses(Plan(3, strong)).Single().BossHealthFraction == 3f, "Boss health can go above the game's own");
Check(Bosses(Plan(9, strong)).Single().BossHealthFraction == WavePlanner.MaxBossHealth, "Boss health is capped at MaxBossHealth");
var crowd = new WaveSettings { TwinBossChance = 0, UncountedFighters = 5 };
Check(Math.Abs(Bosses(Plan(3, crowd)).Single().BossHealthFraction - 1.5f * 2.25f) < 1e-5f, "Five fighters the game skips give a boss 2.25 times its share");
crowd.TwinBossChance = 1;
Check(Bosses(Plan(9, crowd)).All(b => Math.Abs(b.BossHealthFraction - 0.75f * 2.25f / 2f) < 1e-5f), "Twins split the raised share");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 0, UncountedFighters = 5, BossHealthPerExtraFighter = 0f })).Single().BossHealthFraction == 1.5f, "No raise when it's off");
Check(Math.Abs(Bosses(Plan(9, new WaveSettings { TwinBossChance = 0, UncountedFighters = 2, LateBossHealth = 9f })).Single().BossHealthFraction - 5f * 1.5f) < 1e-4f, "The raise goes on top of the capped share");
var lowHealth = new WaveSettings { TwinBossChance = 1, BossHealth = 0.05f, LateBossHealth = 0.05f };
Check(Bosses(Plan(3, lowHealth)).All(b => b.BossHealthFraction == 0.025f), "Minimum configured share divides to 2.5%, not clamped back to 5%");
var custom = new WaveSettings { TwinBossChance = 1, BossHealth = 0.8f, LateBossHealth = 0.4f };
WavePlan frozen = Plan(9, custom);
Check(Bosses(frozen).All(b => b.BossHealthFraction == 0.2f), "Custom late-boss health splits correctly");
custom.LateBossHealth = 1f;
Check(Bosses(frozen).All(b => b.BossHealthFraction == 0.2f), "Changing config mid-wave cannot change the second twin or a requeued twin");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 0 })).Single().BossHealthFraction == 1.5f, "Disabled chance restores single boss health");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 1, MaxSpawnsPerWave = 1 })).Single().BossHealthFraction == 1.5f, "Single-body cap uses one unsplit boss");
Check(Plan(3, new WaveSettings { TwinBossChance = 1, MaxSpawnsPerWave = 2 }).Orders.Count == 2, "Two-body cap can contain just twins");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 1, MaxSpawnsPerWave = 2, SizeMultiplier = 0.2f })).Count == 1, "Difficulty-scaled cap limits twins");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 1 }, roster: new List<WaveCreature>())).Count == 2, "Bosses can spawn without an escort roster");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 1 }, bosses: new List<WaveBoss>())).Count == 0, "No boss roster cannot create twins");
Check(Bosses(Plan(3, new WaveSettings { TwinBossChance = 1, BossWaves = false })).Count == 0, "Bosses disabled means no twins");
var fallback = Plan(15, new WaveSettings { TwinBossChance = 1 }, bosses: new List<WaveBoss> { new("Eikthyr", 0, "test") });
Check(Bosses(fallback).All(b => b.BossHealthFraction == 0.75f), "Fallback boss uses its own tier's health, not the wave tier");

foreach (int wave in new[] { 1, 2, 4, 5, 7, 8, 10, 20, 25 })
    Check(Signature(Plan(wave, new WaveSettings { TwinBossChance = 0 })) == Signature(Plan(wave, new WaveSettings { TwinBossChance = 1 })),
        $"Normal/Ragnarök wave {wave} unaffected by twin setting");
Check(Signature(Plan(3, new WaveSettings(), 321)) == Signature(Plan(3, new WaveSettings(), 321)), "Seeded chance and plan are deterministic");
int twins = Enumerable.Range(0, 1000).Count(seed => Bosses(Plan(3, new WaveSettings(), seed)).Count == 2);
Check(twins > 180 && twins < 320, "Default 25% chance produces both outcomes at a plausible frequency");
Console.WriteLine($"Twin bosses: {checks} assertions passed across {plans} forced-twin plans; {twins}/1000 chance rolls produced twins.");
