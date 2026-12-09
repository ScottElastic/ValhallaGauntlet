using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// A fifth inventory row for the run (<c>6 - Fighters / FifthInventoryRow</c>): the player's
    /// inventory grows a row when the run puts their own gear aside, and goes back to the usual
    /// four when it's given back. The inventory screen grows with it, a tombstone holds all five
    /// rows, and a chest's panel moves down out of the way.
    /// </summary>
    internal static class InventoryRows
    {
        public const int Usual = 4;
        public const int InRun = 5;

        /// <summary>A row more, for the run. Only with the player's own things put aside, so nothing of theirs can end up in it.</summary>
        public static void Widen(Player player)
        {
            if (!player || !GauntletConfig.FifthRow.Value) return;
            Inventory inventory = player.GetInventory();
            if (inventory == null || inventory.m_height >= InRun) return;
            inventory.m_height = InRun;
            inventory.Changed();
        }

        /// <summary>
        /// Back to four rows. Anything still in the fifth moves up into a free slot, or is dropped
        /// at the player's feet if there's none.
        /// </summary>
        public static void Narrow(Player player)
        {
            if (!player) return;
            Inventory inventory = player.GetInventory();
            if (inventory == null || inventory.m_height <= Usual) return;
            inventory.m_height = Usual;
            foreach (ItemDrop.ItemData item in inventory.GetAllItems().Where(i => i.m_gridPos.y >= Usual).ToList())
            {
                Vector2i free = inventory.FindEmptySlot(true);
                if (free.x >= 0 && free.y >= 0) item.m_gridPos = free;
                else player.DropItem(inventory, item, item.m_stack);
            }

            inventory.Changed();
        }

        /// <summary>A tombstone takes the inventory as it is, five rows and all.</summary>
        [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveInventoryToGrave))]
        private static class GraveRows
        {
            private static void Prefix(Inventory __instance, Inventory __0)
            {
                if (__0 != null && __instance.m_height < __0.m_height) __instance.m_height = __0.m_height;
            }
        }

        /// <summary>And keeps them when it loads again later.</summary>
        [HarmonyPatch(typeof(Container), "Awake")]
        private static class TombstoneRows
        {
            private static void Prefix(Container __instance)
            {
                if (__instance.m_height < InRun && __instance.GetComponent<TombStone>()) __instance.m_height = InRun;
            }
        }

        /// <summary>
        /// The inventory screen: the player's panel reaches down a row further, and the chest and
        /// crafting panels below it move down by as much.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGui), "Update")]
        private static class TallerPanel
        {
            /// <summary>How far down the panel has been stretched; a new inventory screen (a new world) starts at none.</summary>
            internal static float applied;

            private static void Postfix(InventoryGui __instance)
            {
                if (!__instance.m_player || !__instance.m_playerGrid) return;
                Player player = Player.m_localPlayer;
                Inventory inventory = player ? player.GetInventory() : null;
                int rows = inventory != null ? inventory.GetHeight() : Usual;
                float extra = Mathf.Max(0, rows - Usual) * __instance.m_playerGrid.m_elementSpace;
                if (Mathf.Abs(extra - applied) < 0.5f) return;

                float delta = extra - applied;
                applied = extra;
                RectTransform panel = __instance.m_player;
                panel.offsetMin = new Vector2(panel.offsetMin.x, panel.offsetMin.y - delta);
                if (__instance.m_container) __instance.m_container.anchoredPosition -= new Vector2(0f, delta);
                if (__instance.m_crafting) __instance.m_crafting.anchoredPosition -= new Vector2(0f, delta);
            }
        }

        [HarmonyPatch(typeof(InventoryGui), "Awake")]
        private static class FreshPanel
        {
            private static void Postfix() => TallerPanel.applied = 0f;
        }
    }
}
