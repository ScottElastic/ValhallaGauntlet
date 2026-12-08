using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Waves
{
    [Flags]
    public enum MonsterTrait
    {
        None = 0,
        Fast = 1,
        Armored = 2,
        Explosive = 4,
        Vampiric = 8,
    }

    /// <summary>Pure trait selection and tuning. Traits are fixed in spawn orders, never rerolled on clients.</summary>
    public static class MonsterTraits
    {
        public const MonsterTrait All = MonsterTrait.Fast | MonsterTrait.Armored | MonsterTrait.Explosive | MonsterTrait.Vampiric;
        public static readonly MonsterTrait[] Kinds = { MonsterTrait.Fast, MonsterTrait.Armored, MonsterTrait.Explosive, MonsterTrait.Vampiric };
        public const float SpeedMultiplier = 1.3f;
        public const float ArmoredDamage = 0.7f;
        public const float LeechShare = 0.25f;
        public const float BurstRadius = 4f;
        public const float BurstDelay = 1.25f;

        public static MonsterTrait Roll(int wave, bool boss, WaveSettings settings, Random rng)
        {
            if (boss) return MonsterTrait.None;
            MonsterTrait forced = settings.ForcedTraits & All;
            if (wave < settings.FirstTraitWave || settings.TraitChance <= 0f || forced == All) return forced;
            if (settings.TraitChance < 1f && rng.NextDouble() >= settings.TraitChance) return forced;
            MonsterTrait[] available = Kinds.Where(t => (forced & t) == 0).ToArray();
            return forced | available[rng.Next(available.Length)];
        }

        public static string Names(MonsterTrait traits) => string.Join(", ", Kinds.Where(t => (traits & t) != 0).Select(t => t.ToString()).ToArray());
        public static float BurstDamage(int tier) => 20f + 10f * Math.Max(0, Math.Min(CreatureCatalog.MaxTier, tier));
        public static float Leech(float before, float after) => Math.Max(0f, before - Math.Max(0f, after)) * LeechShare;
        public static string Summary(IEnumerable<SpawnOrder> orders) => string.Join(", ", Kinds
            .Select(t => (trait: t, count: orders.Count(o => (o.Traits & t) != 0)))
            .Where(x => x.count > 0).Select(x => $"{x.count} {x.trait}").ToArray());
    }
}
