using System;
using System.Collections.Generic;
using System.Linq;
using ValhallaGauntlet.Run;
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
        /// Each path's gear for a tier (the same tiers as the waves), handed out all at once
        /// before the tier's first wave, on the fighter's own station. A warrior gets the biome's
        /// heaviest armor, melee weapons, shields and a backup bow; an archer its bow, a knife and
        /// lighter armor (and arrows every wave); a mage robes and a knife, with the staves added
        /// by <see cref="Kit"/>. "Name*2" is the item at 2 stars.
        /// </summary>
        public static readonly string[][] WarriorKit =
        {
            // 0 Meadows
            new[] { "Club", "AxeFlint", "SpearFlint", "ShieldWood", "ShieldWoodTower",
                    "Bow", "ArmorLeatherChest", "ArmorLeatherLegs", "HelmetLeather", "CapeDeerHide" },
            // 1 Black Forest
            new[] { "SwordBronze", "MaceBronze", "AxeBronze", "AtgeirBronze", "FistBjornClaw", "ShieldBronzeBuckler", "ShieldBoneTower",
                    "Bow", "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "CapeTrollHide" },
            // 2 Swamp
            new[] { "SwordIron", "MaceIron", "AtgeirIron", "SledgeIron", "Battleaxe", "ShieldBanded", "ShieldIronTower",
                    "BowFineWood", "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "CapeTrollHide" },
            // 3 Mountains
            new[] { "SwordSilver", "MaceSilver", "BattleaxeCrystal", "SpearWolfFang", "FistFenrirClaw", "ShieldSilver", "ShieldSerpentscale",
                    "BowHuntsman", "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf" },
            // 4 Plains
            new[] { "SwordBlackmetal", "AxeBlackMetal", "AtgeirBlackmetal", "MaceNeedle", "BattleaxeBlackmetal", "ShieldBlackmetal",
                    "BowDraugrFang", "ShieldBlackmetalTower", "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen" },
            // 5 Mistlands
            new[] { "SwordMistwalker", "THSwordKrom", "AxeJotunBane", "AtgeirHimminAfl", "SledgeDemolisher", "ShieldCarapace",
                    "BowDraugrFang*3", "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather" },
            // 6 Ashlands
            new[] { "SwordNiedhogg", "THSwordSlayer", "AxeBerzerkr", "BattleaxeSkullSplittur", "MaceEldner", "ShieldFlametal",
                    "BowSpineSnap", "ShieldFlametalTower", "ArmorFlametalChest", "ArmorFlametalLegs", "HelmetFlametal", "CapeAsh" },
            // 7 Deep North
            new[] { "SwordGold", "THSwordGold", "AxeGold", "AtgeirGold", "BattleaxeGold", "MaceGold", "ShieldGold",
                    "BowAshlands", "ArmorDeepNorthHeavyChest", "ArmorDeepNorthHeavylegs", "HelmetDNHeavy", "CapeDeepNorth" },
        };

        public static readonly string[][] ArcherKit =
        {
            // 0 Meadows: troll leather, for sneaking up.
            new[] { "Bow", "KnifeFlint", "ArmorTrollLeatherChest", "ArmorTrollLeatherLegs", "HelmetTrollLeather", "CapeTrollHide" },
            // 1 Black Forest
            new[] { "BowFineWood", "KnifeCopper", "SpearBronze", "ArmorTrollLeatherChest*2", "ArmorTrollLeatherLegs*2",
                    "HelmetTrollLeather*2", "CapeTrollHide" },
            // 2 Swamp: root armor, made for archers.
            new[] { "BowHuntsman", "KnifeChitin", "SpearElderbark", "ArmorRootChest", "ArmorRootLegs", "HelmetRoot", "CapeTrollHide" },
            // 3 Mountains
            new[] { "BowDraugrFang", "KnifeSilver", "SpearWolfFang", "ArmorFenringChest", "ArmorFenringLegs", "HelmetFenring", "CapeWolf" },
            // 4 Plains: no new bow, so the draugr fang at 3 stars.
            new[] { "BowDraugrFang*3", "KnifeBlackMetal", "ArmorFenringChest*3", "ArmorFenringLegs*3", "HelmetFenring*3", "ArmorLoxChest", "ArmorLoxLegs", "HelmetLox", "CapeLox" },
            // 5 Mistlands
            new[] { "BowSpineSnap", "KnifeSkollAndHati", "SpearCarapace", "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace",
                    "CapeFeather" },
            // 6 Ashlands
            new[] { "BowAshlands", "KnifeSkollAndHati*3", "SpearSplitner", "ArmorAshlandsMediumChest", "ArmorAshlandsMediumlegs", "HelmetAshlandsMediumHood",
                    "CapeAsksvin" },
            // 7 Deep North
            new[] { "BowGold", "SpearGold", "KnifeGold", "ArmorDeepNorthMediumChest", "ArmorDeepNorthMediumlegs", "HelmetDNMediumHood",
                    "CapeDeepNorth" },
        };

        /// <summary>A mage's gear apart from the staff of their element (see <see cref="Staff"/>): robes, a knife, and from the Mistlands on the biome's other staves.</summary>
        public static readonly string[][] MageKit =
        {
            // 0 Meadows
            new[] { RockSlinger.Prefab, "KnifeFlint", MageRobeClones.Chest + "*1", MageRobeClones.Legs + "*1", MageRobeClones.Hood + "*1", "CapeDeerHide" },
            // 1 Black Forest
            new[] { "KnifeCopper", MageRobeClones.Chest + "*2", MageRobeClones.Legs + "*2", MageRobeClones.Hood + "*2", "CapeTrollHide" },
            // 2 Swamp
            new[] { "KnifeChitin", MageRobeClones.Chest + "*3", MageRobeClones.Legs + "*3", MageRobeClones.Hood + "*3", "CapeTrollHide" },
            // 3 Mountains
            new[] { "KnifeSilver", MageRobeClones.Chest + "*4", MageRobeClones.Legs + "*4", MageRobeClones.Hood + "*4", "CapeWolf" },
            // 4 Plains
            new[] { "KnifeBlackMetal", MageRobeClones.Chest + "*5", MageRobeClones.Legs + "*5", MageRobeClones.Hood + "*5", "CapeLinen" },
            // 5 Mistlands: eitr-weave.
            new[] { "StaffShield", "StaffSkeleton", "KnifeSkollAndHati", "ArmorMageChest", "ArmorMageLegs", "HelmetMage", "CapeFeather" },
            // 6 Ashlands
            new[] { "StaffLightning", "StaffGreenRoots", "StaffRedTroll", "ArmorMageChest_Ashlands", "ArmorMageLegs_Ashlands",
                    "HelmetMage_Ashlands", "CapeAsh" },
            // 7 Deep North
            new[] { "StaffThunderBlood", "StaffOrbofAhri", "StaffSpiritCaller", "ArmorDeepNorthMageChest", "ArmorDeepNorthMagelegs", "HelmetDNMage",
                    "CapeDeepNorthMage" },
        };

        /// <summary>
        /// A mage's staff for a tier, of the element they rolled for it. Before the Mistlands it's
        /// one of the armory's own staves (<see cref="StaffClones"/>), weaker than the real thing,
        /// with a star more each biome. From there on the game's own where the biome has one of
        /// that element, and the armory's, at its biome's stars, where it hasn't.
        /// </summary>
        public static string Staff(StaffElement element, int tier)
        {
            string own = element switch
            {
                StaffElement.Fire => tier == 5 ? "StaffFireball" : tier == 6 ? "StaffClusterbomb" : null,
                StaffElement.Frost => tier == 5 ? "StaffIceShards" : tier == 7 ? "StaffFrostOrbs" : null,
                _ => null,
            };
            return own ?? $"{StaffClones.Prefab(element)}*{StaffClones.QualityFor(tier)}";
        }

        public static string[] KitOf(FighterPath path, int tier)
        {
            string[][] kits = path switch
            {
                FighterPath.Archer => ArcherKit,
                FighterPath.Mage => MageKit,
                _ => WarriorKit,
            };
            return tier >= 0 && tier < kits.Length ? kits[tier] : new string[0];
        }

        /// <summary>
        /// Everything a fighter on <paramref name="path"/> gets for <paramref name="tier"/>, best
        /// first (the stands take the first). A mage's comes with a staff of an element rolled
        /// for the biome, named in <paramref name="element"/>.
        /// </summary>
        public static List<string> Kit(FighterPath path, int tier, Random rng, out StaffElement? element)
        {
            element = null;
            var items = new List<string>();
            if (path == FighterPath.Mage && tier >= 0 && tier <= MaxTier)
            {
                element = (StaffElement)rng.Next(2);
                items.Add(Staff(element.Value, tier));
            }

            items.AddRange(KitOf(path, tier));
            return items;
        }

        /// <summary>"BowDraugrFang*3" is BowDraugrFang at 3 stars; a plain name is 1.</summary>
        public static string Prefab(string entry, out int quality)
        {
            quality = 1;
            int star = entry.IndexOf('*');
            if (star < 0) return entry;
            if (!int.TryParse(entry.Substring(star + 1), out quality)) quality = 1;
            return entry.Substring(0, star);
        }

        public static string Prefab(string entry) => Prefab(entry, out _);

        /// <summary>
        /// Random extras for the players' wardrobes after a beaten wave: the biome's other armor sets,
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

        /// <summary>Blackout: one for each fighter on the table.</summary>
        public const string Torch = "Torch";

        public static int ArrowCount(FighterPath path, int supply) => path switch
        {
            FighterPath.Archer => supply,
            FighterPath.Warrior => (supply + 1) / 2,
            _ => 0,
        };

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
            new[] { "MeatPlatter", "HoneyGlazedChicken", "MisthareSupreme", "Salad", "MushroomOmelette", "FishAndBread" },
            new[] { "FierySvinstew", "MashedMeat", "PiquantPie", "RoastedCrustPie", "ScorchingMedley", "SpicyMarmalade" },
            new[] { "MooseKebab", "SealSoup", "SmokedMooseMeat", "KaleChips", "Lingondricka", "Pancakes", "OatmealLingonberryJam" },
        };

        /// <summary>
        /// Food with eitr, for the staves: every mage gets a few different ones in their wardrobe
        /// each intermission (<see cref="GauntletConfig.EitrFoodsPerPlayer"/>), on top of the food on
        /// the table. Before the Mistlands it's the lightest of the Mistlands' own: little health,
        /// plenty of eitr.
        /// </summary>
        public static readonly string[][] EitrFood =
        {
            new[] { "MagicallyStuffedShroom", "MushroomMagecap" },
            new[] { "MagicallyStuffedShroom", "MushroomMagecap" },
            new[] { "MagicallyStuffedShroom", "YggdrasilPorridge" },
            new[] { "MagicallyStuffedShroom", "YggdrasilPorridge" },
            new[] { "YggdrasilPorridge", "SeekerAspic" },
            new[] { "YggdrasilPorridge", "SeekerAspic", "MagicallyStuffedShroom" },
            new[] { "SparklingShroomshake", "MarinatedGreens", "SizzlingBerryBroth" },
            new[] { "MeatballsMashedPoteitr", "BakedPoteitr", "FishSoup", "SmokedFish", "OvenPancake", "OatmealLingonberryJam" },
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

        public static int MaxTier => WarriorKit.Length - 1;

        /// <summary>
        /// The tier's gear, every path's, for the starred copies among the spoils. Not the
        /// armory's own staves: their stars are their biome.
        /// </summary>
        public static List<string> TierGear(int tier) =>
            FighterPaths.All.SelectMany(p => KitOf(p, tier))
                .Select(e => Prefab(e))
                .Where(n => !StaffClones.IsClone(n))
                .Distinct()
                .ToList();

        /// <summary>What each path gets for a tier, for <c>arena plan</c>.</summary>
        public static string KitsText(int tier)
        {
            if (tier < 0 || tier > MaxTier) return "no new gear";
            return string.Join("\n", FighterPaths.All.Select(p =>
            {
                string staff = p == FighterPath.Mage ? "a fire or frost staff, " : "";
                return $"  {FighterPaths.Name(p)}: {staff}{string.Join(", ", KitOf(p, tier).Select(n => n == RockSlinger.Prefab ? "Rock Slinger" : n))}";
            }).ToArray());
        }

        /// <summary>Every item name the armory can hand out, to check them against the game.</summary>
        public static IEnumerable<string> AllItems()
        {
            IEnumerable<string> staves = Enumerable.Range(0, MaxTier + 1)
                .SelectMany(t => new[] { StaffElement.Fire, StaffElement.Frost }.Select(e => Staff(e, t)));
            return WarriorKit.Concat(ArcherKit).Concat(MageKit).SelectMany(kit => kit)
                .Concat(staves)
                .Select(e => Prefab(e))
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
    }
}
