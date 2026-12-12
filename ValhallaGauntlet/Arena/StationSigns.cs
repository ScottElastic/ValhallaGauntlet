using System.Collections.Generic;
using ValhallaGauntlet.Armory;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The signs in the armory over the Galdr table, workbench and forge and beside the black forge, which say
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
            1 => "FORGE: repairs and upgrades",
            2 => "BLACK FORGE: the arena shop",
            _ => "GALDR TABLE: magic gear",
        };

        /// <summary>What looking at sign <paramref name="n"/> shows.</summary>
        public static string Hover(int n)
        {
            var lines = new List<string> { Title(n) };
            switch (n)
            {
                case 0:
                    lines.Add(Small("Repairs and upgrades the gear a workbench makes: wood, leather, hide and bone."));
                    break;
                case 1:
                    lines.Add(Small("Repairs and upgrades metal gear: copper, bronze, iron and silver."));
                    break;
                case 2:
                    Shop(lines);
                    lines.Add(Small($"{ArenaProps.Key(false)} as usual repairs and upgrades black metal and the later biomes' weapons " +
                                    "and armor. Magic gear goes to the Galdr table."));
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
            lines.Add(Small($"Between waves, {ArenaProps.Key(true)} opens the shop. Pay in gold coins; what you buy lasts this run only."));
            bool companions = false;
            foreach (ForgeOffer offer in ForgeCatalog.Offers)
            {
                int price = ForgeShop.Price(offer);
                if (price <= 0) continue;
                companions |= ForgeCatalog.Companion(offer);
                if (offer == ForgeOffer.Star && !companions) continue;
                string what = offer == ForgeOffer.Ballista
                    ? $"a ballista on the arena wall ({ForgeCatalog.Mounts} mounts for the team). It never breaks or runs out of bolts."
                    : offer == ForgeOffer.Star
                    ? $"one more star for your companion with the fewest, up to {ForgeCatalog.MaxStars}. Each adds its own health again and half its damage."
                    : $"a tame {ForgeCatalog.Name(offer).ToLowerInvariant()} that fights beside you, sold from {ForgeCatalog.FirstBiome(offer)} on.";
                lines.Add(Small($"<color=orange>{ForgeCatalog.Name(offer)}</color>, {price} coins: {what}"));
            }

            if (companions)
            {
                lines.Add(Small("Companions wait in the arena and join every wave. They're yours for the run: each break " +
                                "they're back to full health, and one that was killed comes back."));
                lines.Add(Small("To make room for another, press Shift+E twice on your own companion: it leaves for good, " +
                                "with no coins back."));
                if (GauntletConfig.CompanionGrowth.Value > 0f)
                    lines.Add(Small($"Past its home biome a companion grows: {1f + GauntletConfig.CompanionGrowth.Value:0.##}x health and damage " +
                                    "for each biome after it."));
                lines.Add(Small($"Up to {GauntletConfig.PersonalCompanions.Value} each, {GauntletConfig.TeamCompanions.Value} for the team."));
            }
            else
            {
                lines.Add(Small("Nothing is for sale in this game's config."));
            }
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
            if (from.Count > 0) lines.Add(Small($"Coins come from {string.Join(" and ", from.ToArray())}."));
        }

        private static string Small(string text) => $"<size=14>{text}</size>";
    }
}
