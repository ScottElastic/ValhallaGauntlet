using BepInEx.Configuration;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet
{
    /// <summary>
    /// Tuning knobs. Admin-only and synced by Jotunn, so every player sees the host's values.
    /// </summary>
    internal static class GauntletConfig
    {
        // 1 - Arena
        public static ConfigEntry<int> WallSegments;
        public static ConfigEntry<int> WallRows;
        public static ConfigEntry<int> Stations;

        // 2 - Waves
        public static ConfigEntry<int> WavesPerTier;
        public static ConfigEntry<bool> BossWaves;
        public static ConfigEntry<float> BossHealth;
        public static ConfigEntry<float> BaseBudget;
        public static ConfigEntry<float> BudgetGrowth;
        public static ConfigEntry<float> PerExtraPlayer;
        public static ConfigEntry<int> MaxStars;
        public static ConfigEntry<float> StarChancePerWave;
        public static ConfigEntry<int> MaxSpawnsPerWave;

        // 3 - Timing
        public static ConfigEntry<float> FirstIntermission;
        public static ConfigEntry<float> Intermission;
        public static ConfigEntry<float> SpawnInterval;
        public static ConfigEntry<int> BatchSize;
        public static ConfigEntry<int> MaxAlive;
        public static ConfigEntry<float> WipeGraceSeconds;

        // 4 - Armory
        public static ConfigEntry<int> FoodsPerPlayer;
        public static ConfigEntry<int> EitrFoodsPerPlayer;
        public static ConfigEntry<float> ExtraMeadChance;
        public static ConfigEntry<int> Arrows;
        public static ConfigEntry<int> SpoilsPerPlayer;
        public static ConfigEntry<bool> CreatureLoot;

        // 5 - Bots
        public static ConfigEntry<float> BotDamageTaken;

        // 6 - Fighters
        public static ConfigEntry<int> SkillLevel;
        public static ConfigEntry<bool> PutGearAside;

        // 7 - Chains
        public static ConfigEntry<float> ChainedWaveChance;
        public static ConfigEntry<int> FirstChainedWave;
        public static ConfigEntry<float> ChainLength;

        public static void Bind(ConfigFile cfg)
        {
            const string arena = "1 - Arena";
            WallSegments = Synced(cfg, arena, "WallSegments", 6, new AcceptableValueRange<int>(4, 12),
                "4 m wall pieces per side of the octagon (odd numbers round up). 6 makes an arena about 58 m across. Applies to the next 'arena build'.");
            WallRows = Synced(cfg, arena, "WallRows", 4, new AcceptableValueRange<int>(3, 8),
                "Height of the arena walls in 2 m rows. Applies to the next 'arena build'.");
            Stations = Synced(cfg, arena, "Stations", 4, new AcceptableValueRange<int>(1, ArenaLayout.MaxStations),
                "Gear stations in the armory: one per player, so this is the most players a run supports. Applies to the next 'arena build'.");

            const string waves = "2 - Waves";
            WavesPerTier = Synced(cfg, waves, "WavesPerTier", 3, new AcceptableValueRange<int>(1, 10),
                "Waves in each biome before the next biome's creatures (and gear) arrive. 3 means waves 1-3 are the Meadows, 4-6 the Black Forest, and so on.");
            BossWaves = Synced(cfg, waves, "BossWaves", true, null,
                "The last wave of each biome is led by that biome's boss.");
            BossHealth = Synced(cfg, waves, "BossHealth", 0.5f, new AcceptableValueRange<float>(0.05f, 1f),
                "Share of its full health a boss arrives with.");
            BaseBudget = Synced(cfg, waves, "BaseBudget", 20f, new AcceptableValueRange<float>(1f, 500f),
                "Size of wave 1 for one player, in spawn points (a Greyling costs 1, a Troll 18).");
            BudgetGrowth = Synced(cfg, waves, "BudgetGrowth", 1.15f, new AcceptableValueRange<float>(1f, 2f),
                "Each wave is this many times bigger than the last.");
            PerExtraPlayer = Synced(cfg, waves, "PerExtraPlayer", 0.5f, new AcceptableValueRange<float>(0f, 2f),
                "Extra wave size per player after the first (0.5 = +50% each).");
            MaxStars = Synced(cfg, waves, "MaxStars", 2, new AcceptableValueRange<int>(0, 5),
                "Most stars a creature can have.");
            StarChancePerWave = Synced(cfg, waves, "StarChancePerWave", 0.04f, new AcceptableValueRange<float>(0f, 0.5f),
                "Chance per wave number of each extra star (capped at 75%).");
            MaxSpawnsPerWave = Synced(cfg, waves, "MaxSpawnsPerWave", 60, new AcceptableValueRange<int>(1, 200),
                "Most creatures in one wave. Budget beyond that buys stars instead.");

            const string timing = "3 - Timing";
            FirstIntermission = Synced(cfg, timing, "FirstIntermission", 60f, new AcceptableValueRange<float>(5f, 600f),
                "Seconds in the armory before wave 1.");
            Intermission = Synced(cfg, timing, "Intermission", 45f, new AcceptableValueRange<float>(5f, 600f),
                "Seconds between a cleared wave and the next.");
            SpawnInterval = Synced(cfg, timing, "SpawnInterval", 3f, new AcceptableValueRange<float>(0.5f, 30f),
                "Seconds between groups coming out of the pens.");
            BatchSize = Synced(cfg, timing, "BatchSize", 4, new AcceptableValueRange<int>(1, 20),
                "Creatures per group.");
            MaxAlive = Synced(cfg, timing, "MaxAlive", 20, new AcceptableValueRange<int>(1, 100),
                "Most creatures in the arena at once. The rest wait their turn.");
            WipeGraceSeconds = Synced(cfg, timing, "WipeGraceSeconds", 10f, new AcceptableValueRange<float>(0f, 120f),
                "Seconds with nobody alive in the arena before the run ends.");

            const string armory = "4 - Armory";
            FoodsPerPlayer = Synced(cfg, armory, "FoodsPerPlayer", 3, new AcceptableValueRange<int>(0, 3),
                "Different foods on the table per player each intermission.");
            EitrFoodsPerPlayer = Synced(cfg, armory, "EitrFoodsPerPlayer", 2, new AcceptableValueRange<int>(0, 3),
                "From the Mistlands on, different eitr foods on the table per player each intermission, on top of the usual food, for the staves.");
            ExtraMeadChance = Synced(cfg, armory, "ExtraMeadChance", 0.35f, new AcceptableValueRange<float>(0f, 1f),
                "Chance per player of a bonus mead (stamina, resistance...) on top of the healing mead.");
            Arrows = Synced(cfg, armory, "Arrows", 40, new AcceptableValueRange<int>(0, 100),
                "Arrows per station each intermission, once the armory has handed out a bow.");
            SpoilsPerPlayer = Synced(cfg, armory, "SpoilsPerPlayer", 2, new AcceptableValueRange<int>(0, 10),
                "Random extras per fighter in the armory's spoils chest after every beaten wave: the biome's other armor sets, " +
                "odd weapons, bombs, arrows and meads, or a 2-3 star copy of the biome's gear.");
            CreatureLoot = Synced(cfg, armory, "CreatureLoot", false, null,
                "Creatures drop their usual loot. Off by default: the armory provides.");

            const string bots = "5 - Bots";
            BotDamageTaken = Synced(cfg, bots, "BotDamageTaken", 0.5f, new AcceptableValueRange<float>(0.1f, 2f),
                "Share of the damage bots ('arena bots') take from creatures. Bots can't block, dodge or drink meads, " +
                "so they take less than a player would to keep up. Raise it to make them more fragile.");

            const string fighters = "6 - Fighters";
            SkillLevel = Synced(cfg, fighters, "SkillLevel", 100, new AcceptableValueRange<int>(0, 100),
                "Every fighter's skills are raised to at least this for the run, so anyone can pick up any weapon, and " +
                "put back as they were when it ends. 0 leaves skills alone.");
            PutGearAside = Synced(cfg, fighters, "PutGearAside", true, null,
                "Fighters' own inventories are put aside when a run starts and given back when it ends, so everyone " +
                "fights with what the armory hands out. Off: fighters bring their own gear and keep what they take.");

            const string chains = "7 - Chains";
            ChainedWaveChance = Synced(cfg, chains, "ChainedWaveChance", 0.25f, new AcceptableValueRange<float>(0f, 1f),
                "Chance that a wave is a chained wave, where every fighter is chained to the next. 0 turns chains off, " +
                "1 chains every wave. 'arena chain' chains the next wave whatever the chance.");
            FirstChainedWave = Synced(cfg, chains, "FirstChainedWave", 2, new AcceptableValueRange<int>(1, 100),
                "The first wave that can be chained.");
            ChainLength = Synced(cfg, chains, "ChainLength", 8f, new AcceptableValueRange<float>(3f, 20f),
                "Length of a chain in metres. Pull further than that and you drag your partner along.");
        }

        public static WaveSettings ToWaveSettings()
        {
            return new WaveSettings
            {
                BaseBudget = BaseBudget.Value,
                BudgetGrowth = BudgetGrowth.Value,
                PerExtraPlayer = PerExtraPlayer.Value,
                MaxSpawnsPerWave = MaxSpawnsPerWave.Value,
                StarChancePerWave = StarChancePerWave.Value,
                MaxLevel = MaxStars.Value + 1,
                BossWaves = BossWaves.Value,
                WavesPerTier = WavesPerTier.Value,
            };
        }

        private static ConfigEntry<T> Synced<T>(ConfigFile cfg, string section, string key, T value,
            AcceptableValueBase range, string description)
        {
            return cfg.Bind(section, key, value,
                new ConfigDescription(description, range, new ConfigurationManagerAttributes { IsAdminOnly = true }));
        }
    }
}
