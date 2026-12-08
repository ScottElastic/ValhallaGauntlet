using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Waves
{
    /// <summary>
    /// A deliberate mixture, rather than the normal falloff towards the newest biome.
    /// Reserve one affordable creature from each selected tier, then give the next pick to
    /// the tier with the least threat budget spent. Roster size never weights a biome itself.
    /// Uses the normal wave budget, stars and spawn cap; never reaches ahead of progression.
    /// </summary>
    internal static class RagnarokWave
    {
        internal static List<WaveCreature> Begin(WavePlan plan, List<WaveCreature> candidates,
            WaveSettings settings, Random rng, ref float remaining)
        {
            int count = Math.Min(WavePlanner.SpawnCap(settings), Math.Max(2, Math.Min(8, settings.RagnarokBiomes)));
            var tiers = candidates.GroupBy(c => c.Tier).OrderByDescending(g => g.Key)
                .Select(g => g.ToList()).ToList();
            if (count < 2 || tiers.Count < 2) return null;

            // Keep the newest available biome. If it plus even the cheapest older one cannot
            // fit, use an ordinary wave; do not mislabel a single-biome wave as Ragnarök.
            float newestCost = tiers[0].Min(c => c.Cost);
            float olderCost = tiers.Skip(1).Min(g => g.Min(c => c.Cost));
            if (newestCost + olderCost > remaining) return null;

            var selected = new List<List<WaveCreature>> { tiers[0] };
            float reserved = newestCost;
            float budget = remaining;
            var older = tiers.Skip(1).ToList();
            while (selected.Count < count)
            {
                var affordable = older.Where(g => reserved + g.Min(c => c.Cost) <= budget).ToList();
                if (affordable.Count == 0) break;
                var pick = affordable[rng.Next(affordable.Count)];
                selected.Add(pick);
                reserved += pick.Min(c => c.Cost);
                older.Remove(pick);
            }

            // Reserve base-level representatives first, so stars cannot eat another biome's slot.
            foreach (var tier in selected)
            {
                float cheapest = tier.Min(c => c.Cost);
                var cheapestPicks = tier.Where(c => c.Cost == cheapest).ToList();
                WaveCreature pick = Weighted(cheapestPicks, rng);
                plan.Orders.Add(new SpawnOrder { Creature = pick, Level = 1 });
                remaining -= pick.Cost;
            }
            foreach (SpawnOrder order in plan.Orders)
            {
                int level = WavePlanner.RollLevel(plan.StarChance, Math.Max(1, settings.MaxLevel), rng);
                while (level > 1 && WavePlanner.CostOf(order.Creature, level, settings) - order.Creature.Cost > remaining)
                    level--;
                order.Level = level;
                remaining -= WavePlanner.CostOf(order.Creature, level, settings) - order.Creature.Cost;
            }
            return selected.SelectMany(g => g).ToList();
        }

        internal static WaveCreature Pick(List<WaveCreature> candidates, WavePlan plan, float remaining, WaveSettings settings, Random rng)
        {
            var affordable = candidates.Where(c => c.Cost <= remaining).GroupBy(c => c.Tier).ToList();
            if (affordable.Count == 0) return null;
            // A creature's stars count towards its biome's allocation too.
            var spent = plan.Orders.GroupBy(o => o.Creature.Tier)
                .ToDictionary(g => g.Key, g => g.Sum(o => WavePlanner.CostOf(o.Creature, o.Level, settings)));
            float minimum = affordable.Min(g => spent.TryGetValue(g.Key, out float cost) ? cost : 0f);
            var tied = affordable.Where(g => (spent.TryGetValue(g.Key, out float cost) ? cost : 0f) == minimum).ToList();
            return Weighted(tied[rng.Next(tied.Count)].ToList(), rng);
        }

        private static WaveCreature Weighted(List<WaveCreature> candidates, Random rng)
        {
            double roll = rng.NextDouble() * candidates.Sum(c => (double)c.Weight);
            foreach (WaveCreature candidate in candidates)
            {
                roll -= candidate.Weight;
                if (roll <= 0) return candidate;
            }
            return candidates[candidates.Count - 1];
        }
    }
}
