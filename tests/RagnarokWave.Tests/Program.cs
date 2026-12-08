using ValhallaGauntlet.Waves;

int checks = 0, mixedPlans = 0;
void Check(bool condition, string scenario)
{
    if (!condition) throw new Exception(scenario);
    checks++;
}
WavePlan Plan(int wave, WaveSettings s, int seed = 1, int players = 1, List<WaveCreature> roster = null) =>
    WavePlanner.Plan(wave, players, roster ?? CreatureCatalog.Default.ToList(), CreatureCatalog.Bosses.ToList(), s, new Random(seed));
string Signature(WavePlan p) => $"{p.Kind}/{p.Tier}/{p.Budget}/{p.StarChance}/" +
    string.Join(",", p.Orders.Select(o => $"{o.Creature.Prefab}:{o.Level}:{o.Boss}:{o.Champion}"));

var defaults = new WaveSettings();
Check(WavePlanner.KindFor(5, defaults) == WaveKind.Ragnarok, "First mix is wave 5");
Check(WavePlanner.KindFor(10, defaults) == WaveKind.Ragnarok, "Wave 10 mixes three unlocked biomes");
Check(WavePlanner.KindFor(15, defaults) == WaveKind.Boss, "Boss wins schedule collisions");
Check(WavePlanner.KindFor(1, new WaveSettings { RagnarokEvery = 1 }) == WaveKind.Normal, "Meadows alone cannot mix");
Check(WavePlanner.KindFor(5, new WaveSettings { RagnarokEvery = 0 }) == WaveKind.Normal, "Zero disables mixing");
Check(WavePlanner.KindFor(5, new WaveSettings { RagnarokEvery = -1 }) == WaveKind.Normal, "Negative cadence is disabled");
Check(WavePlanner.KindFor(5, new WaveSettings { WavesPerTier = 10 }) == WaveKind.Normal, "Custom progression delays mixing");
Check(WavePlanner.KindFor(15, new WaveSettings { BossWaves = false }) == WaveKind.Ragnarok, "Disabling bosses frees the slot");
Check(WavePlanner.KindFor(5, new WaveSettings { ChampionWaveEvery = 5 }) == WaveKind.Ragnarok, "Mix takes precedence over champion");
Check(WavePlanner.KindFor(0, defaults) != WaveKind.Ragnarok, "Invalid wave is never scheduled as a mix");

foreach (int wave in new[] { 1, 2, 3, 4, 6, 7, 9, 12, 15, 30 })
    Check(Signature(Plan(wave, defaults)) == Signature(Plan(wave, new WaveSettings { RagnarokEvery = 0 })),
        $"Non-mixed wave {wave} preserves RNG, boss, stars and budget");
Check(WavePlanner.BudgetFor(10, 3, WaveKind.Ragnarok, defaults) == WavePlanner.BudgetFor(10, 3, WaveKind.Normal, defaults),
    "No hidden elite budget bonus");
Check(WavePlanner.StarChanceFor(10, WaveKind.Ragnarok, defaults) == WavePlanner.StarChanceFor(10, WaveKind.Normal, defaults),
    "No hidden elite star bonus");

// Across difficulty, party size, progression and seeds: observable composition and accounting.
foreach (float size in new[] { 0.2f, 0.6f, 1f, 1.5f, 3f })
foreach (int players in new[] { 1, 2, 8 })
foreach (int wave in Enumerable.Range(1, 16).Select(n => n * 5).Where(w => w % 3 != 0))
foreach (int seed in Enumerable.Range(0, 12))
{
    var s = new WaveSettings { SizeMultiplier = size, MaxSpawnsPerWave = 60 };
    WavePlan p = Plan(wave, s, seed, players);
    string context = $"wave {wave}, size {size}, players {players}, seed {seed}";
    var tiers = p.Orders.Select(o => o.Creature.Tier).Distinct().ToList();
    Check(p.Kind == WaveKind.Ragnarok, "Affordable defaults remain mixed: " + context);
    Check(tiers.Count >= 2 && tiers.Count <= s.RagnarokBiomes, "Real biome diversity: " + context);
    Check(tiers.Contains(p.Tier) && tiers.All(t => t <= p.Tier), "Current biome included, future biomes excluded: " + context);
    Check(p.Orders.Count <= WavePlanner.SpawnCap(s), "Spawn cap: " + context);
    Check(p.Orders.All(o => o.Level >= 1 && o.Level <= s.MaxLevel && !o.Boss && !o.Champion), "Normal stars, no leaders: " + context);
    float cost = p.Orders.Sum(o => WavePlanner.CostOf(o.Creature, o.Level, s));
    float tolerance = Math.Max(0.001f, p.Budget * 0.00001f);
    Check(cost <= p.Budget + tolerance && Math.Abs(cost - p.Spent) <= tolerance, "Budget and spent agree: " + context);
    mixedPlans++;
}

var deterministic = new WaveSettings { RagnarokBiomes = 8 };
Check(Signature(Plan(25, deterministic, 123)) == Signature(Plan(25, deterministic, 123)), "Seeded plan is deterministic");
Check(Plan(25, deterministic).Orders.Select(o => o.Creature.Tier).Distinct().Count() == 8, "Eight-biome setting reaches all unlocked biomes");
Check(Plan(25, new WaveSettings { RagnarokBiomes = 2 }).Orders.Select(o => o.Creature.Tier).Distinct().Count() == 2, "Two-biome setting is respected");
var combinations = Enumerable.Range(0, 30).Select(seed => WavePlanner.Biomes(Plan(25, defaults, seed))).Distinct().Count();
Check(combinations > 3, "Older biomes vary across seeds");
Check(WavePlanner.Describe(Plan(10, defaults)).Contains("Ragnarök"), "Preview names the event");
Check(WavePlanner.Describe(Plan(10, defaults)).Contains(WavePlanner.Biomes(Plan(10, defaults))), "Preview names the actual mixture");

// Synthetic rosters verify graceful fallback and that biome weight is independent of roster size.
var small = new List<WaveCreature> { new("Old", 0, 2), new("New", 1, 3) };
var tiny = new WaveSettings { BaseBudget = 4, BudgetGrowth = 1 };
Check(Plan(5, tiny, roster: small).Kind == WaveKind.Normal, "Insufficient budget falls back to normal");
Check(Plan(5, new WaveSettings { MaxSpawnsPerWave = 1 }).Kind == WaveKind.Normal, "One-body cap cannot claim a mixture");
Check(Plan(5, defaults, roster: new List<WaveCreature> { new("Only", 0, 1) }).Kind == WaveKind.Normal, "Single available tier falls back");
Check(Plan(5, defaults, roster: new List<WaveCreature>()).Kind == WaveKind.Normal, "Empty roster does not claim mixing");
Check(Plan(5, defaults, roster: new List<WaveCreature> { new("Future", 7, 1) }).Orders.Count == 0, "Future-only roster cannot leak progression");
var exact = Plan(5, new WaveSettings { BaseBudget = 5, BudgetGrowth = 1 }, roster: small);
Check(exact.Kind == WaveKind.Ragnarok && exact.Orders.Count == 2 && exact.Spent == 5, "Exact-budget two-biome wave succeeds");
var twoSlots = Plan(25, new WaveSettings { MaxSpawnsPerWave = 2, RagnarokBiomes = 8 });
Check(twoSlots.Kind == WaveKind.Ragnarok && twoSlots.Orders.Select(o => o.Creature.Tier).Distinct().Count() == 2,
    "Tiny spawn cap preserves both selected biomes");
var missingTop = Plan(10, defaults, roster: small);
Check(missingTop.Kind == WaveKind.Ragnarok && missingTop.Orders.Select(o => o.Creature.Tier).Distinct().Count() == 2,
    "Sparse roster uses newest available tier and older tier");

var uneven = new List<WaveCreature> { new("OneOld", 0, 1), new("OneMiddle", 1, 1) };
uneven.AddRange(Enumerable.Range(0, 40).Select(n => new WaveCreature("ManyNew" + n, 2, 1)));
var balanced = Plan(10, new WaveSettings { BaseBudget = 60, BudgetGrowth = 1, MaxLevel = 1, RagnarokBiomes = 3 }, roster: uneven);
Check(balanced.Orders.GroupBy(o => o.Creature.Tier).All(g => g.Count() == 20), "Forty-species biome gets no advantage over one-species biome");

var customStars = new WaveSettings { LevelCostFactor = 2f, RagnarokEvery = 1, BossWaves = false, MaxLevel = 5 };
var custom = Plan(20, customStars);
Check(Math.Abs(custom.Orders.Sum(o => WavePlanner.CostOf(o.Creature, o.Level, customStars)) - custom.Spent) < 0.01f,
    "Non-default star cost is accounted for");
Console.WriteLine($"Ragnarök: {checks} assertions passed across {mixedPlans} mixed plans and targeted edge cases.");
Console.WriteLine(WavePlanner.Describe(Plan(5, defaults)));
Console.WriteLine(WavePlanner.Describe(Plan(10, defaults)));
