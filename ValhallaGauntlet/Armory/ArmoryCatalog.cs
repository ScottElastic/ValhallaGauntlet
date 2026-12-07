using System;
using System.Collections.Generic;
using System.Linq;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Armory
{
    /// <summary>
    /// What the armory hands out, by biome tier (the same tiers as the waves). Item prefab names;
    /// unknown names are skipped and listed when a run starts, so a game update that renames an
    /// item can't break a restock.
    /// </summary>
    internal static class ArmoryCatalog
    {
        /// <summary>
        /// Gear per tier, in steps. A tier's waves hand its steps out in order, one step per
        /// wave with the default 3 waves per tier. Everyone gets the same gear on their own
        /// station: by a tier's second wave that's a full set of the biome's armor, and by its
        /// third a choice of weapons.
        /// </summary>
        public static readonly string[][][] Gear =
        {
            // 0 Meadows: a club and leather, then a cape, axe and bow, then troll armor.
            new[]
            {
                new[] { "Club", "ShieldWood", "ArmorLeatherChest", "ArmorLeatherLegs" },
                new[] { "CapeTrollHide", "HelmetLeather", "AxeStone", "Bow" },
                new[] { "ArmorTrollLeatherChest", "ArmorTrollLeatherLegs", "HelmetTrollLeather", "AxeFlint", "SpearFlint" },
            },
            // 1 Black Forest
            new[]
            {
                new[] { "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "SwordBronze", "BowFineWood" },
                new[] { "MaceBronze", "AxeBronze", "ShieldBronzeBuckler", "KnifeCopper" },
                new[] { "AtgeirBronze", "SpearBronze", "ShieldBoneTower", "FistBjornClaw" },
            },
            // 2 Swamp
            new[]
            {
                new[] { "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "SwordIron", "ShieldBanded" },
                new[] { "MaceIron", "AxeIron", "BowHuntsman", "ShieldIronBuckler" },
                new[] { "SledgeIron", "AtgeirIron", "Battleaxe", "ShieldIronTower" },
            },
            // 3 Mountains
            new[]
            {
                new[] { "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf", "SwordSilver" },
                new[] { "MaceSilver", "SpearWolfFang", "BowDraugrFang", "ShieldSilver" },
                new[] { "BattleaxeCrystal", "KnifeSilver", "FistFenrirClaw", "ShieldSerpentscale" },
            },
            // 4 Plains
            new[]
            {
                new[] { "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen", "SwordBlackmetal" },
                new[] { "AxeBlackMetal", "AtgeirBlackmetal", "ShieldBlackmetal", "KnifeBlackMetal" },
                new[] { "MaceNeedle", "BattleaxeBlackmetal", "CapeLox", "ShieldBlackmetalTower" },
            },
            // 5 Mistlands: magic from here on. A staff with the first wave (and eitr food on the
            // table, see EitrFood), the biome's mage armor with the second.
            new[]
            {
                new[] { "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather", "SwordMistwalker", "StaffFireball" },
                new[] { "BowSpineSnap", "ShieldCarapace", "SpearCarapace", "KnifeSkollAndHati", "StaffIceShards",
                        "ArmorMageChest", "ArmorMageLegs", "HelmetMage" },
                new[] { "THSwordKrom", "AxeJotunBane", "AtgeirHimminAfl", "SledgeDemolisher", "StaffShield", "StaffSkeleton" },
            },
            // 6 Ashlands
            new[]
            {
                new[] { "ArmorFlametalChest", "ArmorFlametalLegs", "HelmetFlametal", "CapeAsh", "SwordNiedhogg", "StaffClusterbomb" },
                new[] { "BowAshlands", "ShieldFlametal", "MaceEldner", "SpearSplitner", "StaffLightning",
                        "ArmorMageChest_Ashlands", "ArmorMageLegs_Ashlands", "HelmetMage_Ashlands" },
                new[] { "THSwordSlayer", "AxeBerzerkr", "BattleaxeSkullSplittur", "ShieldFlametalTower", "StaffGreenRoots", "StaffRedTroll" },
            },
            // 7 Deep North
            new[]
            {
                new[] { "ArmorDeepNorthHeavyChest", "ArmorDeepNorthHeavylegs", "HelmetDNHeavy", "CapeDeepNorth", "SwordGold", "StaffOrbofAhri" },
                new[] { "BowGold", "ShieldGold", "MaceGold", "SpearGold", "StaffFrostOrbs",
                        "ArmorDeepNorthMageChest", "ArmorDeepNorthMagelegs", "HelmetDNMage", "CapeDeepNorthMage" },
                new[] { "THSwordGold", "AxeGold", "AtgeirGold", "BattleaxeGold", "StaffSpiritCaller" },
            },
        };

        /// <summary>
        /// Random extras for the spoils chest after a beaten wave: the biome's other armor sets,
        /// odd weapons, bombs, arrows and meads. Stack is how many come at once.
        /// </summary>
        public static readonly (string Prefab, int Stack)[][] Spoils =
        {
            // 0 Meadows
            new[]
            {
                ("ShieldWoodTower", 1), ("KnifeFlint", 1), ("CapeDeerHide", 1), ("SpearFlint", 1),
                ("ArrowFlint", 20), ("ArrowFire", 15), ("MeadTasty", 1), ("MeadStaminaMinor", 1),
            },
            // 1 Black Forest: berserker leathers.
            new[]
            {
                ("ArmorBerserkerChest", 1), ("ArmorBerserkerLegs", 1), ("HelmetBerserkerHood", 1), ("SledgeStagbreaker", 1),
                ("ArrowBronze", 20), ("ArrowFire", 20), ("MeadHealthMinor", 1), ("MeadStaminaMinor", 1),
            },
            // 2 Swamp: root armor.
            new[]
            {
                ("ArmorRootChest", 1), ("ArmorRootLegs", 1), ("HelmetRoot", 1), ("ShieldIronSquare", 1), ("SpearElderbark", 1),
                ("BombOoze", 3), ("ArrowPoison", 20), ("MeadPoisonResist", 1),
            },
            // 3 Mountains: fenris and undead berserker armor.
            new[]
            {
                ("ArmorFenringChest", 1), ("ArmorFenringLegs", 1), ("HelmetFenring", 1),
                ("ArmorBerserkerUndeadChest", 1), ("ArmorBerserkerUndeadLegs", 1), ("HelmetBerserkerUndead", 1),
                ("ArrowFrost", 20), ("MeadFrostResist", 1),
            },
            // 4 Plains: lox armor and Megingjord.
            new[]
            {
                ("ArmorLoxChest", 1), ("ArmorLoxLegs", 1), ("HelmetLox", 1), ("BeltStrength", 1), ("FistBjornUndeadClaw", 1),
                ("ArrowNeedle", 20), ("ArrowObsidian", 20), ("MeadStaminaMedium", 1),
            },
            // 5 Mistlands (eitr-weave is gear now).
            new[]
            {
                ("ShieldCarapaceBuckler", 1), ("BombBile", 3), ("ArrowCarapace", 20), ("MeadHealthMedium", 1),
                ("MeadLightfoot", 1), ("MeadEitrMinor", 1), ("MeadEitrMinor", 1),
            },
            // 6 Ashlands: ask armor and the asksvin cape (embla is gear now).
            new[]
            {
                ("ArmorAshlandsMediumChest", 1), ("ArmorAshlandsMediumlegs", 1), ("HelmetAshlandsMediumHood", 1),
                ("CapeAsksvin", 1), ("BombLava", 3), ("ArrowCharred", 20), ("MeadEitrLingering", 1),
            },
            // 7 Deep North: the medium set and golden odds and ends.
            new[]
            {
                ("ArmorDeepNorthMediumChest", 1), ("ArmorDeepNorthMediumlegs", 1), ("HelmetDNMediumHood", 1),
                ("ShieldGoldBuckler", 1), ("ShieldGoldTower", 1), ("KnifeGold", 1), ("SledgeGold", 1), ("FistGold", 1),
                ("ArrowBloodGold", 20), ("MeadHealthMajor", 1), ("MeadEitrLingering", 1),
            },
        };

        /// <summary>Chance that a spoil is an upgraded (2 or 3 star) copy of the tier's gear instead.</summary>
        public const double UpgradeChance = 0.3;

        /// <summary>The same, for the Golden Fuling's hoard: richer.</summary>
        public const double HoardUpgradeChance = 0.5;

        /// <summary>Blackout: one for each fighter on the table.</summary>
        public const string Torch = "Torch";

        /// <summary>Arrows for the tier, handed out every wave once a bow has been.</summary>
        public static readonly string[] Arrows =
        {
            "ArrowWood", "ArrowFlint", "ArrowIron", "ArrowSilver", "ArrowNeedle", "ArrowCarapace", "ArrowCharred", "ArrowBloodGold",
        };

        /// <summary>Food per tier. Each player gets a few different ones, from lower tiers if a tier runs short.</summary>
        public static readonly string[][] Food =
        {
            new[] { "Raspberry", "Honey", "CookedMeat", "NeckTailGrilled", "Mushroom" },
            new[] { "Blueberries", "CookedDeerMeat", "QueensJam", "CarrotSoup", "DeerStew" },
            new[] { "Sausages", "TurnipStew", "BlackSoup", "ShocklateSmoothie" },
            new[] { "OnionSoup", "WolfMeatSkewer", "Eyescream", "WolfJerky", "SerpentStew" },
            new[] { "LoxPie", "FishWraps", "BloodPudding", "Bread" },
            // From here on the eitr foods have a list of their own (EitrFood).
            new[] { "MeatPlatter", "HoneyGlazedChicken", "MisthareSupreme", "Salad", "MushroomOmelette", "FishAndBread" },
            new[] { "FierySvinstew", "MashedMeat", "PiquantPie", "RoastedCrustPie", "ScorchingMedley", "SpicyMarmalade" },
            new[] { "MooseKebab", "SealSoup", "SmokedMooseMeat", "KaleChips", "Lingondricka", "Pancakes" },
        };

        /// <summary>
        /// Food with eitr, for the staves: none before the Mistlands. From then on every fighter
        /// gets a few different ones on top of their usual food (<see cref="GauntletConfig.EitrFoodsPerPlayer"/>),
        /// so whoever wants to cast can eat for it.
        /// </summary>
        public static readonly string[][] EitrFood =
        {
            new string[0],
            new string[0],
            new string[0],
            new string[0],
            new string[0],
            new[] { "YggdrasilPorridge", "SeekerAspic", "MagicallyStuffedShroom" },
            new[] { "SparklingShroomshake", "MarinatedGreens", "SizzlingBerryBroth" },
            new[] { "MeatballsMashedPoteitr", "BakedPoteitr", "FishSoup", "SmokedFish", "OvenPancake" },
        };

        /// <summary>One per player every intermission.</summary>
        public static string HealthMead(int tier) =>
            tier <= 2 ? "MeadHealthMinor" : tier <= 5 ? "MeadHealthMedium" : "MeadHealthMajor";

        /// <summary>
        /// Bukeperries: eating one throws up every food you've eaten, so you can eat others. The
        /// armory's barrel is topped up to this many per fighter every intermission.
        /// </summary>
        public const string FoodClearer = "Pukeberries";
        public const int FoodClearersPerFighter = 3;

        /// <summary>Meads that can turn up as a bonus, from the tier they become useful.</summary>
        public static readonly (string Prefab, int Tier)[] ExtraMeads =
        {
            ("MeadStaminaMinor", 0),
            ("MeadTasty", 0),
            ("MeadPoisonResist", 2),
            ("MeadFrostResist", 3),
            ("MeadStaminaMedium", 4),
            ("BarleyWine", 4),
            ("MeadHasty", 5),
            ("MeadHealthLingering", 5),
            ("MeadStaminaLingering", 5),
            ("MeadEitrMinor", 5),
            ("MeadBzerker", 6),
            ("MeadEitrLingering", 6),
        };

        /// <summary>A mead against a boss's attacks, with the names players know them by.</summary>
        public sealed class BossMead
        {
            public readonly string Prefab;
            public readonly string Name;
            public readonly string Boss;

            public BossMead(string prefab, string name, string boss)
            {
                Prefab = prefab;
                Name = name;
                Boss = boss;
            }
        }

        /// <summary>
        /// Meads against a boss, by the boss's prefab: Bonemass poisons, Yagluth and Fader burn.
        /// The table has one for every fighter before the boss's own wave, and before each of the
        /// <see cref="BossMeadLeadWaves"/> waves leading up to it a <c>BossMeadChance</c> of one.
        /// </summary>
        public static readonly Dictionary<string, BossMead> BossMeads = new Dictionary<string, BossMead>
        {
            ["Bonemass"] = new BossMead("MeadPoisonResist", "Poison Resistance mead", "Bonemass"),
            ["GoblinKing"] = new BossMead("BarleyWine", "Fire Resistance barley wine", "Yagluth"),
            ["Fader"] = new BossMead("BarleyWine", "Fire Resistance barley wine", "Fader"),
        };

        /// <summary>Waves before a boss's own that may have its mead on the table.</summary>
        public const int BossMeadLeadWaves = 2;

        /// <summary>
        /// The mead against the boss ahead: the first boss wave from <paramref name="wave"/> to
        /// <see cref="BossMeadLeadWaves"/> waves later, if its boss has one. <paramref name="bossWave"/>
        /// is that boss's wave.
        /// </summary>
        public static BossMead BossMeadAhead(int wave, WaveSettings settings, out int bossWave)
        {
            bossWave = 0;
            for (int w = Math.Max(1, wave); w <= wave + BossMeadLeadWaves; w++)
            {
                if (WavePlanner.KindFor(w, settings) != WaveKind.Boss) continue;
                int tier = WavePlanner.TierFor(w, settings);
                WaveBoss boss = CreatureCatalog.Bosses.FirstOrDefault(b => b.Tier == tier);
                if (boss == null || !BossMeads.TryGetValue(boss.Prefab, out BossMead mead)) return null;
                bossWave = w;
                return mead;
            }

            return null;
        }

        public static int MaxTier => Gear.Length - 1;

        /// <summary>
        /// The gear handed out before <paramref name="wave"/>: the steps of its tier that fall on
        /// its place within the tier. With fewer waves per tier than steps, a wave gets several
        /// steps; with more, some waves bring no new gear.
        /// </summary>
        public static List<string> GearFor(int wave, int wavesPerTier)
        {
            var items = new List<string>();
            int per = Math.Max(1, wavesPerTier);
            int index = Math.Max(1, wave) - 1;
            int tier = index / per;
            if (tier > MaxTier) return items; // past the last tier: nothing new

            string[][] steps = Gear[tier];
            int place = index % per;
            int from = CeilDiv(place * steps.Length, per);
            int to = CeilDiv((place + 1) * steps.Length, per);
            for (int s = from; s < to && s < steps.Length; s++) items.AddRange(steps[s]);
            return items;
        }

        /// <summary>The gear of <paramref name="wave"/>'s tier handed out so far, up to and including that wave.</summary>
        public static List<string> TierGearSoFar(int wave, int wavesPerTier)
        {
            int per = Math.Max(1, wavesPerTier);
            int first = (Math.Max(1, wave) - 1) / per * per + 1;
            var items = new List<string>();
            for (int w = first; w <= wave; w++) items.AddRange(GearFor(w, per));
            return items;
        }

        /// <summary>Every item name the armory can hand out, to check them against the game.</summary>
        public static IEnumerable<string> AllItems()
        {
            return Gear.SelectMany(tier => tier.SelectMany(step => step))
                .Concat(Spoils.SelectMany(tier => tier.Select(s => s.Prefab)))
                .Concat(Arrows)
                .Concat(Food.SelectMany(f => f))
                .Concat(EitrFood.SelectMany(f => f))
                .Concat(new[] { HealthMead(0), HealthMead(3), HealthMead(6) })
                .Concat(ExtraMeads.Select(m => m.Prefab))
                .Concat(BossMeads.Values.Select(m => m.Prefab))
                .Concat(new[] { FoodClearer })
                .Distinct();
        }

        private static int CeilDiv(int a, int b) => (a + b - 1) / b;
    }
}
