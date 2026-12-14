using System.Collections.Generic;
using ValhallaGauntlet.Armory;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The signs in the armory over the Galdr table, workbench and both forges, which say
    /// what each is for in a run. Like the curse signs (<see cref="ArenaSigns"/>), a board shows its
    /// title and looking at it shows the rest, from the config, so the prices are always right.
    /// </summary>
    internal static class StationSigns
    {
        public const int Count = 4;

        /// <summary>What sign <paramref name="n"/>'s board says.</summary>
        public static string Title(int n) => n switch
        {
            0 => "WORKBENCH: repairs and upgrades",
            1 => "FORGE\nRepair & upgrade\nmetal gear",
            2 => "BLACK FORGE\nBuy & upgrade\ncompanions",
            _ => "GALDR TABLE: magic gear",
        };

        /// <summary>What looking at sign <paramref name="n"/> shows.</summary>
        public static string Hover(int n)
        {
            var lines = new List<string> { Title(n).Split('\n')[0] };
            switch (n)
            {
                case 0:
                    lines.Add(Small("Repairs and upgrades the gear a workbench makes: wood, leather, hide and bone."));
                    break;
                case 1:
                    lines.Add(Small($"{ArenaProps.Key(false)} Repair and upgrade copper, bronze, iron and silver gear at the forge."));
                    break;
                case 2:
                    lines.Add(Small($"{ArenaProps.Key(false)} Repair and upgrade black metal and later gear. Take magic gear to the Galdr table."));
                    Shop(lines);
                    break;
                default:
                    lines.Add(Small("Repairs and upgrades staves and eitr-weave: the arena's own staves and apprentice robes, " +
                                    "and the Mistlands' and later biomes' magic gear."));
                    string ahead = ArenaRecipes.StarsAhead == 1 ? "one star" : $"{ArenaRecipes.StarsAhead} stars";
                    lines.Add(Small($"The arena's own staves and robes come a star higher each biome; upgrades take them up to {ahead} " +
                                    "past the biome's."));
                    break;
            }

            Upgrades(lines);
            return ArenaProps.Localize(string.Join("\n", lines.ToArray()));
        }

        /// <summary>The black forge's shop: what's on offer, at the config's prices.</summary>
        private static void Shop(List<string> lines)
        {
            if (!GauntletConfig.PutGearAside.Value)
            {
                lines.Add(Small("The shop requires the host to enable gear protection."));
                return;
            }
            if (!AddOffers(lines, ForgeShop.Price, ArenaProps.Key(true))) return;
            lines.Add(Small($"Companion limits · {GauntletConfig.PersonalCompanions.Value} per player · {GauntletConfig.TeamCompanions.Value} per team"));
            if (GauntletConfig.CompanionGrowth.Value > 0f)
                lines.Add(Small($"Each biome past a companion's home multiplies its health and damage by {1f + GauntletConfig.CompanionGrowth.Value:0.##}."));
        }

        /// <summary>List enabled offers and report whether any companions are for sale.</summary>
        internal static bool AddOffers(List<string> lines, System.Func<ForgeOffer, int> priceOf, string shopKey)
        {
            int start = lines.Count;
            bool companions = false, ballistas = priceOf(ForgeOffer.Ballista) > 0;
            foreach (ForgeOffer offer in ForgeCatalog.Offers)
            {
                int price = priceOf(offer);
                if (price <= 0) continue;
                companions |= ForgeCatalog.Companion(offer);
                if (offer == ForgeOffer.Star && !companions) continue;
                if (offer == ForgeOffer.BallistaUpgrade && !ballistas) continue;
                string what = offer switch
                {
                    ForgeOffer.Ballista => $"Unlimited bolts. {ForgeCatalog.Mounts} shared mounts.",
                    ForgeOffer.BallistaUpgrade => ForgeCatalog.Description(offer),
                    ForgeOffer.Star => $"Upgrade your companion with the fewest stars, up to {ForgeCatalog.MaxStars}. Each adds 100% base health and 50% base damage.",
                    _ => $"Available from {ForgeCatalog.FirstBiome(offer)} onward."
                };
                lines.Add(Small($"<color=orange>{ForgeCatalog.Name(offer)}</color> · {price} coins · {what}"));
            }

            if (lines.Count == start)
            {
                lines.Add(Small("Nothing is for sale in this game's config."));
                return false;
            }
            lines.Insert(start, Small($"{shopKey} Open the shop at the black forge between waves. Purchases last this run only."));
            if (companions) lines.Add(Small($"Companions return at full health each break. Use {shopKey} twice on one to release it without a refund."));
            return companions;
        }

        /// <summary>What an upgrade costs in a run, and where the coins come from.</summary>
        private static void Upgrades(List<string> lines)
        {
            lines.Add(Small("Repairs are free, with no roof, fire or extensions needed, and in a run every star is in reach. " +
                            "Gear is repaired and upgraded at the station that makes it."));
            int coins = GauntletConfig.UpgradeCoins.Value;
            if (coins <= 0)
            {
                lines.Add(Small("Upgrades cost the usual materials in this game's config."));
                return;
            }

            lines.Add(Small($"In a run, an upgrade costs gold coins, not materials: {coins} for 2 stars, {coins * 2} for 3, " +
                            $"{coins * 3} for 4, even for gear you've never learned to make."));
            var from = new List<string>();
            if (GauntletConfig.FulingCoins.Value > 0) from.Add($"the Golden Fuling ({GauntletConfig.FulingCoins.Value} each)");
            if (GauntletConfig.ChallengeCoins.Value > 0) from.Add($"beaten curse challenges ({GauntletConfig.ChallengeCoins.Value} each)");
            if (GauntletConfig.PutGearAside.Value) from.Add("secret portals");
            if (from.Count > 0) lines.Add(Small($"Earn coins from {string.Join(", ", from.ToArray())}."));
        }

        private static string Small(string text) => $"<size=14>{text}</size>";
    }
}
