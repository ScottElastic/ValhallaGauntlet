using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Armory
{
    /// <summary>
    /// The arena's own staves and apprentice robes (<see cref="StaffClones"/>, <see cref="MageRobeClones"/>)
    /// are upgraded at the Galdr table, like the game's own magic gear. Their recipes are upgrade-only
    /// and switched off, so nobody learns them or makes one from nothing; in a run the Upgrade tab
    /// lists them anyway (<see cref="RunCoins"/>). Each of their stars is worth about a biome, and the
    /// armory already hands them out a star higher each biome, so an upgrade takes one at most
    /// <see cref="StarsAhead"/> star past what the armory hands out for the run's biome.
    /// </summary>
    internal static class ArenaRecipes
    {
        public const string Station = "piece_magetable";

        /// <summary>How many stars past the run's biome the arena's own magic gear can be upgraded.</summary>
        public const int StarsAhead = 1;

        /// <summary>An upgrade's price per star when coins don't set it: the default <c>UpgradeCoins</c>.</summary>
        private const int CoinsPerStar = 5;

        private static readonly HashSet<string> items = new HashSet<string>();

        /// <summary>Gives one of the arena's own items its upgrade-only recipe, when its prefab is made.</summary>
        public static void Add(GameObject prefab)
        {
            ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            GameObject table = PrefabManager.Instance.GetPrefab(Station);
            CraftingStation station = table ? table.GetComponent<CraftingStation>() : null;
            GameObject coins = PrefabManager.Instance.GetPrefab(RunCoins.CoinPrefab);
            ItemDrop coin = coins ? coins.GetComponent<ItemDrop>() : null;
            if (!drop || !station || !coin)
            {
                Jotunn.Logger.LogWarning($"No upgrade recipe for {(prefab ? prefab.name : "an arena item")}: it can't be upgraded.");
                return;
            }

            Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
            recipe.name = "Recipe_" + prefab.name;
            recipe.m_item = drop;
            recipe.m_amount = 1;
            recipe.m_enabled = false;           // never learned, never on the crafting list
            recipe.m_noCraftOnlyUpgrade = true; // and never made, if it were
            recipe.m_craftingStation = station;
            recipe.m_minStationLevel = 1;
            recipe.m_resources = new[]
            {
                new Piece.Requirement { m_resItem = coin, m_amount = 0, m_amountPerLevel = CoinsPerStar, m_recover = false },
            };
            ItemManager.Instance.AddRecipe(new CustomRecipe(recipe, false, false));
            items.Add(prefab.name);
        }

        /// <summary>Whether <paramref name="recipe"/> is one of these.</summary>
        public static bool Is(Recipe recipe) => recipe && recipe.m_item && items.Contains(recipe.m_item.name);

        /// <summary>The most stars <paramref name="item"/> can be upgraded to now: the run's biome hands them out at tier + 1.</summary>
        public static int MaxStars(ItemDrop.ItemData item) =>
            Mathf.Min(item.m_shared.m_maxQuality, ForgeCompanions.RunTier() + 1 + StarsAhead);

        /// <summary>The Upgrade tab leaves out the arena's own gear that's already as far ahead as it can go.</summary>
        [HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
        private static class NotTooFarAhead
        {
            // By position: the player, the recipe, the item to upgrade (null when crafting), whether it can be made.
            private static bool Prefix(InventoryGui __instance, Recipe __1, ItemDrop.ItemData __2) =>
                __2 == null || !Is(__1) || !__instance.InUpradeTab() || __2.m_quality < MaxStars(__2);
        }
    }
}
