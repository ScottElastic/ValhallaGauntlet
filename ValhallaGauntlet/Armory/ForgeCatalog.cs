using System;

namespace ValhallaGauntlet.Armory
{
    /// <summary>What the black forge sells. A star isn't a companion: it's one more star for one you have.</summary>
    internal enum ForgeOffer { Ballista, Wolf, Asksvin, Moose, Star, BallistaUpgrade }

    internal static class ForgeCatalog
    {
        public const int Mounts = 4;
        public const int TeamCompanions = 12;
        public const int PersonalCompanions = 3;

        /// <summary>The most stars a companion can have, as in the game (see <see cref="Description"/>).</summary>
        public const int MaxStars = 2;

        public static readonly ForgeOffer[] Offers = { ForgeOffer.Ballista, ForgeOffer.Wolf, ForgeOffer.Asksvin, ForgeOffer.Moose, ForgeOffer.Star, ForgeOffer.BallistaUpgrade };
        public static bool Valid(ForgeOffer offer) => offer >= ForgeOffer.Ballista && offer <= ForgeOffer.BallistaUpgrade;
        public static bool Companion(ForgeOffer offer) => Valid(offer) && offer != ForgeOffer.Ballista && !Upgrade(offer);

        /// <summary>An upgrade uses no additional mount or companion slot.</summary>
        public static bool Upgrade(ForgeOffer offer) => offer is ForgeOffer.Star or ForgeOffer.BallistaUpgrade;

        public const int MaxBallistaUpgrades = 2;
        public static int BoltDamage(int wave, int upgrades)
        {
            int damage = 25 + 7 * (Math.Min(36, Math.Max(1, wave)) - 1);
            return damage * (4 + Math.Min(MaxBallistaUpgrades, Math.Max(0, upgrades))) / 4;
        }
        public static string Name(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Ballista => "Ballista", ForgeOffer.Wolf => "Wolf",
            ForgeOffer.Asksvin => "Asksvin", ForgeOffer.Moose => "Moose", ForgeOffer.Star => "Companion star",
            ForgeOffer.BallistaUpgrade => "Tempered bolts", _ => "Unknown"
        };
        public static string Prefab(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Ballista => "piece_turret", ForgeOffer.Wolf => "Wolf",
            ForgeOffer.Asksvin => "Asksvin", ForgeOffer.Moose => "Moose", _ => ""
        };
        public static int DefaultPrice(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Ballista => 30, ForgeOffer.Wolf => 15, ForgeOffer.Asksvin => 25, ForgeOffer.Moose => 40,
            ForgeOffer.Star => 10, ForgeOffer.BallistaUpgrade => 20, _ => 0
        };
        public static string Description(ForgeOffer offer) => offer switch
        {
            ForgeOffer.BallistaUpgrade => "All current and future ballistas gain 25% of base damage per rank. Two team ranks.",
            ForgeOffer.Ballista => "Unbreakable wall defense. Unlimited ammo for this run.",
            ForgeOffer.Star => $"One more star for your companion with the fewest, up to {MaxStars}: each adds its own health again and half its damage.",
            _ => $"Tamed ally, sold from {FirstBiome(offer)} on. Joins each wave, comes back each break if killed, grows stronger past {HomeBiome(offer)}.",
        };

        /// <summary>
        /// The biome an animal comes from, where it has its own strength: wolves the Mountains,
        /// asksvin the Ashlands, moose the Deep North.
        /// </summary>
        public static int HomeTier(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Wolf => 3, ForgeOffer.Asksvin => 6, ForgeOffer.Moose => 7, _ => 0
        };

        /// <summary>
        /// The first biome an offer is sold in: two before an animal's home, where it's a strong
        /// ally rather than one that outclasses everything there. Ballistas are always sold.
        /// </summary>
        public static int FirstTier(ForgeOffer offer) => Companion(offer) ? Math.Max(0, HomeTier(offer) - 2) : 0;

        public static bool OnSale(ForgeOffer offer, int tier) => tier >= FirstTier(offer);

        /// <summary>
        /// How many times its own health and damage a companion has in biome <paramref name="tier"/>:
        /// 1 up to its home, then <c>1 + growth</c> more for each biome past it, compounding.
        /// </summary>
        public static float Strength(ForgeOffer offer, int tier, float growth) => !Companion(offer) ? 1f :
            (float)Math.Pow(1f + Math.Max(0f, growth), Math.Max(0, tier - HomeTier(offer)));

        /// <summary>The companion a prefab is, if it's one of the forge's animals.</summary>
        public static ForgeOffer? OfferFor(string prefab)
        {
            foreach (ForgeOffer offer in Offers)
                if (Companion(offer) && Prefab(offer) == prefab) return offer;
            return null;
        }

        public static string FirstBiome(ForgeOffer offer) => Biome(FirstTier(offer));
        public static string HomeBiome(ForgeOffer offer) => Biome(HomeTier(offer));

        private static string Biome(int tier) => tier switch
        {
            0 => "the Meadows", 1 => "the Black Forest", 2 => "the Swamp", 3 => "the Mountains",
            4 => "the Plains", 5 => "the Mistlands", 6 => "the Ashlands", _ => "the Deep North",
        };
    }
}
