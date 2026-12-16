using System.Collections.Generic;
using BepInEx.Configuration;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet
{
    /// <summary>
    /// How hard a run is: Easy brings fewer creatures (<see cref="GauntletConfig.EasyWaveSize"/>),
    /// Hard more (<see cref="GauntletConfig.HardWaveSize"/>).
    /// </summary>
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard,
    }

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
        public static ConfigEntry<float> TwinBossChance;
        public static ConfigEntry<int> RagnarokEvery;
        public static ConfigEntry<int> RagnarokBiomes;
        public static ConfigEntry<float> MonsterTraitChance;
        public static ConfigEntry<int> FirstMonsterTraitWave;
        public static ConfigEntry<float> MonsterTraitChancePerWave;
        public static ConfigEntry<float> MaxMonsterTraitChance;
        public static ConfigEntry<int> SecondMonsterTraitWave;
        public static ConfigEntry<float> SecondMonsterTraitChance;
        public static ConfigEntry<float> BossHealth;
        public static ConfigEntry<float> BossHealthDropPerBoss;
        public static ConfigEntry<float> BossHealthPerExtraFighter;
        public static ConfigEntry<float> BaseBudget;
        public static ConfigEntry<float> BudgetGrowth;
        public static ConfigEntry<float> PerExtraPlayer;
        public static ConfigEntry<int> MaxStars;
        public static ConfigEntry<float> StarChancePerWave, MaxStarChance;
        public static ConfigEntry<int> MaxSpawnsPerWave;
        public static ConfigEntry<Difficulty> DefaultDifficulty;
        public static ConfigEntry<float> HardWaveSize;
        public static ConfigEntry<float> EasyWaveSize;

        // 3 - Timing
        public static ConfigEntry<float> FirstIntermission;
        public static ConfigEntry<float> Intermission;
        public static ConfigEntry<int> GroupsPerWave;
        public static ConfigEntry<float> GroupInterval;
        public static ConfigEntry<float> NextGroupWhenLeft;
        public static ConfigEntry<int> MaxAlive;
        public static ConfigEntry<int> MaxAlivePerExtraFighter;
        public static ConfigEntry<float> WipeGraceSeconds;
        public static ConfigEntry<float> ReadySeconds;

        // 4 - Armory
        public static ConfigEntry<int> FoodsPerPlayer;
        public static ConfigEntry<int> EitrFoodsPerPlayer;
        public static ConfigEntry<float> ExtraMeadChance;
        public static ConfigEntry<float> BossMeadChance;
        public static ConfigEntry<int> Arrows;
        public static ConfigEntry<int> SpoilsPerPlayer;
        public static ConfigEntry<int> UpgradeCoins;
        public static ConfigEntry<int> BallistaCoins, BallistaUpgradeCoins, StarCoins;
        public static ConfigEntry<int> WolfCoins, AsksvinCoins, MooseCoins;
        public static ConfigEntry<int> TeamCompanions;
        public static ConfigEntry<float> CompanionGrowth;
        public static ConfigEntry<bool> CreatureLoot;

        // 5 - Bots
        public static ConfigEntry<float> BotDamageTaken;

        // 6 - Fighters
        public static ConfigEntry<int> StartSkill;
        public static ConfigEntry<int> SkillPerWave;
        public static ConfigEntry<bool> FifthRow;
        public static ConfigEntry<bool> PutGearAside;

        // 7 - Harpooned
        public static ConfigEntry<float> HarpoonedChance;
        public static ConfigEntry<int> FirstHarpoonedWave;
        public static ConfigEntry<float> ChainLength;
        public static ConfigEntry<bool> Clothesline;
        public static ConfigEntry<float> ClotheslineSpeed;
        public static ConfigEntry<float> ClotheslineDamage;

        // 8 - Curses
        public static ConfigEntry<float> CurseChance;
        public static ConfigEntry<int> FirstCursedWave;
        public static ConfigEntry<int> FirstHordeCurseWave;
        public static ConfigEntry<float> DoubleCurseChance;
        public static ConfigEntry<bool> CurseVote;
        public static ConfigEntry<int> CurseVoteFirstWave;
        public static ConfigEntry<int> ChallengeCoins;
        public static ConfigEntry<float> MusicalChairsSeconds;
        public static ConfigEntry<float> IceSlide;
        public static ConfigEntry<float> PolymorphEvery;
        public static ConfigEntry<float> PolymorphLength;

        // 9 - Curse list: each curse on or off.
        private static readonly Dictionary<Curse, ConfigEntry<bool>> curseOn = new Dictionary<Curse, ConfigEntry<bool>>();

        /// <summary>Whether the dice can pick this curse. <c>arena curse</c> can force one that's off.</summary>
        public static bool CurseEnabled(Curse curse) => !curseOn.TryGetValue(curse, out ConfigEntry<bool> on) || on.Value;

        // 10 - Golden Fuling
        public static ConfigEntry<float> GoldenFulingChance;
        public static ConfigEntry<int> FirstGoldenFulingWave;
        public static ConfigEntry<float> GoldenFulingSeconds;
        public static ConfigEntry<int> FulingCoins;

        // 11 - Sound: each player's own, not synced.
        public static ConfigEntry<bool> ArenaMusic;
        public static ConfigEntry<bool> Horns;
        public static ConfigEntry<float> HornVolume;

        // 12 - Perks
        public static ConfigEntry<bool> Perks;
        public static ConfigEntry<int> PicksPerWave;
        public static ConfigEntry<int> ChallengePerkPicks;
        public static ConfigEntry<float> CursePerkChance;
        public static ConfigEntry<string> PerkTierOdds;
        public static ConfigEntry<string> LatePerkTierOdds;
        public static ConfigEntry<float> PathPerkWeight;

        /// <summary>Each player's own key for the perk panel; not synced.</summary>
        public static ConfigEntry<KeyboardShortcut> PerkKey;

        // 15 - Ultimates
        public static ConfigEntry<bool> Ultimates;
        public static ConfigEntry<int> FirstUltimateWave;
        public static ConfigEntry<KeyboardShortcut> UltimateKey, SecondUltimateKey;
        public static ConfigEntry<int> SecondUltimateWave;

        // 16 - Score screen
        /// <summary>Each player's own key for closing the score screen; not synced.</summary>
        public static ConfigEntry<KeyboardShortcut> ScoreKey;

        // 17 - Gauntlet panel
        /// <summary>Each player's own key for the gauntlet panel (welcome, setup, how to play, feedback); not synced.</summary>
        public static ConfigEntry<KeyboardShortcut> PanelKey;

        /// <summary>Whether the gauntlet panel opens by itself once each time this player loads into a world; not synced.</summary>
        public static ConfigEntry<bool> ShowWelcome;

        // 13 - Traps
        public static ConfigEntry<bool> Traps;
        public static ConfigEntry<int> FirstTrapWave;
        public static ConfigEntry<int> SpikeStrips;
        public static ConfigEntry<int> MaxTraps;
        public static ConfigEntry<int> MoreTrapsEvery;
        public static ConfigEntry<bool> LavaPools;
        public static ConfigEntry<float> TrapDamage;

        public static void Bind(ConfigFile cfg)
        {
            const string arena = "1 - Arena";
            WallSegments = Synced(cfg, arena, "WallSegments", 6, new AcceptableValueRange<int>(6, 12),
                "4 m wall pieces per side of the octagon (odd numbers round up). 6 makes an arena about 58 m across, " +
                "and is the least the armory fits behind. Applies to the next 'arena build' or 'arena rebuild'.");
            WallRows = Synced(cfg, arena, "WallRows", 6, new AcceptableValueRange<int>(5, 10),
                "Height of the arena walls in 2 m rows: 6 is 12 m, too high to jump out of even under Moon Gravity. " +
                "Applies to the next 'arena build' or 'arena rebuild'.");
            Stations = Synced(cfg, arena, "Stations", ArenaLayout.MaxStations, new AcceptableValueRange<int>(1, ArenaLayout.MaxStations),
                "Lockers in the armory, each a wardrobe and an obliterator for one player: this is the most players a run " +
                "supports. Applies to the next 'arena build' or 'arena rebuild'.");

            const string waves = "2 - Waves";
            const string traits = "14 - Monster traits";
            MonsterTraitChance = Synced(cfg, traits, "Chance", 0.2f, new AcceptableValueRange<float>(0f, 1f),
                "Chance per non-boss wave monster of a random trait on FirstWave: Fast, Armored, Explosive, Vampiric, Giant, " +
                "Regenerating, Fiery, Unstoppable or Vomiting. It climbs by ChancePerWave each wave after, up to MaxChance. " +
                "0 disables random traits; Horde curses can still guarantee traits. Summons and the Golden Fuling are exempt.");
            FirstMonsterTraitWave = Synced(cfg, traits, "FirstWave", 4, new AcceptableValueRange<int>(1, 100),
                "First wave with random monster traits. Horde curses can grant traits earlier.");
            MonsterTraitChancePerWave = Synced(cfg, traits, "ChancePerWave", 0.02f, new AcceptableValueRange<float>(0f, 0.2f),
                "How much the random trait chance climbs each wave after FirstWave: 0.02 takes 20% on wave 4 to 30% on " +
                "wave 9 and 50% on wave 19. 0 keeps it at Chance.");
            MaxMonsterTraitChance = Synced(cfg, traits, "MaxChance", 0.9f, new AcceptableValueRange<float>(0f, 1f),
                "Random trait cap. Above 60% opens on waves 21–30 as the climb accelerates.");
            SecondMonsterTraitWave = Synced(cfg, traits, "SecondTraitWave", 10, new AcceptableValueRange<int>(1, 100),
                "From this wave, a monster that gets a random trait can get a second, different one.");
            SecondMonsterTraitChance = Synced(cfg, traits, "SecondTraitChance", 0.50f, new AcceptableValueRange<float>(0f, 1f),
                "Second trait ceiling. Above 25% opens on waves 21–30. 0 disables, 1 guarantees.");
            WavesPerTier = Synced(cfg, waves, "WavesPerTier", 3, new AcceptableValueRange<int>(1, 10),
                "Waves in each biome before the next biome's creatures (and gear) arrive. 3 means waves 1-3 are the Meadows, 4-6 the Black Forest, and so on.");
            BossWaves = Synced(cfg, waves, "BossWaves", true, null,
                "The last wave of each biome is led by that biome's boss.");
            TwinBossChance = Synced(cfg, waves, "TwinBossChance", 0.25f, new AcceptableValueRange<float>(0f, 1f),
                "Chance a boss wave brings two copies of its boss, each with half the usual starting health. " +
                "The pair shares one boss budget and counts towards the normal spawn cap. 0: always one; 1: always twins if two fit.");
            RagnarokEvery = Synced(cfg, waves, "RagnarokEvery", 5, new AcceptableValueRange<int>(0, 100),
                "Every Nth wave is Ragnarok: a deliberate mix of unlocked biomes using the normal budget and stars. " +
                "Starts only once at least the Black Forest tier is unlocked. Boss waves take precedence. 0 disables it.");
            RagnarokBiomes = Synced(cfg, waves, "RagnarokBiomes", 3, new AcceptableValueRange<int>(2, 8),
                "Most biomes in a Ragnarok wave: the newest available biome plus random older ones. Each gets a creature " +
                "before the remaining budget is balanced between them. Limited by affordable creatures and the spawn cap.");
            BossHealth = Synced(cfg, waves, "BossHealth", 1f, new AcceptableValueRange<float>(0.05f, WavePlanner.MaxBossHealth),
                "Health of Eikthyr, as a share of the game's own, divided equally if twins are rolled. 1 means one with " +
                "100% (500) or two with 50% each. Each boss after him has BossHealthDropPerBoss less. They start at full " +
                "health. The game adds its own on top for every extra player nearby.");
            BossHealthDropPerBoss = Synced(cfg, waves, "BossHealthDropPerBoss", 0.1f, new AcceptableValueRange<float>(0f, 0.5f),
                "How much less health each boss has than the one before, as a share of the game's own. 0.1 with BossHealth 1: " +
                "Eikthyr 100%, the Elder 90%, Bonemass 80%, Moder 70%, Yagluth 60%, the Queen 50%, Fader 40%, Kall 30% " +
                "(never under 5%). Twins split it: two Bonemasses with 40% each.");
            // Move the old 150% default to the new 100% once. A value set by hand stays.
            ConfigEntry<int> bossBalance = cfg.Bind(waves, "BossBalanceVersion", 0,
                "Internal migration version for boss health defaults. Leave this value alone.");
            if (bossBalance.Value < 1)
            {
                if (System.Math.Abs(BossHealth.Value - 1.5f) < 0.001f) BossHealth.Value = 1f;
                bossBalance.Value = 1;
            }
            BossHealthPerExtraFighter = Synced(cfg, waves, "BossHealthPerExtraFighter", 0.25f, new AcceptableValueRange<float>(0f, 2f),
                "The game makes monsters tougher for each extra player nearby, but it doesn't count bots, or players past 5. " +
                "A boss gets this much more health (a share of its own) for each fighter the game leaves out: with ten players, " +
                "0.25 gives 25% more for each of the five past the fifth, so 2.25 times. 0: none.");
            BaseBudget = Synced(cfg, waves, "BaseBudget", 20f, new AcceptableValueRange<float>(1f, 500f),
                "Size of wave 1 for one player, in spawn points (a Greyling costs 1, a Troll 18).");
            BudgetGrowth = Synced(cfg, waves, "BudgetGrowth", 1.15f, new AcceptableValueRange<float>(1f, 2f),
                "Each wave is this many times bigger than the last.");
            PerExtraPlayer = Synced(cfg, waves, "PerExtraPlayer", 0.5f, new AcceptableValueRange<float>(0f, 2f),
                "Extra wave size per player after the first (0.5 = +50% each).");
            MaxStars = Synced(cfg, waves, "MaxStars", 2, new AcceptableValueRange<int>(0, 5),
                "Most stars a creature can have.");
            StarChancePerWave = Synced(cfg, waves, "StarChancePerWave", 0.04f, new AcceptableValueRange<float>(0f, 0.5f),
                "Chance per wave number of each extra star, up to MaxStarChance.");
            MaxStarChance = Synced(cfg, waves, "MaxStarChance", 0.85f, new AcceptableValueRange<float>(0f, 0.95f),
                "Late star roll cap. Caps above 60% open gradually on waves 21–30. Boss waves add 15 percentage points up to 95%.");
            var lateBalance = cfg.Bind(waves, "LateBalanceVersion", 0, "Late-wave defaults migration version.");
            if (lateBalance.Value < 1)
            {
                if (MaxStarChance.Value == .6f) MaxStarChance.Value = .85f;
                if (MaxMonsterTraitChance.Value == .6f) MaxMonsterTraitChance.Value = .9f;
                if (SecondMonsterTraitChance.Value == .25f) SecondMonsterTraitChance.Value = .5f;
                lateBalance.Value = 1;
            }
            MaxSpawnsPerWave = Synced(cfg, waves, "MaxSpawnsPerWave", 60, new AcceptableValueRange<int>(1, 200),
                "Most creatures in one wave on Normal (Easy and Hard scale it by EasyWaveSize and HardWaveSize). Budget beyond that buys stars instead.");
            DefaultDifficulty = Synced(cfg, waves, "Difficulty", Difficulty.Normal, null,
                "Difficulty of a run started without one ('arena start easy', 'arena start normal' or 'arena start hard' picks for " +
                "that run). Easy brings fewer creatures, in smaller groups, and Hard more, in bigger groups. Each difficulty keeps " +
                "its own arena record.");
            HardWaveSize = Synced(cfg, waves, "HardWaveSize", 1.5f, new AcceptableValueRange<float>(1f, 3f),
                "How many times more creatures a Hard wave has than a Normal one. It comes in as many groups, so they're bigger.");
            EasyWaveSize = Synced(cfg, waves, "EasyWaveSize", 0.6f, new AcceptableValueRange<float>(0.2f, 1f),
                "Share of a Normal wave's creatures that an Easy wave has. It comes in as many groups, so they're smaller.");

            const string timing = "3 - Timing";
            FirstIntermission = Synced(cfg, timing, "FirstIntermission", 120f, new AcceptableValueRange<float>(5f, 600f),
                "Seconds in the armory before wave 1.");
            Intermission = Synced(cfg, timing, "Intermission", 120f, new AcceptableValueRange<float>(5f, 600f),
                "Seconds between a cleared wave and the next.");
            GroupsPerWave = Synced(cfg, timing, "GroupsPerWave", 4, new AcceptableValueRange<int>(1, 20),
                "A wave comes out of the pens in this many groups, one after another, rather than all at once. Bigger waves " +
                "(more fighters, Hard) make bigger groups. 1: the whole wave at once.");
            GroupInterval = Synced(cfg, timing, "GroupInterval", 20f, new AcceptableValueRange<float>(5f, 120f),
                "Most seconds between groups. The next one comes sooner once the arena is nearly clear (NextGroupWhenLeft).");
            NextGroupWhenLeft = Synced(cfg, timing, "NextGroupWhenLeft", 0.25f, new AcceptableValueRange<float>(0f, 1f),
                "The next group comes out early once the creatures left in the arena are no more than this share of a group " +
                "(0.25: a quarter of one). 0: only once the arena is clear, or when GroupInterval is up.");
            MaxAlive = Synced(cfg, timing, "MaxAlive", 20, new AcceptableValueRange<int>(1, 100),
                "Most of a wave's creatures in the arena at once with one fighter (more with more: MaxAlivePerExtraFighter). " +
                "The rest wait their turn. Creatures that join a wave on their own, like the Elder's roots, don't count.");
            MaxAlivePerExtraFighter = Synced(cfg, timing, "MaxAlivePerExtraFighter", 3, new AcceptableValueRange<int>(0, 20),
                "How many more of a wave's creatures can be in the arena at once for each fighter after the first (bots count): " +
                "with MaxAlive 20, 3 makes it 29 for four fighters and 47 for ten. More is more work for the game running " +
                "them. 0: MaxAlive however many fight.");
            WipeGraceSeconds = Synced(cfg, timing, "WipeGraceSeconds", 10f, new AcceptableValueRange<float>(0f, 120f),
                "Seconds with nobody alive in the arena before the run ends. Fighters who walk out are warned when it starts counting.");
            ReadySeconds = Synced(cfg, timing, "ReadySeconds", 5f, new AcceptableValueRange<float>(0f, 60f),
                "Once every fighter has rung the ready bell by the armory gate, the wave starts this many seconds later.");

            const string armory = "4 - Armory";
            FoodsPerPlayer = Synced(cfg, armory, "FoodsPerPlayer", 3, new AcceptableValueRange<int>(0, 3),
                "Different foods on the table per player each intermission.");
            EitrFoodsPerPlayer = Synced(cfg, armory, "EitrFoodsPerPlayer", 2, new AcceptableValueRange<int>(0, 3),
                "Different eitr foods in each mage's wardrobe every intermission, on top of the food on the table, for their staff.");
            ExtraMeadChance = Synced(cfg, armory, "ExtraMeadChance", 0.35f, new AcceptableValueRange<float>(0f, 1f),
                "Chance per player of a bonus mead (stamina, resistance...) on top of the healing mead.");
            BossMeadChance = Synced(cfg, armory, "BossMeadChance", 0.5f, new AcceptableValueRange<float>(0f, 1f),
                "Before Bonemass, Yagluth and Fader, the table has a mead against the boss for every fighter: Poison " +
                "Resistance for Bonemass, Fire Resistance barley wine for Yagluth and Fader. It's always there before the " +
                "boss's own wave. This is the chance of it before each of the two waves leading up to it.");
            Arrows = Synced(cfg, armory, "Arrows", 40, new AcceptableValueRange<int>(0, 100),
                "Arrows in each archer's wardrobe every intermission. Warriors get half as many.");
            UpgradeCoins = Synced(cfg, armory, "UpgradeCoins", 5, new AcceptableValueRange<int>(0, 100),
                "During a run, upgrading gear at the armory's stations costs coins instead of materials: this many for " +
                "2 stars, twice as many for 3, three times for 4. Coins come from the Golden Fuling and the curse " +
                "challenge, and keep until spent. 0: upgrades cost the usual materials.");
            BallistaCoins = Synced(cfg, armory, "BallistaCoins", Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Ballista),
                new AcceptableValueRange<int>(0, 1000), "Coins for a run-only ballista in the black forge shop. Four shared mounts and unlimited ammo. 0 disables buying.");
            BallistaUpgradeCoins = Synced(cfg, armory, "BallistaUpgradeCoins", Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.BallistaUpgrade),
                new AcceptableValueRange<int>(0, 1000), "Team bolt upgrade at the black forge. 0 disables buying.");
            WolfCoins = Synced(cfg, armory, "WolfCoins", Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Wolf),
                new AcceptableValueRange<int>(0, 1000), "Coins for a tamed wolf. Stays for the run, back to full health each break; if killed, it comes back then. 0 disables buying.");
            AsksvinCoins = Synced(cfg, armory, "AsksvinCoins", Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Asksvin),
                new AcceptableValueRange<int>(0, 1000), "Coins for a tamed asksvin. Stays for the run, back to full health each break; if killed, it comes back then. 0 disables buying.");
            MooseCoins = Synced(cfg, armory, "MooseCoins", Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Moose),
                new AcceptableValueRange<int>(0, 1000), "Coins for a tamed moose. Stays for the run, back to full health each break; if killed, it comes back then. 0 disables buying.");
            StarCoins = Synced(cfg, armory, "StarCoins", Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Star),
                new AcceptableValueRange<int>(0, 1000), "Coins for one more star on your companion, up to 2: each adds its own " +
                "health again and half its damage, and stays when it comes back. 0 disables buying.");
            // Existing profiles keep hand-tuned prices and disabled offers.
            var petBalance = cfg.Bind(armory, "CompanionBalanceVersion", 0, "Companion price migration version.");
            if (petBalance.Value < 1)
            {
                if (WolfCoins.Value == 15) WolfCoins.Value = Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Wolf);
                if (AsksvinCoins.Value == 25) AsksvinCoins.Value = Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Asksvin);
                if (MooseCoins.Value == 40) MooseCoins.Value = Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Moose);
                petBalance.Value = 1;
            }
            TeamCompanions = Synced(cfg, armory, "TeamCompanions", Armory.ForgeCatalog.TeamCompanions,
                new AcceptableValueRange<int>(1, 30), "Maximum purchased companions for the whole team, counting killed ones waiting to come back. Wolf Pack summons do not use these places.");
            CompanionGrowth = Synced(cfg, armory, "CompanionGrowth", 0.5f, new AcceptableValueRange<float>(0f, 2f),
                "Each animal is sold from two biomes before its home (wolves the Mountains, asksvin the Ashlands, moose the " +
                "Deep North) and has its own strength up to its home. For each biome after that it has this much more health " +
                "and damage, compounding: 0.5 is x1.5, then x2.25. 0: its own strength everywhere.");
            ConfigEntry<int> forgePrices = cfg.Bind(armory, "ForgePriceVersion", 0,
                "Internal migration version for forge price defaults.");
            if (forgePrices.Value < 1)
            {
                if (BallistaCoins.Value == 50) BallistaCoins.Value = Armory.ForgeCatalog.DefaultPrice(Armory.ForgeOffer.Ballista);
                forgePrices.Value = 1;
            }
            SpoilsPerPlayer = Synced(cfg, armory, "SpoilsPerPlayer", 2, new AcceptableValueRange<int>(0, 10),
                "Random extras in every player's wardrobe after every beaten wave, the same number each: the biome's other armor sets, " +
                "odd weapons, bombs, arrows and meads, or a 2-3 star copy of the biome's gear.");
            CreatureLoot = Synced(cfg, armory, "CreatureLoot", false, null,
                "Creatures drop their usual loot. Off by default: the armory provides.");

            const string bots = "5 - Bots";
            BotDamageTaken = Synced(cfg, bots, "BotDamageTaken", 0.5f, new AcceptableValueRange<float>(0.1f, 2f),
                "Share of the damage bots ('arena bots') take from creatures. Bots can't block, dodge or drink meads, " +
                "so they take less than a player would to keep up. Raise it to make them more fragile.");

            const string fighters = "6 - Fighters";
            StartSkill = Synced(cfg, fighters, "StartSkill", 25, new AcceptableValueRange<int>(0, 100),
                "Every fighter's skills are set to this for the first wave, whatever they were, and put back as they were " +
                "when the run ends. 0 leaves skills alone (SkillPerWave too).");
            SkillPerWave = Synced(cfg, fighters, "SkillPerWave", 5, new AcceptableValueRange<int>(0, 25),
                "Every skill goes up this much with each wave after the first, up to 100. A run started at a later wave " +
                "starts at that wave's level.");
            FifthRow = Synced(cfg, fighters, "FifthInventoryRow", true, null,
                "Fighters get a fifth inventory row for the run (when PutGearAside is on). It goes when the run ends.");
            PutGearAside = Synced(cfg, fighters, "PutGearAside", true, null,
                "Fighters' own inventories are put aside when a run starts and given back when it ends, so everyone " +
                "fights with what the armory hands out. Off: fighters bring their own gear and keep what they take.");

            const string harpoon = "7 - Harpooned";
            HarpoonedChance = Synced(cfg, harpoon, "HarpoonedChance", 0.5f, new AcceptableValueRange<float>(0f, 1f),
                "Chance that a wave is harpooned: the fighters are chained in pairs (three in a line if there's an odd number). " +
                "It's rolled apart from the curses, so " +
                "a wave can be both. Announced at the start of the intermission before the wave. 0 turns it off, 1 harpoons " +
                "every wave. Takes two fighters (bots count). 'arena chain' harpoons the next wave whatever the chance.");
            FirstHarpoonedWave = Synced(cfg, harpoon, "FirstHarpoonedWave", 2, new AcceptableValueRange<int>(1, 100),
                "The first wave that can be harpooned.");
            ChainLength = Synced(cfg, harpoon, "ChainLength", 8f, new AcceptableValueRange<float>(3f, 20f),
                "Length of a chain in metres. Pull further than that and you drag your partner along.");
            Clothesline = Synced(cfg, harpoon, "Clothesline", true, null,
                "A chain swept into a monster knocks it down: it staggers (and takes double damage while it does), gets " +
                "pushed back and takes a little damage. Two partners running the same way sweep the whole chain; one " +
                "running sweeps the half nearest them.");
            ClotheslineSpeed = Synced(cfg, harpoon, "ClotheslineSpeed", 2f, new AcceptableValueRange<float>(0.5f, 7f),
                "How fast (m/s) the chain and a monster must meet to knock it down, counting the monster's own run at the " +
                "chain. Each part of the chain moves as fast as the partners either side of it (players jog at 4 and sprint " +
                "at 7), and a chain held still knocks nothing down.");
            ClotheslineDamage = Synced(cfg, harpoon, "ClotheslineDamage", 0.05f, new AcceptableValueRange<float>(0f, 0.5f),
                "Damage a chain does when it knocks a monster down, as a share of the monster's full health (blunt, so " +
                "armor and resistances apply).");

            const string curses = "8 - Curses";
            CurseChance = Synced(cfg, curses, "CurseChance", 1f, new AcceptableValueRange<float>(0f, 1f),
                "Chance that a wave is cursed: a blizzard, hiccups, ice and so on ('9 - Curse list'). It's announced at the " +
                "start of the intermission before the wave (from FirstCursedWave on). 0 turns curses off, 1 (the default) curses every wave. " +
                "'arena curse <name>' curses the next wave whatever the chance.");
            FirstCursedWave = Synced(cfg, curses, "FirstCursedWave", 2, new AcceptableValueRange<int>(1, 100),
                "The first wave that can be cursed.");
            DoubleCurseChance = Synced(cfg, curses, "DoubleCurseChance", 0.33f, new AcceptableValueRange<float>(0f, 1f),
                "Base chance of a second curse. Higher for environmental openers and waves 21–30. 0 disables double rolls.");
            FirstHordeCurseWave = Synced(cfg, curses, "FirstHordeCurseWave", 7, new AcceptableValueRange<int>(1, 100),
                "The first wave the curses on the horde (Fast, Armored, Explosive, Vampiric and Vomiting Horde, Seeing Stars) can be rolled " +
                "or offered in the vote. A wave gets one of them at most. 'arena curse' still adds any.");
            CurseVote = Synced(cfg, curses, "CurseVote", true, null,
                "The curse challenge: between waves, one more curse is offered on top of the coming wave's own. The " +
                "fighters vote at the rune stone; if more than half of the players alive at the arena vote for it before " +
                "the wave starts, the wave gets it, and beating the wave pays out coins and perk picks. " +
                "Not voting counts as no, so nobody is cursed without agreeing to it.");
            CurseVoteFirstWave = Synced(cfg, curses, "CurseVoteFirstWave", 2, new AcceptableValueRange<int>(1, 100),
                "The first wave the curse challenge is offered for.");
            ChallengeCoins = Synced(cfg, curses, "ChallengeCoins", 10, new AcceptableValueRange<int>(0, 100),
                "Coins each player gets for beating a wave with its curse challenge on, on top of the perk picks " +
                "('12 - Perks / ChallengePerkPicks'). Coins pay for upgrades at the armory's stations ('4 - Armory / UpgradeCoins').");
            MusicalChairsSeconds = Synced(cfg, curses, "MusicalChairsSeconds", 30f, new AcceptableValueRange<float>(10f, 120f),
                "Musical Chairs: seconds between swaps.");
            IceSlide = Synced(cfg, curses, "IceSlide", 1.8f, new AcceptableValueRange<float>(0.2f, 5f),
                "Ice Rink: how slippery the ice is, in seconds. That's how long you take to get two thirds of the way to " +
                "full speed, or to slow down by two thirds once you let go. Higher is slipperier. From a jog you slide " +
                "about 4 m for each second of it (about 7 m at 1.8), and nearly twice as far from a sprint.");
            PolymorphEvery = Synced(cfg, curses, "PolymorphEvery", 20f, new AcceptableValueRange<float>(10f, 120f),
                "Polymorph: seconds between the fighters turning into animals, the first time this long into the wave.");
            PolymorphLength = Synced(cfg, curses, "PolymorphLength", 3f, new AcceptableValueRange<float>(1f, 10f),
                "Polymorph: seconds the fighters stay animals each time.");

            const string list = "9 - Curse list";
            curseOn.Clear();
            foreach (Curse curse in GauntletCurses.All)
            {
                curseOn[curse] = Synced(cfg, list, curse.ToString(), true, null,
                    $"{GauntletCurses.Name(curse)} can curse a wave: {CurseHelp(curse)}");
            }

            const string fuling = "10 - Golden Fuling";
            GoldenFulingChance = Synced(cfg, fuling, "Chance", 0.25f, new AcceptableValueRange<float>(0f, 1f),
                "Chance that a Golden Fuling turns up partway through a wave. It doesn't fight: it runs from the fighters, " +
                "and gets away after Seconds. Catch it and every player gets Coins. It isn't part " +
                "of the wave, so the wave can be beaten without it. 0 turns it off.");
            FirstGoldenFulingWave = Synced(cfg, fuling, "FirstWave", 2, new AcceptableValueRange<int>(1, 100),
                "The first wave a Golden Fuling can turn up in.");
            GoldenFulingSeconds = Synced(cfg, fuling, "Seconds", 30f, new AcceptableValueRange<float>(10f, 120f),
                "Seconds the Golden Fuling stays before it gets away.");
            FulingCoins = Synced(cfg, fuling, "Coins", 15, new AcceptableValueRange<int>(0, 100),
                "Coins each player gets when the Golden Fuling is caught, for upgrades at the armory's stations.");

            // Each player's own taste, so not synced from the host.
            const string sound = "11 - Sound";
            ArenaMusic = cfg.Bind(sound, "ArenaMusic", true,
                "During a run, near the arena, the music is the wave's biome (the Black Forest's, the Swamp's...) and a " +
                "boss wave has the boss's own. Off: the game picks the music as usual. Only your own game.");
            Horns = cfg.Bind(sound, "Horns", true,
                "A war horn when a wave starts and a victory call when it's beaten. Only your own game.");
            HornVolume = cfg.Bind(sound, "HornVolume", 0.8f, new ConfigDescription(
                "Volume of the horns, on top of the game's sound effects volume.", new AcceptableValueRange<float>(0f, 1f)));

            const string perks = "12 - Perks";
            Perks = Synced(cfg, perks, "Perks", true, null,
                "Perks between waves: every beaten wave earns each player a perk pick. Between waves, open the perk panel " +
                "(PerkKey) and pick one of three. Common perks make a number bigger (damage, health, stamina); Rare, Epic " +
                "and Legendary ones change how you fight (frost, fire and poison hits, chain lightning, wolves, a second " +
                "jump, cheating death). Each can be taken a few times, and they last the rest of the run. Bots don't take " +
                "perks. A run started past wave 1 begins with the picks the waves before it would have earned.");
            PicksPerWave = Synced(cfg, perks, "PicksPerWave", 1, new AcceptableValueRange<int>(0, 3),
                "Perk picks each player earns for every wave beaten.");
            ChallengePerkPicks = Synced(cfg, perks, "ChallengePerkPicks", 1, new AcceptableValueRange<int>(0, 3),
                "Extra perk picks each player earns for beating a wave with its curse challenge on ('8 - Curses / CurseVote'), " +
                "on top of the challenge's treasure. Their offers come a tier better: each card's Common becomes Rare, Rare Epic, and Epic Legendary.");
            CursePerkChance = Synced(cfg, perks, "CursePerkChance", 0.25f, new AcceptableValueRange<float>(0f, 1f),
                "For each curse on a beaten wave (Harpooned counts), the chance that it pays off with one more perk pick " +
                "for everyone. 0 turns it off.");
            PerkTierOdds = Synced(cfg, perks, "TierOdds", "55, 24, 15.5, 5.5", null,
                "How often each card offered is Common, Rare, Epic or Legendary, in that order, in the first offers. " +
                "Any numbers: they're shares of their sum. They move a little every wave towards LateTierOdds.");
            LatePerkTierOdds = Synced(cfg, perks, "LateTierOdds", "42.5, 27, 19.5, 11", null,
                $"The tier odds from wave {Run.GauntletPerks.LateOddsWave} on (Common, Rare, Epic, Legendary).");
            PathPerkWeight = Synced(cfg, perks, "PathPerkWeight", Run.GauntletPerks.DefaultPathWeight,
                new AcceptableValueRange<float>(1f, 10f),
                "How many times likelier a perk of your own path (warrior, archer or mage) is to come up than any " +
                "other of its tier. Each path also has perks of its own, offered only on that path. 1: no lean.");
            // Migrate original and first-playtest default odds once. Custom odds are retained.
            ConfigEntry<int> balance = cfg.Bind(perks, "RarityBalanceVersion", 0,
                "Internal migration version for perk rarity defaults. Leave this value alone.");
            if (balance.Value < 2)
            {
                if (GauntletPerks.IsLegacyOdds(PerkTierOdds.Value, false)) PerkTierOdds.Value = "55, 24, 15.5, 5.5";
                if (GauntletPerks.IsLegacyOdds(LatePerkTierOdds.Value, true)) LatePerkTierOdds.Value = "42.5, 27, 19.5, 11";
                balance.Value = 2;
            }
            PerkKey = cfg.Bind(perks, "PerkKey", new KeyboardShortcut(UnityEngine.KeyCode.P),
                "Opens and closes the perk panel between waves. Only your own game.");

            const string ultimates = "15 - Ultimates";
            Ultimates = Synced(cfg, ultimates, "Ultimates", true, null,
                "Ultimates: in the break before FirstWave, every player chooses a big move from their path's own " +
                "(warrior, archer or mage) in the perk panel. It's theirs for the rest of the run, " +
                "to use once a wave in the fight with UltimateKey. Bots don't get one.");
            FirstUltimateWave = Synced(cfg, ultimates, "FirstWave", 10, new AcceptableValueRange<int>(1, 100),
                "The first wave ultimates can be used in. They're chosen in the break before it; a run started at or past it " +
                "chooses them at once. Every WavesPerTier waves after this, scaling ultimates gain a rank, up to rank 6.");
            UltimateKey = cfg.Bind(ultimates, "UltimateKey", new KeyboardShortcut(UnityEngine.KeyCode.R),
                "Unleashes your ultimate, once a wave, in the fight. In the arena it takes the key over from the game " +
                "(R normally puts your weapons away); anywhere else the key works as usual. Only your own game.");

            SecondUltimateWave = Synced(cfg, ultimates, "SecondWave", 20, new AcceptableValueRange<int>(1, 100),
                "Choose another ultimate from your path at this wave, once you have your first.");
            SecondUltimateKey = cfg.Bind(ultimates, "SecondUltimateKey", new KeyboardShortcut(UnityEngine.KeyCode.F),
                "Cast your second ultimate during wave combat. Replaces the guardian power key only then.");

            ScoreKey = cfg.Bind("16 - Score screen", "CloseKey", new KeyboardShortcut(UnityEngine.KeyCode.LeftShift),
                "Closes the score screen at the end of a run (after its first second, so a sprint as the run ends doesn't " +
                "close it unseen). 'arena score' in the console shows it again. Only your own game.");

            const string panel = "17 - Gauntlet panel";
            PanelKey = cfg.Bind(panel, "Key", new KeyboardShortcut(UnityEngine.KeyCode.F7),
                "Opens and closes the gauntlet panel: create an arena and its portal without the console (host and admins), " +
                "how to play, how to reach an arena, and feedback links. Only your own game.");
            ShowWelcome = cfg.Bind(panel, "ShowOnLoad", true,
                "Open the gauntlet panel once each time you load into a world. The panel's 'Don't show this again' box " +
                "turns it off. Only your own game.");

            const string traps = "13 - Traps";
            Traps = Synced(cfg, traps, "Traps", true, null,
                "Traps in the arena, which hurt monsters and fighters alike: spike strips across the paths from the pens, " +
                "and fire vents, sweeping logs and lava pools that turn up as the waves go on. A wave's traps show, harmless, through " +
                "the break before it, and work from a few seconds after it starts. Off: no traps, though 'arena trap <name>' " +
                "still puts one in.");
            FirstTrapWave = Synced(cfg, traps, "FirstTrapWave", 2, new AcceptableValueRange<int>(1, 100),
                "The first wave with traps.");
            SpikeStrips = Synced(cfg, traps, "SpikeStrips", 2, new AcceptableValueRange<int>(0, TrapPlan.MaxSpikeStrips),
                "Spike strips on every wave from FirstTrapWave, across the paths from the pens to the middle. They stab " +
                "whatever stands on them, once a second; jump them, or lead monsters over them.");
            MaxTraps = Synced(cfg, traps, "MaxTraps", 4, new AcceptableValueRange<int>(0, 8),
                "Most fire vents, sweeping logs and lava pools on a wave. The first wave with traps gets one, and one more comes " +
                "every MoreTrapsEvery waves. 0: only the spike strips.");
            MoreTrapsEvery = Synced(cfg, traps, "MoreTrapsEvery", 3, new AcceptableValueRange<int>(1, 20),
                "Waves between one more fire vent, sweeping log or lava pool and the next.");
            LavaPools = Synced(cfg, traps, "LavaPools", true, null,
                "Lava pools among the traps the dice pick: a disc of the black forge's lava that burns whatever walks in. " +
                "Off: only fire vents and sweeping logs, though 'arena trap lava' still puts one in.");
            TrapDamage = Synced(cfg, traps, "TrapDamage", 1f, new AcceptableValueRange<float>(0f, 5f),
                "How hard the traps hit, times their usual damage (which grows with the wave's biome). Bosses take half. " +
                "0: the traps are only for show.");
        }

        public static TrapSettings ToTrapSettings() => new TrapSettings
        {
            Enabled = Traps.Value,
            FirstWave = FirstTrapWave.Value,
            SpikeStrips = SpikeStrips.Value,
            MaxTraps = MaxTraps.Value,
            MoreEvery = MoreTrapsEvery.Value,
            NoLava = !LavaPools.Value,
        };

        /// <summary>What a curse does, for its line in the config file.</summary>
        private static string CurseHelp(Curse curse) => curse switch
        {
            Curse.Blizzard => "a snowstorm over the arena. Fighters freeze unless they stand by a brazier or have frost resistance.",
            Curse.Rain => "a thunderstorm over the arena. Everyone in it is wet.",
            Curse.Hiccups => "players and bots jump now and then. These forced jumps cost no stamina.",
            Curse.Drunk => "the way players walk wobbles from side to side.",
            Curse.Butterfingers => "every 12 to 25 seconds, players drop the weapon in their hands.",
            Curse.IceRink => "everything in the arena slides: slow to get going, slow to stop ('8 - Curses / IceSlide').",
            Curse.DeepSnow => "fresh Deep North snow slows grounded fighters and monsters by 40%. Follow packed tracks for full speed.",
            Curse.MoonGravity => "everything in the arena falls slowly, so jumps go high. No fall damage.",
            Curse.Yeet => "every hit pushes four times as hard, and lifts its target off the ground.",
            Curse.Delicious => "every creature goes for one fighter, and a new one when they fall. Takes two fighters.",
            Curse.MusicalChairs => "every MusicalChairsSeconds, the fighters in the arena swap places. Takes two fighters.",
            Curse.Gale => "a gale pushes everything in the arena along, coming round the compass every few minutes, in gusts.",
            Curse.GlassCannon => "every hit by or on a fighter (bots too) does double damage.",
            Curse.Blackout => "night falls over the arena and the sky goes dark. The braziers light it, and there's a torch on the table for each fighter.",
            Curse.Mirror => "the picture is mirrored left to right for everyone in the arena, so turning and strafing feel the wrong way round.",
            Curse.Vampire => "fighters lose health all the time (never below a quarter of it), and every hit they land heals them by a third of its damage.",
            Curse.FloorIsLava => "every 18 seconds the ground is lava for 4 seconds. The HUD counts down to each one, and for the last " +
                                 "3 seconds glowing cracks warn you. The first eruption comes 9 to 27 seconds into the wave. Anything " +
                                 "standing on the ground burns, monsters too; anyone in the air or standing on something built (a low " +
                                 "wall, a step) doesn't.",
            Curse.Polymorph => "every PolymorphEvery seconds, every fighter (bots too) turns into a neck, a chicken or a boar for " +
                               "PolymorphLength seconds. They can still run, but can't attack or block. The HUD counts down to it.",
            Curse.SeeingStars => "every wave monster has one more star than it would (a 2-star one has 3, past MaxStars). Bosses are exempt.",
            Curse.FastHorde or Curse.ArmoredHorde or Curse.ExplosiveHorde or Curse.VampiricHorde or Curse.VomitingHorde => GauntletCurses.Blurb(curse) + ".",
            _ => "",
        };

        public static WaveSettings ToWaveSettings(Difficulty difficulty = Difficulty.Normal)
        {
            return new WaveSettings
            {
                BaseBudget = BaseBudget.Value,
                BudgetGrowth = BudgetGrowth.Value,
                PerExtraPlayer = PerExtraPlayer.Value,
                MaxSpawnsPerWave = MaxSpawnsPerWave.Value,
                SizeMultiplier = SizeFor(difficulty),
                StarChancePerWave = StarChancePerWave.Value,
                MaxStarChance = MaxStarChance.Value,
                MaxLevel = MaxStars.Value + 1,
                BossWaves = BossWaves.Value,
                TwinBossChance = TwinBossChance.Value,
                BossHealth = BossHealth.Value,
                BossHealthDropPerBoss = BossHealthDropPerBoss.Value,
                BossHealthPerExtraFighter = BossHealthPerExtraFighter.Value,
                RagnarokEvery = RagnarokEvery.Value,
                RagnarokBiomes = RagnarokBiomes.Value,
                TraitChance = MonsterTraitChance.Value,
                FirstTraitWave = FirstMonsterTraitWave.Value,
                TraitChancePerWave = MonsterTraitChancePerWave.Value,
                MaxTraitChance = MaxMonsterTraitChance.Value,
                SecondTraitWave = SecondMonsterTraitWave.Value,
                SecondTraitChance = SecondMonsterTraitChance.Value,
                WavesPerTier = WavesPerTier.Value,
            };
        }

        /// <summary>How many times more creatures a wave of this difficulty has than a Normal one.</summary>
        public static float SizeFor(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Hard => UnityEngine.Mathf.Max(1f, HardWaveSize.Value),
            Difficulty.Easy => UnityEngine.Mathf.Clamp(EasyWaveSize.Value, 0.2f, 1f),
            _ => 1f,
        };

        /// <summary>The perk tier odds the config gives (the late ones, or the first), or the defaults if they don't read.</summary>
        public static float[] TierOdds(bool late)
        {
            ConfigEntry<string> entry = late ? LatePerkTierOdds : PerkTierOdds;
            if (entry != null && Run.GauntletPerks.TryParseOdds(entry.Value, out float[] odds)) return odds;
            return late ? Run.GauntletPerks.DefaultLateOdds : Run.GauntletPerks.DefaultOdds;
        }

        private static ConfigEntry<T> Synced<T>(ConfigFile cfg, string section, string key, T value,
            AcceptableValueBase range, string description)
        {
            return cfg.Bind(section, key, value,
                new ConfigDescription(description, range, new ConfigurationManagerAttributes { IsAdminOnly = true }));
        }
    }
}
