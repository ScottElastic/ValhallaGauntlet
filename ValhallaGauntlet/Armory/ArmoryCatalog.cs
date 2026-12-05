using System;
using System.Collections.Generic;
using System.Linq;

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
        /// wave with the default 3 waves per tier. Everyone gets the same gear on their own station.
        /// </summary>
        public static readonly string[][][] Gear =
        {
            // 0 Meadows: a club, then a cape and shield, then troll armor, an axe and a bow.
            new[]
            {
                new[] { "Club" },
                new[] { "CapeTrollHide", "ShieldWood" },
                new[] { "ArmorTrollLeatherChest", "ArmorTrollLeatherLegs", "HelmetTrollLeather", "AxeStone", "Bow" },
            },
            // 1 Black Forest
            new[]
            {
                new[] { "SpearFlint", "BowFineWood" },
                new[] { "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "SwordBronze" },
                new[] { "MaceBronze", "AtgeirBronze", "ShieldBronzeBuckler" },
            },
            // 2 Swamp
            new[]
            {
                new[] { "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "SwordIron" },
                new[] { "MaceIron", "BowHuntsman", "ShieldBanded" },
                new[] { "SledgeIron", "AtgeirIron", "AxeIron" },
            },
            // 3 Mountains
            new[]
            {
                new[] { "ArmorWolfChest", "ArmorWolfLegs", "HelmetDrake", "CapeWolf" },
                new[] { "SwordSilver", "BowDraugrFang", "ShieldSilver" },
                new[] { "SpearWolfFang", "MaceSilver", "BattleaxeCrystal" },
            },
            // 4 Plains
            new[]
            {
                new[] { "ArmorPaddedCuirass", "ArmorPaddedGreaves", "HelmetPadded", "CapeLinen" },
                new[] { "SwordBlackmetal", "ShieldBlackmetal", "AxeBlackMetal" },
                new[] { "AtgeirBlackmetal", "MaceNeedle", "CapeLox" },
            },
            // 5 Mistlands
            new[]
            {
                new[] { "ArmorCarapaceChest", "ArmorCarapaceLegs", "HelmetCarapace", "CapeFeather" },
                new[] { "SwordMistwalker", "BowSpineSnap", "ShieldCarapace" },
                new[] { "THSwordKrom", "SpearCarapace", "AxeJotunBane" },
            },
            // 6 Ashlands
            new[]
            {
                new[] { "ArmorFlametalChest", "ArmorFlametalLegs", "HelmetFlametal", "CapeAsh" },
                new[] { "SwordNiedhogg", "BowAshlands", "ShieldFlametal" },
                new[] { "THSwordSlayer", "MaceEldner", "AxeBerzerkr" },
            },
            // 7 Deep North: not yet. Its waves bring food and meads only.
            new string[0][],
        };

        /// <summary>Arrows for the tier, handed out every wave once a bow has been.</summary>
        public static readonly string[] Arrows =
        {
            "ArrowWood", "ArrowFlint", "ArrowIron", "ArrowSilver", "ArrowNeedle", "ArrowCarapace", "ArrowCharred", "ArrowCharred",
        };

        /// <summary>Food per tier. Each player gets a few different ones, from lower tiers if a tier runs short.</summary>
        public static readonly string[][] Food =
        {
            new[] { "Raspberry", "Honey", "CookedMeat", "NeckTailGrilled", "Mushroom" },
            new[] { "Blueberries", "CookedDeerMeat", "QueensJam", "CarrotSoup", "DeerStew" },
            new[] { "Sausages", "TurnipStew", "BlackSoup", "ShocklateSmoothie" },
            new[] { "OnionSoup", "WolfMeatSkewer", "Eyescream", "WolfJerky", "SerpentStew" },
            new[] { "LoxPie", "FishWraps", "BloodPudding", "Bread" },
            new[] { "MeatPlatter", "HoneyGlazedChicken", "MisthareSupreme", "Salad", "MushroomOmelette" },
            new[] { "ScorchingMedley", "SizzlingBerryBroth", "SpicyMarmalade", "MarinatedGreens", "PiquantPie", "RoastedCrustPie" },
            new[] { "ScorchingMedley", "SizzlingBerryBroth", "SpicyMarmalade", "MarinatedGreens", "PiquantPie", "RoastedCrustPie" },
        };

        /// <summary>One per player every intermission.</summary>
        public static string HealthMead(int tier) =>
            tier <= 2 ? "MeadHealthMinor" : tier <= 5 ? "MeadHealthMedium" : "MeadHealthMajor";

        /// <summary>Meads that can turn up as a bonus, from the tier they become useful.</summary>
        public static readonly (string Prefab, int Tier)[] ExtraMeads =
        {
            ("MeadStaminaMinor", 0),
            ("MeadTasty", 0),
            ("MeadPoisonResist", 2),
            ("MeadFrostResist", 3),
            ("MeadStaminaMedium", 4),
            ("BarleyWine", 4),
        };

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

        /// <summary>Every item name the armory can hand out, to check them against the game.</summary>
        public static IEnumerable<string> AllItems()
        {
            return Gear.SelectMany(tier => tier.SelectMany(step => step))
                .Concat(Arrows)
                .Concat(Food.SelectMany(f => f))
                .Concat(new[] { HealthMead(0), HealthMead(3), HealthMead(6) })
                .Concat(ExtraMeads.Select(m => m.Prefab))
                .Distinct();
        }

        private static int CeilDiv(int a, int b) => (a + b - 1) / b;
    }
}
