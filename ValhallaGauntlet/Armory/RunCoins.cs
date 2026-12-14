using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Run;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet.Armory
{
    /// <summary>
    /// Coins, the run's currency: the game's own gold coins. The host pays them for catching the
    /// Golden Fuling and for beating a curse challenge, straight into every player's inventory
    /// (a player who's dead gets theirs when they're back). During a run, upgrading gear at the
    /// armory's stations costs coins instead of materials: <c>UpgradeCoins</c> for 2 stars,
    /// twice that for 3, three times for 4. Coins keep until spent, so they can be saved for a
    /// later biome's better gear, and go with the rest of the run's things when it ends.
    /// </summary>
    internal static class RunCoins
    {
        /// <summary>The host pays a player coins: how many, and what for.</summary>
        public const string CoinsRpc = "ValhallaGauntlet_Coins";

        private const string LossRpc = "ValhallaGauntlet_TrialLoss";
        public const string CoinPrefab = "Coins";

        /// <summary>Coins paid while this player was dead, given when they're back.</summary>
        private static int owed;

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<int, bool>(LossRpc, (sender, run, raid) =>
            {
                if (RunSnapshot.FromHost(sender)) Lose(run, raid);
            });
            ZRoutedRpc.instance.Register<int, string>(CoinsRpc, (sender, amount, why) =>
            {
                if (RunSnapshot.FromHost(sender)) Receive(amount, why);
            });
        }

        internal static void Forfeit(GauntletPlayer player, int run, bool raid)
        {
            if (player.IsLocal) Lose(run, raid);
            else ZRoutedRpc.instance?.InvokeRoutedRPC(player.PeerId, LossRpc, run, raid);
        }

        private static void Lose(int run, bool raid)
        {
            if (run == 0 || RunSnapshot.ActiveRun != run || !RunSnapshot.GearPutAside) return;
            int limit = raid ? int.MaxValue : SecretTrial.CoinLoss;
            int held = System.Math.Min(limit, owed);
            owed -= held;
            if (Player.m_localPlayer) Take(Player.m_localPlayer.GetInventory(), limit - held);
        }

        private static void Take(Inventory inventory, int limit)
        {
            var coin = ArmoryStock.MakeItem(CoinPrefab, 1);
            if (coin == null || inventory == null) return;
            int count = System.Math.Min(limit, inventory.CountItems(coin.m_shared.m_name));
            if (count > 0) inventory.RemoveItem(coin.m_shared.m_name, count);
        }

        // The arena lockers are emptied on entry. Other containers need this run's tombstone tag.
        internal static void ClearStashes(ArenaSite site, int run)
        {
            foreach (var view in ArenaBuilder.Within(site.Center, site.Radius))
            {
                bool ours = view.GetZDO().GetInt(RunSnapshot.RunItemKey) == run;
                if (ours && view.TryGetComponent(out ItemDrop drop) && Utils.GetPrefabName(drop.gameObject) == CoinPrefab)
                {
                    if (!view.IsOwner()) view.ClaimOwnership();
                    ZNetScene.instance.Destroy(view.gameObject);
                    continue;
                }
                if (!(ours && view.GetComponent<TombStone>()) && !ArenaPieces.IsArena(view)) continue;
                Container stash = view.GetComponentInChildren<Container>();
                if (!stash || !stash.m_nview || !stash.m_nview.IsValid()) continue;
                if (!stash.m_nview.IsOwner()) stash.m_nview.ClaimOwnership();
                Take(stash.GetInventory(), int.MaxValue);
            }
        }

        /// <summary>"1 coin", "15 coins".</summary>
        public static string Text(int count) => count == 1 ? "1 coin" : $"{count} coins";

        /// <summary>On the host: pays a player <paramref name="amount"/> coins, on their own game. <paramref name="why"/> ends the message: " for the Golden Fuling".</summary>
        public static void Give(GauntletPlayer player, int amount, string why)
        {
            if (amount <= 0) return;
            if (player.IsLocal) Receive(amount, why);
            else ZRoutedRpc.instance?.InvokeRoutedRPC(player.PeerId, CoinsRpc, amount, why ?? "");
        }

        /// <summary>A new run: nothing owed from an old one.</summary>
        public static void Reset() => owed = 0;

        private static void Receive(int amount, string why)
        {
            if (amount <= 0 || RunSnapshot.ActiveRun == 0) return;
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead())
            {
                owed += amount;
                return;
            }

            Add(player, amount, why);
        }

        /// <summary>Back from the dead in a run: the coins paid meanwhile.</summary>
        public static void OnSpawned(Player player)
        {
            if (owed <= 0 || RunSnapshot.ActiveRun == 0) return;
            int amount = owed;
            owed = 0;
            Add(player, amount, " while you were down");
        }

        private static void Add(Player player, int amount, string why)
        {
            ItemDrop.ItemData coins = ArmoryStock.MakeItem(CoinPrefab, amount);
            if (coins == null) return;
            coins.m_stack = amount; // more than a stack's worth still lands as one pile
            if (!player.GetInventory().AddItem(coins))
            {
                ItemDrop.DropItem(coins, amount, player.transform.position + player.transform.forward + Vector3.up, Quaternion.identity);
            }

            string spend = UpgradesOn ? " Spend them on upgrades at the armory's stations." : "";
            player.Message(MessageHud.MessageType.Center, $"+{Text(amount)}{why}!{spend}");
        }

        // ---- Upgrades for coins, on every player's game

        private static bool UpgradesOn => GauntletConfig.UpgradeCoins.Value > 0;

        /// <summary>Coins price upgrades: in a run that put the player's own things aside, so all they carry is the run's.</summary>
        private static bool Pricing => UpgradesOn && RunSnapshot.ActiveRun != 0 && RunSnapshot.GearPutAside;

        /// <summary>An upgrade recipe whose materials are coins for now, and what they were.</summary>
        private sealed class Swap
        {
            public Recipe Recipe;
            public Piece.Requirement[] Original;
        }

        private static readonly HashSet<Recipe> swapped = new HashSet<Recipe>();

        /// <summary>
        /// While the game works out (or takes) an upgrade's cost, its recipe asks for coins
        /// instead of its materials: <c>UpgradeCoins</c> for each star the item has. Null when
        /// it's not an upgrade, or coins don't price it.
        /// </summary>
        private static Swap Begin(Recipe recipe, ItemDrop.ItemData upgrade)
        {
            if (!Pricing || !recipe || upgrade == null || swapped.Contains(recipe)) return null;
            GameObject prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(CoinPrefab) : null;
            ItemDrop coin = prefab ? prefab.GetComponent<ItemDrop>() : null;
            if (!coin) return null;

            var swap = new Swap { Recipe = recipe, Original = recipe.m_resources };
            recipe.m_resources = new[]
            {
                // The game asks for (stars - 1) x m_amountPerLevel when upgrading to that many stars.
                new Piece.Requirement { m_resItem = coin, m_amount = 0, m_amountPerLevel = GauntletConfig.UpgradeCoins.Value, m_recover = false },
            };
            swapped.Add(recipe);
            return swap;
        }

        private static void End(Swap swap)
        {
            if (swap == null) return;
            swap.Recipe.m_resources = swap.Original;
            swapped.Remove(swap.Recipe);
        }

        /// <summary>The upgrade shown in the crafting panel: its cost, and whether you can pay it.</summary>
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateRecipe))]
        private static class PriceShown
        {
            private static void Prefix(InventoryGui __instance, out Swap __state) =>
                __state = Begin(__instance.m_selectedRecipe.Recipe, __instance.m_selectedRecipe.ItemData);

            private static void Finalizer(Swap __state) => End(__state);
        }

        /// <summary>The upgrade being made: the coins are taken.</summary>
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
        private static class PricePaid
        {
            private static void Prefix(InventoryGui __instance, out Swap __state) =>
                __state = Begin(__instance.m_craftRecipe, __instance.m_craftUpgradeItem);

            private static void Finalizer(Swap __state) => End(__state);
        }

        /// <summary>
        /// Whether the player can pay for an upgrade (to 2 stars or more), wherever the game asks:
        /// the upgrade list's colours as well as the panel. Found by its first parameter, a
        /// recipe, so a game update that adds an overload can't break the patch; skipped if it's gone.
        /// </summary>
        [HarmonyPatch]
        private static class CanAfford
        {
            private static MethodBase Target() => AccessTools.GetDeclaredMethods(typeof(Player)).FirstOrDefault(m =>
                m.Name == nameof(Player.HaveRequirements) && m.ReturnType == typeof(bool) && m.GetParameters().Length >= 3 &&
                m.GetParameters()[0].ParameterType == typeof(Recipe) && m.GetParameters()[2].ParameterType == typeof(int));

            private static bool Prepare() => Target() != null;

            private static MethodBase TargetMethod() => Target();

            private static bool Prefix(Player __instance, Recipe __0, int __2, ref bool __result)
            {
                if (!Pricing || __2 <= 1 || !__0 || __instance != Player.m_localPlayer) return true;
                GameObject prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(CoinPrefab) : null;
                ItemDrop coin = prefab ? prefab.GetComponent<ItemDrop>() : null;
                if (!coin) return true;
                int cost = (__2 - 1) * GauntletConfig.UpgradeCoins.Value;
                __result = __instance.GetInventory().CountItems(coin.m_itemData.m_shared.m_name) >= cost;
                return false;
            }
        }

        /// <summary>
        /// The upgrade tab lists the run's gear even if this character has never learned how to
        /// make it: its recipe counts as known while the tab is open in a run, at the station it
        /// needs. So do the upgrade-only recipes of the arena's own staves and robes (<see cref="ArenaRecipes"/>).
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.GetAvailableRecipes))]
        private static class RunRecipes
        {
            private static void Postfix(Player __instance, ref List<Recipe> __0)
            {
                if (!Pricing || __instance != Player.m_localPlayer || __0 == null || !ObjectDB.instance) return;
                if (!InventoryGui.instance || !InventoryGui.instance.InUpradeTab()) return;
                foreach (ItemDrop.ItemData item in __instance.GetInventory().GetAllItems())
                {
                    if (item.m_quality >= item.m_shared.m_maxQuality) continue;
                    Recipe recipe = ObjectDB.instance.GetRecipe(item);
                    if (!recipe || !(recipe.m_enabled || ArenaRecipes.Is(recipe)) || __0.Contains(recipe)) continue;
                    if (!__instance.RequiredCraftingStation(recipe, 1, false)) continue;
                    __0.Add(recipe);
                }
            }
        }
    }
}
