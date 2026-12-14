using ValhallaGauntlet.Run;
using ValhallaGauntlet.Waves;

int checks = 0, plans = 0;
foreach (string name in new[] { "TrollFrost_Dead", "TrollFrost_Frac", "TrollFrost_Frac_arm",
    "TrollFrost_Frac_legs", "PineTree_Snow_log_half_frost_troll" })
{
    Check(TrollDebris.Remove(name, true, false, 0), "Clear troll debris on the floor");
    Check(!TrollDebris.Remove(name, false, false, 0) && !TrollDebris.Remove(name, true, true, 0) &&
        !TrollDebris.Remove(name, true, false, -4) && !TrollDebris.Remove(name, true, false, 4200), "Stay inside arena");
}
foreach (string name in new[] { "TrollFrost", "PineTree_Snow_log_half", "PineTree_Snow_log_XL", "Stone",
    "TrophyFrostTroll", "trollsnow_throw_projectile", "wood_pole_log", "TrollFrost_Dead_custom" })
    Check(!TrollDebris.Remove(name, true, false, 0), "Preserve unrelated objects and live attacks");
void Check(bool condition, string scenario)
{
    if (!condition) throw new Exception(scenario);
    checks++;
}
int Bits(MonsterTrait value) => MonsterTraits.Kinds.Count(t => (value & t) != 0);
WavePlan Plan(int wave, WaveSettings s, int seed = 1, int players = 1) =>
    WavePlanner.Plan(wave, players, CreatureCatalog.Default.ToList(), CreatureCatalog.Bosses.ToList(), s, new Random(seed));
string Bodies(WavePlan p) => $"{p.Kind}:{p.Budget}:{p.Spent}:" + string.Join(",", p.Orders.Select(o => $"{o.Creature.Prefab}/{o.Level}/{o.Boss}/{o.BossHealthFraction}"));
string Traits(WavePlan p) => string.Join(",", p.Orders.Select(o => o.Traits));

Check((int)Curse.FloorIsLava == 15 && (int)Curse.FastHorde == 16 && (int)Curse.VampiricHorde == 19 && (int)Curse.Polymorph == 20,
    "Existing curse network numbers stay fixed, four Horde curses and Polymorph append");
Check((int)MonsterTrait.Fast == 1 && (int)MonsterTrait.Vampiric == 8 && (int)MonsterTrait.Giant == 16 &&
      (int)MonsterTrait.Regenerating == 32 && (int)MonsterTrait.Fiery == 64 && (int)MonsterTrait.Unstoppable == 128 &&
      (int)MonsterTrait.Vomiting == 256 && (int)MonsterTraits.All == 511 && MonsterTraits.Kinds.Length == 9, "Trait bits are fixed; new traits append");
const MonsterTrait HordeTraits = MonsterTrait.Fast | MonsterTrait.Armored | MonsterTrait.Explosive | MonsterTrait.Vampiric;
Check((int)Curse.SeeingStars == 21 && (int)Curse.VomitingHorde == 22 &&
    CurseTraits.From(new[] { Curse.VomitingHorde }) == MonsterTrait.Vomiting, "Vomiting Horde appends and forces tar");
var horde = new[] { Curse.FastHorde, Curse.ArmoredHorde, Curse.ExplosiveHorde, Curse.VampiricHorde };
for (int i = 0; i < horde.Length; i++)
    Check(CurseTraits.From(new[] { horde[i] }) == MonsterTraits.Kinds[i], "Each Horde curse guarantees its corresponding trait");
Check(CurseTraits.From(horde.Concat(horde)) == HordeTraits, "Repeated curse mappings never multiply traits");
Check(CurseTraits.From(new[] { Curse.Vampire, Curse.GlassCannon, Curse.FloorIsLava }) == MonsterTrait.None,
    "Existing player Vampire and other curses do not grant monster traits");

foreach (int forcedBits in Enumerable.Range(0, 16).Concat(new[] { 48, 127, 192, 255, 256, 511 }))
foreach (float chance in new[] { 0f, 0.2f, 1f })
foreach (int wave in new[] { 1, 3, 4, 30 })
foreach (int seed in Enumerable.Range(0, 100))
{
    MonsterTrait forced = (MonsterTrait)forcedBits;
    var s = new WaveSettings { TraitChance = chance, FirstTraitWave = 4, ForcedTraits = forced, SecondTraitChance = 0f };
    MonsterTrait result = MonsterTraits.Roll(wave, false, s, new Random(seed));
    Check((result & forced) == forced, "Curse guarantees survive random selection and first-wave gates");
    Check((result & ~MonsterTraits.All) == 0, "No unknown trait bits");
    Check(Bits(result) >= Bits(forced) && Bits(result) <= Math.Min(MonsterTraits.Kinds.Length, Bits(forced) + 1), "At most one random extra, no stacking duplicate");
    if (wave < 4 || chance == 0) Check(result == forced, "Disabled/early random traits still allow curses only");
    if (wave >= 4 && chance == 1) Check(Bits(result) == Math.Min(MonsterTraits.Kinds.Length, Bits(forced) + 1), "Guaranteed random draw adds a distinct available trait");
    Check(MonsterTraits.Roll(wave, true, s, new Random(seed)) == MonsterTrait.None, "Bosses including twins are always exempt");
}

foreach (int wave in Enumerable.Range(1, 30))
foreach (float difficulty in new[] { 0.6f, 1f, 1.5f })
foreach (int players in new[] { 1, 4 })
foreach (int seed in Enumerable.Range(0, 8))
{
    var on = new WaveSettings { TraitChance = 1f, FirstTraitWave = 1, SizeMultiplier = difficulty, ForcedTraits = MonsterTrait.Armored, TwinBossChance = 1f, SecondTraitChance = 0f };
    var off = new WaveSettings { TraitChance = 0f, SizeMultiplier = difficulty, TwinBossChance = 1f };
    WavePlan p = Plan(wave, on, seed, players), control = Plan(wave, off, seed, players);
    Check(Bodies(p) == Bodies(control), "Traits preserve roster, budgets, levels, boss health and wave kind");
    Check(p.Orders.Where(o => !o.Boss).All(o => (o.Traits & MonsterTrait.Armored) != 0 && Bits(o.Traits) == 2), "Every escort gets cursed armor plus one other trait");
    Check(p.Orders.Where(o => o.Boss).All(o => o.Traits == MonsterTrait.None), "Twin-boss plans exclude both bosses");
    Check(control.Orders.All(o => o.Traits == MonsterTrait.None), "Random off and no curse yields no traits");
    Check(Traits(p) == Traits(Plan(wave, on, seed, players)), "Seeded trait assignment deterministic");
    plans++;
}

var forcedOnly = new WaveSettings { TraitChance = 0f, FirstTraitWave = 100, ForcedTraits = CurseTraits.From(new[] { Curse.ExplosiveHorde }) };
Check(Plan(1, forcedOnly).Orders.All(o => o.Traits == MonsterTrait.Explosive), "Forced trait works on wave 1 with random traits disabled");
Check(Plan(3, new WaveSettings { TraitChance = 1f }).Orders.Where(o => !o.Boss).All(o => o.Traits == MonsterTrait.None), "Default first trait wave protects the first biome");
var frozen = Plan(4, new WaveSettings { TraitChance = 1f });
string recorded = Traits(frozen);
var queue = new Queue<SpawnOrder>(frozen.Orders);
SpawnOrder requeued = queue.Dequeue();
queue.Enqueue(requeued);
Check(recorded == Traits(frozen) && frozen.Orders.Contains(requeued), "Requeue reuses the trait-bearing spawn order");
Check(MonsterTraits.Leech(100f, -40f) == 25f, "Leech cannot pay for overkill damage");
Check(MonsterTraits.Leech(100f, 100f) == 0f && MonsterTraits.Leech(100f, 110f) == 0f, "Blocked hits and health gain grant no leech");
Check(MonsterTraits.Leech(100f, 80f) == 5f, "Leech returns 25% of actual lost health");
Check(MonsterTraits.BurstDamage(-1) == 20 && MonsterTraits.BurstDamage(99) == 90, "Explosion damage stays within supported tier bounds");
Check(MonsterTraits.Names(MonsterTrait.Fast | MonsterTrait.Armored) == "Fast, Armored", "Names expose all traits");
Check(WavePlanner.Describe(Plan(1, forcedOnly)).Contains("[Explosive]"), "Preview displays trait tags");
// The chance climbs with the waves, to a ceiling.
var ramp = new WaveSettings();
Check(MonsterTraits.ChanceFor(3, ramp) == 0f && Math.Abs(MonsterTraits.ChanceFor(4, ramp) - 0.2f) < 1e-5f, "No random traits before FirstWave, Chance on it");
Check(Math.Abs(MonsterTraits.ChanceFor(9, ramp) - 0.3f) < 1e-5f && Math.Abs(MonsterTraits.ChanceFor(19, ramp) - 0.5f) < 1e-5f, "The chance climbs ChancePerWave a wave");
Check(Math.Abs(MonsterTraits.ChanceFor(40, ramp) - 0.6f) < 1e-5f, "The chance stops at MaxChance");
Check(MonsterTraits.ChanceFor(40, new WaveSettings { TraitChance = 0.8f }) == 0.8f, "A MaxChance below Chance doesn't lower it");
Check(MonsterTraits.ChanceFor(40, new WaveSettings { TraitChancePerWave = 0f }) == 0.2f, "No climb keeps Chance");
Check(MonsterTraits.ChanceFor(40, new WaveSettings { TraitChance = 0f }) == 0f, "Chance 0 turns random traits off at every wave");

// A second trait, from SecondTraitWave.
var both = new WaveSettings { TraitChance = 1f, FirstTraitWave = 1, SecondTraitWave = 10, SecondTraitChance = 1f };
for (int seed = 0; seed < 300; seed++)
{
    Check(Bits(MonsterTraits.Roll(9, false, both, new Random(seed))) == 1, "No second trait before SecondTraitWave");
    Check(Bits(MonsterTraits.Roll(10, false, both, new Random(seed))) == 2, "A sure second trait is a different one");
    both.ForcedTraits = MonsterTrait.Armored;
    MonsterTrait cursed = MonsterTraits.Roll(12, false, both, new Random(seed));
    Check((cursed & MonsterTrait.Armored) != 0 && Bits(cursed) == 3, "A curse's trait plus two random ones");
    both.ForcedTraits = MonsterTrait.None;
}

int seconds = 0;
var sometimes = new WaveSettings { TraitChance = 1f, FirstTraitWave = 1 };
for (int seed = 0; seed < 4000; seed++) if (Bits(MonsterTraits.Roll(12, false, sometimes, new Random(seed))) == 2) seconds++;
Check(seconds > 850 && seconds < 1150, $"Default 25% second-trait odds ({seconds}/4000)");
Check(MonsterTraits.Names(MonsterTrait.Giant | MonsterTrait.Fiery | MonsterTrait.Unstoppable) == "Giant, Fiery, Unstoppable", "New trait names");

var distribution = MonsterTraits.Kinds.ToDictionary(t => t, _ => 0);
int rolled = 0;
for (int seed = 0; seed < 5000; seed++)
{
    MonsterTrait trait = MonsterTraits.Roll(4, false, new WaveSettings(), new Random(seed));
    if (trait == MonsterTrait.None) continue;
    distribution[trait]++;
    rolled++;
}
Check(rolled > 850 && rolled < 1150 && distribution.Values.All(n => n > 70 && n < 190), "Default 20% odds on the first trait wave, and all nine traits occur");
Console.WriteLine($"Monster traits: {checks} assertions passed across {plans} wave-plan comparisons; {rolled}/5000 random rolls gained a trait.");
