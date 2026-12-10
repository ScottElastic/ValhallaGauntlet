using System.Collections.Generic;

namespace ValhallaGauntlet.Waves
{
    /// <summary>A creature a wave can field.</summary>
    public sealed class WaveCreature
    {
        /// <summary>Vanilla prefab name, as used by ZNetScene and the <c>spawn</c> command.</summary>
        public readonly string Prefab;

        /// <summary>Progression tier: 0 = Meadows ... 7 = Deep North. See <see cref="CreatureCatalog.TierUnlockKeys"/>.</summary>
        public readonly int Tier;

        /// <summary>Threat points this creature costs at 0 stars.</summary>
        public readonly float Cost;

        /// <summary>Relative pick weight among creatures of the same tier.</summary>
        public readonly float Weight;

        /// <summary>Heavy hitter: favoured on elite waves and eligible to be a champion.</summary>
        public readonly bool Elite;

        public WaveCreature(string prefab, int tier, float cost, float weight = 1f, bool elite = false)
        {
            Prefab = prefab;
            Tier = tier;
            Cost = cost > 0f ? cost : 1f;
            Weight = weight > 0f ? weight : 0.01f;
            Elite = elite;
        }

        public override string ToString() => Prefab;
    }

    /// <summary>A boss that can lead a boss wave.</summary>
    public sealed class WaveBoss
    {
        /// <summary>The boss as a spawnable creature (its cost is unused: a boss takes a share of the budget).</summary>
        public readonly WaveCreature Creature;

        /// <summary>
        /// World global key the game sets when this boss is killed. Arena bosses don't set it:
        /// beating a weakened boss in the arena isn't world progress.
        /// </summary>
        public readonly string DefeatKey;

        public WaveBoss(string prefab, int tier, string defeatKey)
        {
            Creature = new WaveCreature(prefab, tier, 1f, elite: true);
            DefeatKey = defeatKey;
        }

        public string Prefab => Creature.Prefab;

        public int Tier => Creature.Tier;

        public override string ToString() => Prefab;
    }

    /// <summary>
    /// The creature roster, shared with HordeMode. Unknown prefab names are skipped at spawn time
    /// with a warning, so a typo or a game update that renames a creature can't break a wave.
    /// </summary>
    public static class CreatureCatalog
    {
        /// <summary>Global key the game sets when each biome's boss dies (index = tier). Not used to unlock tiers here: the arena's tier rises with the wave.</summary>
        public static readonly string[] TierUnlockKeys =
        {
            null,                  // 0 Meadows
            "defeated_eikthyr",    // 1 Black Forest
            "defeated_gdking",     // 2 Swamp
            "defeated_bonemass",   // 3 Mountains
            "defeated_dragon",     // 4 Plains
            "defeated_goblinking", // 5 Mistlands
            "defeated_queen",      // 6 Ashlands
            "defeated_fader",      // 7 Deep North
        };

        public static readonly string[] TierNames =
        {
            "Meadows", "Black Forest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands", "Deep North",
        };

        public static int MaxTier => TierUnlockKeys.Length - 1;

        public static readonly IReadOnlyList<WaveCreature> Default = new List<WaveCreature>
        {
            // Tier 0: Meadows
            new WaveCreature("Greyling", 0, 1f, 1.2f),
            new WaveCreature("Neck", 0, 1.5f, 0.8f),
            new WaveCreature("Greydwarf", 0, 2f, 1f),

            // Tier 1: Black Forest
            new WaveCreature("Greydwarf_Shaman", 1, 3f, 0.6f),
            new WaveCreature("Skeleton", 1, 3f, 1f),
            new WaveCreature("Greydwarf_Elite", 1, 5f, 0.8f, elite: true),
            new WaveCreature("Skeleton_Poison", 1, 6f, 0.4f, elite: true),
            new WaveCreature("Troll", 1, 18f, 0.25f, elite: true),

            // Tier 2: Swamp
            new WaveCreature("Blob", 2, 3f, 0.7f),
            new WaveCreature("Draugr", 2, 4f, 1f),
            new WaveCreature("Draugr_Ranged", 2, 5f, 0.7f),
            new WaveCreature("BlobElite", 2, 7f, 0.4f),
            new WaveCreature("Draugr_Elite", 2, 9f, 0.6f, elite: true),
            new WaveCreature("Wraith", 2, 10f, 0.3f, elite: true),
            new WaveCreature("Abomination", 2, 25f, 0.2f, elite: true),

            // Tier 3: Mountains
            new WaveCreature("Bat", 3, 1.5f, 0.5f),
            new WaveCreature("Wolf", 3, 5f, 1f),
            new WaveCreature("Hatchling", 3, 6f, 0.6f),
            new WaveCreature("Ulv", 3, 8f, 0.6f),
            new WaveCreature("Fenring", 3, 12f, 0.5f, elite: true),
            new WaveCreature("Fenring_Cultist", 3, 14f, 0.3f, elite: true),
            new WaveCreature("StoneGolem", 3, 30f, 0.15f, elite: true),

            // Tier 4: Plains
            new WaveCreature("Deathsquito", 4, 5f, 0.6f),
            new WaveCreature("Goblin", 4, 6f, 1f),
            new WaveCreature("BlobTar", 4, 6f, 0.5f),
            new WaveCreature("GoblinArcher", 4, 7f, 0.7f),
            new WaveCreature("GoblinShaman", 4, 9f, 0.4f),
            new WaveCreature("GoblinBrute", 4, 16f, 0.4f, elite: true),

            // Tier 5: Mistlands
            new WaveCreature("SeekerBrood", 5, 2f, 0.5f),
            new WaveCreature("Tick", 5, 3f, 0.6f),
            new WaveCreature("Seeker", 5, 10f, 1f),
            new WaveCreature("SeekerBrute", 5, 26f, 0.35f, elite: true),
            new WaveCreature("Gjall", 5, 32f, 0.15f, elite: true),

            // Tier 6: Ashlands
            new WaveCreature("BlobLava", 6, 8f, 0.5f),
            new WaveCreature("Charred_Twitcher", 6, 8f, 0.5f),
            new WaveCreature("Volture", 6, 9f, 0.5f),
            new WaveCreature("Asksvin", 6, 10f, 0.7f),
            new WaveCreature("Charred_Melee", 6, 12f, 1f),
            new WaveCreature("Charred_Archer", 6, 12f, 0.8f),
            new WaveCreature("Charred_Mage", 6, 18f, 0.5f, elite: true),
            new WaveCreature("FallenValkyrie", 6, 38f, 0.15f, elite: true),
            new WaveCreature("Morgen", 6, 42f, 0.15f, elite: true),

            // Tier 7: Deep North. Left out on purpose: Moose (a tameable animal), Seals (passive),
            // and ShadowPerson (a talking story NPC). Shapeless Pulp splits into Tiny Pulps when
            // it dies; those are ordinary creatures, not part of the wave. Priced a third above the
            // Ashlands (Elaking 16 against a charred warrior's 12), so the last biome is a step up
            // like the others rather than half as many monsters again.
            new WaveCreature("BlobMorkMini", 7, 4f, 0.4f),
            new WaveCreature("Greydwarf_Frozen", 7, 8f, 0.8f),
            new WaveCreature("Skeleton_DeepNorth", 7, 8f, 0.8f),
            new WaveCreature("Greydwarf_Shaman_Frozen", 7, 11f, 0.4f),
            new WaveCreature("BlobMork", 7, 12f, 0.4f),
            new WaveCreature("Elaking", 7, 16f, 1f),
            new WaveCreature("ElakingLantern", 7, 17f, 0.4f),
            new WaveCreature("JotunWitch", 7, 32f, 0.5f, elite: true),
            new WaveCreature("JotunWarrior", 7, 45f, 0.6f, elite: true),
            new WaveCreature("JotunWarriorDualWield", 7, 48f, 0.4f, elite: true),
            new WaveCreature("ElakingMole", 7, 48f, 0.25f, elite: true),
            new WaveCreature("Barka", 7, 73f, 0.15f, elite: true),
            new WaveCreature("TrollFrost", 7, 93f, 0.12f, elite: true),
        };

        /// <summary>
        /// Bosses that can lead a boss wave, one per biome. Each boss leads the last wave of its
        /// own biome's tier.
        /// </summary>
        public static readonly IReadOnlyList<WaveBoss> Bosses = new List<WaveBoss>
        {
            new WaveBoss("Eikthyr", 0, "defeated_eikthyr"),
            new WaveBoss("gd_king", 1, "defeated_gdking"),         // The Elder
            new WaveBoss("Bonemass", 2, "defeated_bonemass"),
            new WaveBoss("Dragon", 3, "defeated_dragon"),          // Moder
            new WaveBoss("GoblinKing", 4, "defeated_goblinking"),  // Yagluth
            new WaveBoss("SeekerQueen", 5, "defeated_queen"),      // The Queen
            new WaveBoss("Fader", 6, "defeated_fader"),

            // Kall Fimbulbringer fights in three phases, and each phase spawns the next when it
            // dies, at full health. The arena fields the final phase on its own, which is also
            // the one whose death counts as beating Kall.
            new WaveBoss("FrozenKing_p3", 7, "defeated_frozenking_p3"),
        };
    }
}
