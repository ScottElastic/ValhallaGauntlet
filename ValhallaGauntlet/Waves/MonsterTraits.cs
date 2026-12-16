using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Waves
{
    /// <summary>Sent over the network as bits of an int: add new traits as new bits, never renumber.</summary>
    [Flags]
    public enum MonsterTrait
    {
        None = 0,
        Fast = 1,
        Armored = 2,
        Explosive = 4,
        Vampiric = 8,
        Giant = 16,
        Regenerating = 32,
        Fiery = 64,
        Unstoppable = 128,
        Vomiting = 256,
    }

    /// <summary>Pure trait selection and tuning. Traits are fixed in spawn orders, never rerolled on clients.</summary>
    public static class MonsterTraits
    {
        public const MonsterTrait All = MonsterTrait.Fast | MonsterTrait.Armored | MonsterTrait.Explosive | MonsterTrait.Vampiric |
                                        MonsterTrait.Giant | MonsterTrait.Regenerating | MonsterTrait.Fiery | MonsterTrait.Unstoppable | MonsterTrait.Vomiting;

        public static readonly MonsterTrait[] Kinds =
        {
            MonsterTrait.Fast, MonsterTrait.Armored, MonsterTrait.Explosive, MonsterTrait.Vampiric,
            MonsterTrait.Giant, MonsterTrait.Regenerating, MonsterTrait.Fiery, MonsterTrait.Unstoppable, MonsterTrait.Vomiting,
        };

        public const float SpeedMultiplier = 1.3f;
        public const float ArmoredDamage = 0.7f;
        public const float LeechShare = 0.25f;
        public const float BurstRadius = 4f;
        public const float BurstDelay = 1.25f;

        /// <summary>Giant: how much bigger it's drawn, and how much more health it has.</summary>
        public const float GiantScale = 1.3f;
        public const float GiantHealth = 1.75f;

        /// <summary>Regenerating: share of its most health it heals a second.</summary>
        public const float RegenPerSecond = 0.03f;

        /// <summary>Fiery: fire added to each of its hits, as a share of the hit, which sets you burning.</summary>
        public const float FieryShare = 0.3f;

        /// <summary>
        /// The chance of a random trait on a wave: <c>TraitChance</c> on <c>FirstTraitWave</c>,
        /// <c>TraitChancePerWave</c> more each wave after, up to <c>MaxTraitChance</c> (or
        /// <c>TraitChance</c>, if that's higher). None before <c>FirstTraitWave</c>.
        /// </summary>
        public static float ChanceFor(int wave, WaveSettings s)
        {
            if (wave < s.FirstTraitWave || s.TraitChance <= 0f) return 0f;
            float ceiling = Math.Max(s.TraitChance, WavePlanner.LateCeiling(wave, .6f, s.MaxTraitChance));
            float chance = s.TraitChance + Math.Max(0f, s.TraitChancePerWave) * (wave - s.FirstTraitWave + 10f * WavePlanner.LateRamp(wave));
            return Math.Min(ceiling, Math.Min(1f, chance));
        }

        /// <summary>
        /// A monster's traits: the curses' (<c>ForcedTraits</c>), and with <see cref="ChanceFor"/>
        /// one more at random. From <c>SecondTraitWave</c> on, a monster that got one has
        /// <c>SecondTraitChance</c> of another, different one. Bosses get none.
        /// </summary>
        public static MonsterTrait Roll(int wave, bool boss, WaveSettings settings, Random rng)
        {
            if (boss) return MonsterTrait.None;
            MonsterTrait forced = settings.ForcedTraits & All;
            float chance = ChanceFor(wave, settings);
            if (chance <= 0f || forced == All) return forced;
            if (chance < 1f && rng.NextDouble() >= chance) return forced;

            MonsterTrait result = forced | Pick(forced, rng);
            float second = settings.SecondTraitChance == 1f ? 1f :
                WavePlanner.LateCeiling(wave, .25f, settings.SecondTraitChance);
            if (wave >= settings.SecondTraitWave && second > 0f && result != All &&
                (second >= 1f || rng.NextDouble() < second))
            {
                result |= Pick(result, rng);
            }

            return result;
        }

        /// <summary>A random trait the monster hasn't got.</summary>
        private static MonsterTrait Pick(MonsterTrait has, Random rng)
        {
            MonsterTrait[] available = Kinds.Where(t => (has & t) == 0).ToArray();
            return available.Length > 0 ? available[rng.Next(available.Length)] : MonsterTrait.None;
        }

        public static string Names(MonsterTrait traits) => string.Join(", ", Kinds.Where(t => (traits & t) != 0).Select(t => t.ToString()).ToArray());
        public static float BurstDamage(int tier) => 20f + 10f * Math.Max(0, Math.Min(CreatureCatalog.MaxTier, tier));
        public static float Leech(float before, float after) => Math.Max(0f, before - Math.Max(0f, after)) * LeechShare;
        public static string Summary(IEnumerable<SpawnOrder> orders) => string.Join(", ", Kinds
            .Select(t => (trait: t, count: orders.Count(o => (o.Traits & t) != 0)))
            .Where(x => x.count > 0).Select(x => $"{x.count} {x.trait}").ToArray());
    }
}
