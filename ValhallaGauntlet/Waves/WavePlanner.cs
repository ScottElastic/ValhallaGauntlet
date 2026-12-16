using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Waves
{
    public enum WaveKind
    {
        Normal,
        Elite,
        Champion,
        Boss,
        Ragnarok,
    }

    /// <summary>One creature to spawn.</summary>
    public sealed class SpawnOrder
    {
        public WaveCreature Creature;

        /// <summary>Valheim creature level: 1 = 0 stars, 2 = 1 star, 3 = 2 stars, and so on.</summary>
        public int Level;

        public bool Champion;
        public MonsterTrait Traits;

        /// <summary>A boss leading a boss wave. Arrives with reduced health.</summary>
        public bool Boss;

        /// <summary>Starting share of full health, frozen when this wave is planned.</summary>
        public float BossHealthFraction = 1f;

        /// <summary>Zero-based identity within this wave's boss pair; retained when a runaway is requeued.</summary>
        public int BossIndex;
        public int BossCount = 1;

        public int Stars => Level - 1;
    }

    /// <summary>Everything needed to run one wave, decided up front.</summary>
    public sealed class WavePlan
    {
        public int Wave;
        public WaveKind Kind;
        public int Tier;
        public int Players;
        public float Budget;
        public float Spent;
        public float StarChance;
        public List<SpawnOrder> Orders = new List<SpawnOrder>();
    }

    /// <summary>
    /// Plain tuning values, built from the BepInEx config, so the planner has no dependency on
    /// Unity or Valheim.
    /// </summary>
    public sealed class WaveSettings
    {
        public float BaseBudget = 20f;
        public float BudgetGrowth = 1.15f;
        public float PerExtraPlayer = 0.5f;
        public int MaxSpawnsPerWave = 80;

        /// <summary>Difficulty: scales the budget and the spawn cap together (1 = Normal).</summary>
        public float SizeMultiplier = 1f;

        public float StarChancePerWave = 0.04f;
        /// <summary>Late ceiling per star roll, before elite bonuses and budget constraints.</summary>
        public float MaxStarChance = 0.85f;
        public int MaxLevel = 3;
        public float LevelCostFactor = 0.75f;

        public int EliteWaveEvery = 0;
        public float EliteBudgetMultiplier = 1.25f;
        public float EliteStarBonus = 0.15f;

        public int ChampionWaveEvery = 0;
        public int ChampionBonusLevels = 1;

        /// <summary>The last wave of each tier is led by that biome's boss.</summary>
        public bool BossWaves = true;
        public float BossBudgetShare = 0.4f;
        public float TwinBossChance = 0.25f;
        /// <summary>
        /// A boss's health, as a share of the game's own, split between twins: Eikthyr's, and
        /// how much less each boss after him gets (1 and 0.1: Eikthyr 100%, the Elder 90%,
        /// Bonemass 80% ...). It starts full, at this share of its usual maximum.
        /// </summary>
        public float BossHealth = 1f;
        public float BossHealthDropPerBoss = 0.1f;

        /// <summary>
        /// Bosses get this much more health, as a share of their own, for each of the
        /// <see cref="UncountedFighters"/>: 0.25 gives a boss with two of them 50% more.
        /// </summary>
        public float BossHealthPerExtraFighter = 0.25f;

        /// <summary>
        /// Fighters in the wave that the game leaves out when it toughens monsters for a crowd: bots,
        /// and players past its limit (5). Set by the run for each wave, like <see cref="ForcedTraits"/>.
        /// </summary>
        public int UncountedFighters;

        /// <summary>Waves spent in each biome tier before the next biome's creatures arrive.</summary>
        public int WavesPerTier = 3;
        public float TierFalloff = 0.45f;

        /// <summary>Every Nth wave mixes unlocked biomes; 0 disables it. Boss waves take precedence.</summary>
        public int RagnarokEvery = 5;
        public int RagnarokBiomes = 3;
        public float TraitChance = 0.2f;
        public int FirstTraitWave = 4;

        /// <summary>The random trait chance climbs this much each wave after <see cref="FirstTraitWave"/>, up to <see cref="MaxTraitChance"/>.</summary>
        public float TraitChancePerWave = 0.02f;
        public float MaxTraitChance = 0.9f;

        /// <summary>From this wave, a monster with a random trait has <see cref="SecondTraitChance"/> of a second one.</summary>
        public int SecondTraitWave = 10;
        public float SecondTraitChance = 0.5f;

        public MonsterTrait ForcedTraits;

        /// <summary>Stars added to every wave monster after rolling, bosses aside (the Seeing Stars curse). Set by the run.</summary>
        public int ExtraStars;
    }

    /// <summary>
    /// Turns a wave number into a list of spawns. Pure and deterministic for a given Random seed.
    /// </summary>
    public static class WavePlanner
    {
        public static WaveKind KindFor(int wave, WaveSettings s)
        {
            if (s.BossWaves && s.WavesPerTier > 0 && wave % s.WavesPerTier == 0) return WaveKind.Boss;
            if (s.RagnarokEvery > 0 && wave > 0 && wave % s.RagnarokEvery == 0 && TierFor(wave, s) > 0)
                return WaveKind.Ragnarok;
            if (s.ChampionWaveEvery > 0 && wave % s.ChampionWaveEvery == 0) return WaveKind.Champion;
            if (s.EliteWaveEvery > 0 && wave % s.EliteWaveEvery == 0) return WaveKind.Elite;
            return WaveKind.Normal;
        }

        /// <summary>Highest creature tier for a wave: with 3 waves per tier, waves 1-3 are Meadows, 4-6 Black Forest, and so on.</summary>
        public static int TierFor(int wave, WaveSettings s)
        {
            int per = Math.Max(1, s.WavesPerTier);
            return Clamp((Math.Max(1, wave) - 1) / per, 0, CreatureCatalog.MaxTier);
        }

        public static float BudgetFor(int wave, int players, WaveKind kind, WaveSettings s)
        {
            float budget = s.BaseBudget * (float)Math.Pow(s.BudgetGrowth, Math.Max(0, wave - 1));
            budget *= 1f + s.PerExtraPlayer * Math.Max(0, players - 1);
            // Extra star rolls consume budget. Offset most of that cost, without adding
            // bodies when stars are disabled or the host keeps the old 60% ceiling.
            if (s.MaxLevel > 1)
            {
                float extra = StarChanceFor(wave, WaveKind.Normal, s) - .60f;
                budget *= 1f + .8f * Math.Max(0f, extra);
            }
            if (IsEliteKind(kind)) budget *= s.EliteBudgetMultiplier;
            return budget * Math.Max(0.1f, s.SizeMultiplier);
        }

        /// <summary>Most creatures in one wave: the configured cap, scaled with the difficulty.</summary>
        public static int SpawnCap(WaveSettings s) =>
            Math.Max(1, (int)Math.Round(Math.Max(1, s.MaxSpawnsPerWave) * Math.Max(0.1f, s.SizeMultiplier)));

        // Preserve the old odds through wave 20. The configurable ceilings open up
        // gradually, so extra stars and extra traits don't all arrive on one wave.
        public static float LateRamp(int wave) => Math.Min(1f, Math.Max(0, wave - 20) / 10f);
        public static float LateCeiling(int wave, float original, float maximum) =>
            maximum <= original ? maximum : original + (maximum - original) * LateRamp(wave);

        public static float DoubleChance(int wave, float chance, bool environment)
        {
            if (chance <= 0f || chance >= 1f) return chance;
            float extra = (environment ? .5f : 0f) + .25f * LateRamp(wave);
            return chance + (1f - chance) * extra;
        }

        public static float HordeWeight(int wave) => 1f + 1.5f * LateRamp(wave);

        public static float StarChanceFor(int wave, WaveKind kind, WaveSettings s)
        {
            float chance = Math.Min(LateCeiling(wave, .60f, s.MaxStarChance), s.StarChancePerWave * wave);
            if (IsEliteKind(kind)) chance = Math.Min(0.95f, chance + s.EliteStarBonus);
            return Math.Max(0f, chance);
        }

        public static float CostOf(WaveCreature creature, int level, WaveSettings s)
        {
            return creature.Cost * (1f + s.LevelCostFactor * Math.Max(0, level - 1));
        }

        /// <param name="bosses">
        /// Bosses allowed to lead a boss wave. Only bosses up to the wave's tier are used, the
        /// tier's own boss first. Null or empty: boss waves get a champion instead.
        /// </param>
        public static WavePlan Plan(int wave, int players, IList<WaveCreature> roster, IList<WaveBoss> bosses,
            WaveSettings s, Random rng)
        {
            wave = Math.Max(1, wave);
            players = Math.Max(1, players);
            int maxLevel = Math.Max(1, s.MaxLevel);

            var plan = new WavePlan
            {
                Wave = wave,
                Players = players,
                Kind = KindFor(wave, s),
            };
            plan.Tier = TierFor(wave, s);

            WaveBoss boss = null;
            if (plan.Kind == WaveKind.Boss)
            {
                boss = PickBoss(bosses, plan.Tier, s, rng);
                if (boss == null) plan.Kind = s.ChampionWaveEvery > 0 ? WaveKind.Champion : WaveKind.Elite;
            }

            plan.Budget = BudgetFor(wave, players, plan.Kind, s);
            plan.StarChance = StarChanceFor(wave, plan.Kind, s);

            List<WaveCreature> candidates = roster.Where(c => c.Tier >= 0 && c.Tier <= plan.Tier).ToList();
            if (candidates.Count == 0 && boss == null)
            {
                if (plan.Kind == WaveKind.Ragnarok) plan.Kind = WaveKind.Normal;
                return plan;
            }

            float remaining = plan.Budget;
            if (plan.Kind == WaveKind.Ragnarok)
            {
                List<WaveCreature> mixed = RagnarokWave.Begin(plan, candidates, s, rng, ref remaining);
                if (mixed == null) plan.Kind = WaveKind.Normal; // Cannot afford two biomes or two bodies.
                else candidates = mixed;
            }

            // One champion, or one/two copies of a boss sharing the original health and budget.
            var leaders = new List<SpawnOrder>();
            if (boss != null)
            {
                int count = SpawnCap(s) >= 2 && s.TwinBossChance > 0f &&
                    (s.TwinBossChance >= 1f || rng.NextDouble() < s.TwinBossChance) ? 2 : 1;
                float health = BossHealthFor(boss.Tier, s) / count;
                for (int i = 0; i < count; i++)
                    leaders.Add(new SpawnOrder
                    {
                        Creature = boss.Creature, Level = 1, Boss = true,
                        BossIndex = i, BossCount = count, BossHealthFraction = health,
                    });
                // Charge the boss budget only once, regardless of the number of bodies.
                remaining -= plan.Budget * Math.Max(0f, Math.Min(1f, s.BossBudgetShare));
            }
            else if (plan.Kind == WaveKind.Champion)
            {
                // One over-levelled heavy hitter: a random elite from the highest tier that has
                // one. It's charged at base cost so the rest of the wave still shows up.
                List<WaveCreature> elites = candidates.Where(c => c.Elite).ToList();
                WaveCreature pick;
                if (elites.Count > 0)
                {
                    int topTier = elites.Max(c => c.Tier);
                    List<WaveCreature> top = elites.Where(c => c.Tier == topTier).ToList();
                    pick = top[rng.Next(top.Count)];
                }
                else
                {
                    pick = candidates.OrderByDescending(c => c.Cost).First();
                }

                leaders.Add(new SpawnOrder { Creature = pick, Level = maxLevel + Math.Max(0, s.ChampionBonusLevels), Champion = true });
                remaining -= pick.Cost;
            }

            // Fill the budget with weighted picks. Lower tiers fade out as new ones unlock,
            // so late waves aren't padded with Greylings.
            float cheapest = candidates.Count > 0 ? candidates.Min(c => c.Cost) : float.PositiveInfinity;
            int cap = SpawnCap(s) - leaders.Count;
            while (remaining >= cheapest && plan.Orders.Count < cap)
            {
                WaveCreature pick = plan.Kind == WaveKind.Ragnarok
                    ? RagnarokWave.Pick(candidates, plan, remaining, s, rng)
                    : PickWeighted(candidates, plan, remaining, s, rng);
                if (pick == null) break;

                int level = RollLevel(plan.StarChance, maxLevel, rng);
                while (level > 1 && CostOf(pick, level, s) > remaining) level--;

                plan.Orders.Add(new SpawnOrder { Creature = pick, Level = level });
                remaining -= CostOf(pick, level, s);
            }

            // Hit the spawn cap with budget left over? Spend it on stars instead of bodies,
            // so endless waves keep getting harder without melting the server.
            if (plan.Orders.Count >= cap && remaining > 0f)
            {
                bool upgraded = true;
                while (upgraded)
                {
                    upgraded = false;
                    foreach (SpawnOrder order in plan.Orders.OrderBy(_ => rng.Next()))
                    {
                        if (order.Level >= maxLevel) continue;
                        float step = order.Creature.Cost * s.LevelCostFactor;
                        if (step > remaining) continue;
                        order.Level++;
                        remaining -= step;
                        upgraded = true;
                    }
                }
            }

            Shuffle(plan.Orders, rng);
            if (leaders.Count > 0)
            {
                // Adjacent leaders arrive mid-wave through the normal group/MaxAlive limits.
                plan.Orders.InsertRange(plan.Orders.Count / 2, leaders);
            }

            plan.Spent = plan.Budget - remaining;
            foreach (SpawnOrder order in plan.Orders)
                order.Traits = MonsterTraits.Roll(wave, order.Boss, s, rng);
            if (s.ExtraStars > 0)
                foreach (SpawnOrder order in plan.Orders.Where(o => !o.Boss)) order.Level += s.ExtraStars;
            return plan;
        }

        /// <summary>
        /// The tier's own boss if there is one; otherwise a random boss up to <paramref name="tier"/>,
        /// favouring the newest biome's the same way creature picks do (<see cref="WaveSettings.TierFalloff"/>).
        /// </summary>
        public static WaveBoss PickBoss(IList<WaveBoss> bosses, int tier, WaveSettings s, Random rng)
        {
            if (bosses == null) return null;
            List<WaveBoss> own = bosses.Where(b => b != null && b.Tier == tier).ToList();
            if (own.Count > 0) return own[rng.Next(own.Count)];

            List<WaveBoss> eligible = bosses.Where(b => b != null && b.Tier <= tier).ToList();
            if (eligible.Count == 0) return null;

            var weights = eligible.Select(b => Math.Pow(s.TierFalloff, tier - b.Tier)).ToList();
            double roll = rng.NextDouble() * weights.Sum();
            for (int i = 0; i < eligible.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0) return eligible[i];
            }
            return eligible[eligible.Count - 1];
        }

        private static WaveCreature PickWeighted(List<WaveCreature> candidates, WavePlan plan, float remaining, WaveSettings s, Random rng)
        {
            float total = 0f;
            var weights = new float[candidates.Count];
            for (int i = 0; i < candidates.Count; i++)
            {
                WaveCreature c = candidates[i];
                if (c.Cost > remaining) continue;
                float w = c.Weight * (float)Math.Pow(s.TierFalloff, plan.Tier - c.Tier);
                if (IsEliteKind(plan.Kind) && c.Elite) w *= 3f;
                weights[i] = w;
                total += w;
            }

            if (total <= 0f) return null;

            double roll = rng.NextDouble() * total;
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0 && weights[i] > 0f) return candidates[i];
            }

            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                if (weights[i] > 0f) return candidates[i];
            }

            return null;
        }

        /// <summary>Each extra star is another roll at <paramref name="chance"/>, up to the level cap.</summary>
        public static int RollLevel(float chance, int maxLevel, Random rng)
        {
            int level = 1;
            while (level < maxLevel && rng.NextDouble() < chance) level++;
            return level;
        }

        public static string Describe(WavePlan plan)
        {
            var groups = plan.Orders
                .GroupBy(o => o.Creature.Prefab + (o.Stars > 0 ? " " + new string('*', o.Stars) : "") +
                              (o.Champion ? " (champion)" : "") +
                              (o.Boss ? $" (boss, {o.BossHealthFraction * 100f:0.#}% health)" : "") +
                              (o.Traits != MonsterTrait.None ? $" [{MonsterTraits.Names(o.Traits)}]" : ""))
                .OrderByDescending(g => g.Count())
                .Select(g => g.Count() + "x " + g.Key);
            return string.Format(
                "Wave {0} [{1}] tier {2} ({3}) | budget {4:0} spent {5:0} | star chance {6:P0} | {7} spawns: {8}",
                plan.Wave,
                KindName(plan.Kind),
                plan.Tier,
                plan.Kind == WaveKind.Ragnarok ? Biomes(plan) : CreatureCatalog.TierNames[plan.Tier],
                plan.Budget,
                plan.Spent,
                plan.StarChance,
                plan.Orders.Count,
                string.Join(", ", groups.ToArray()));
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);

        private static bool IsEliteKind(WaveKind kind) =>
            kind == WaveKind.Elite || kind == WaveKind.Champion || kind == WaveKind.Boss;

        /// <summary>Most a boss's health can be raised to, as a share of the game's own.</summary>
        public const float MaxBossHealth = 5f;

        /// <summary>
        /// A boss's whole share, before dividing it between twins: Eikthyr's share less the drop for
        /// each boss before this one, clamped,
        /// then raised for the fighters the game doesn't count (<see cref="WaveSettings.UncountedFighters"/>).
        /// </summary>
        public static float BossHealthFor(int tier, WaveSettings settings) =>
            Math.Max(0.05f, Math.Min(MaxBossHealth, settings.BossHealth - Math.Max(0f, settings.BossHealthDropPerBoss) * Math.Max(0, tier))) *
            (1f + Math.Max(0f, settings.BossHealthPerExtraFighter) * Math.Max(0, settings.UncountedFighters));

        public static string KindName(WaveKind kind) => kind == WaveKind.Ragnarok ? "Ragnarök" : kind.ToString();

        /// <summary>Biomes actually fielded, newest first (not every biome eligible to be picked).</summary>
        public static string Biomes(WavePlan plan) => string.Join(" + ", plan.Orders
            .Select(o => o.Creature.Tier).Distinct().OrderByDescending(t => t)
            .Select(t => CreatureCatalog.TierNames[t]).ToArray());
    }
}
