using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// Marks the arena's pieces in their saved data and keeps them intact: no damage, no wear,
    /// no hammer removal, and fires that never run out or go out. The mark travels with the piece's ZDO,
    /// so it holds after a restart and on every player's game.
    /// </summary>
    internal static class ArenaPieces
    {
        /// <summary>Set (to 1) on every arena piece.</summary>
        public static readonly int ArenaKey = "ValhallaGauntlet.Arena".GetStableHashCode();

        /// <summary>A station's stand or the table, see <see cref="ArenaLayout"/>.</summary>
        public static readonly int RoleKey = "ValhallaGauntlet.Role".GetStableHashCode();

        // The build settings, stored on the table so the arena can be found and recomputed.
        public static readonly int CenterKey = "ValhallaGauntlet.Center".GetStableHashCode();
        public static readonly int YawKey = "ValhallaGauntlet.Yaw".GetStableHashCode();
        public static readonly int SegmentsKey = "ValhallaGauntlet.Segments".GetStableHashCode();
        public static readonly int RowsKey = "ValhallaGauntlet.Rows".GetStableHashCode();
        public static readonly int StationsKey = "ValhallaGauntlet.Stations".GetStableHashCode();

        /// <summary>Set (to 1) on the far end of the armory's portal (see <see cref="ArenaPortal"/>): kept intact too, but not part of the arena.</summary>
        public static readonly int OuterPortalKey = "ValhallaGauntlet.OuterPortal".GetStableHashCode();

        /// <summary>
        /// The tag the armory's portal and its far end share, which is how the game pairs portals.
        /// Nobody can change it on either.
        /// </summary>
        public const string PortalTag = "Valhalla Gauntlet";

        /// <summary>The spoils wardrobe holds at least this much, whatever it's built from.</summary>
        private const int SpoilsWidth = 8;
        private const int SpoilsHeight = 4;

        public static bool IsArena(ZNetView nview)
        {
            if (!nview) return false;
            ZDO zdo = nview.GetZDO();
            return zdo != null && zdo.GetInt(ArenaKey) == 1;
        }

        /// <summary>The portal at the far end of the armory's: not part of the arena (rebuilds and clears leave it be).</summary>
        public static bool IsOuterPortal(ZNetView nview)
        {
            if (!nview) return false;
            ZDO zdo = nview.GetZDO();
            return zdo != null && zdo.GetInt(OuterPortalKey) == 1;
        }

        /// <summary>What can't be hurt or taken down: the arena, and the far end of its portal.</summary>
        public static bool IsProtected(ZNetView nview) => IsArena(nview) || IsOuterPortal(nview);

        /// <summary>Marks a piece this game has just created and owns.</summary>
        public static void Tag(GameObject piece, string role)
        {
            ZDO zdo = piece.GetComponent<ZNetView>().GetZDO();
            zdo.Set(ArenaKey, 1);
            if (!string.IsNullOrEmpty(role)) zdo.Set(RoleKey, role);
            if (role == ArenaLayout.RolePortal) SetPortalTag(zdo);
            Harden(piece);
            if (role == ArenaLayout.RoleTable) KnownArenas.Register(piece.GetComponent<ZNetView>());
        }

        /// <summary>Gives a portal the gauntlet's tag; the host pairs it with the other one that has it.</summary>
        public static void SetPortalTag(ZDO zdo)
        {
            zdo.Set(ZDOVars.s_tag, PortalTag);
            zdo.Set(ZDOVars.s_tagauthor, "");
            if (ZNet.instance && ZNet.instance.IsServer()) ZDOMan.instance.SetDirtyPortals();
        }

        /// <summary>Per-instance settings that aren't saved, so they're reapplied whenever a piece loads.</summary>
        public static void Harden(GameObject piece)
        {
            Piece p = piece.GetComponent<Piece>();
            if (p) p.m_canBeRemoved = false;

            WearNTear wear = piece.GetComponent<WearNTear>();
            if (wear)
            {
                wear.m_noRoofWear = false;
                wear.m_noSupportWear = false;
            }

            ZNetView nview = piece.GetComponent<ZNetView>();
            foreach (Fireplace fire in piece.GetComponentsInChildren<Fireplace>())
            {
                fire.m_infiniteFuel = true;
                if (nview && nview.IsOwner() && nview.GetZDO().GetFloat(ZDOVars.s_fuel) < fire.m_maxFuel)
                {
                    nview.GetZDO().Set(ZDOVars.s_fuel, fire.m_maxFuel);
                }
            }

            // The armory has no roof, and its crafting stations are there to repair gear.
            foreach (CraftingStation station in piece.GetComponentsInChildren<CraftingStation>())
            {
                station.m_craftRequireRoof = false;
                station.m_craftRequireFire = false;
            }

            // The gauntlet's portals only go between the arena and the one spot, so anything
            // can go through them, metal included, as through the game's stone portal.
            foreach (TeleportWorld portal in piece.GetComponentsInChildren<TeleportWorld>())
            {
                portal.m_allowAllItems = true;
            }

            // The spoils: room for a good haul, however small the piece it's in.
            Container container = piece.GetComponentInChildren<Container>();
            ZDO zdo = nview ? nview.GetZDO() : null;
            if (container && zdo != null && zdo.GetString(RoleKey) == ArenaLayout.RoleChest)
            {
                container.m_width = Mathf.Max(container.m_width, SpoilsWidth);
                container.m_height = Mathf.Max(container.m_height, SpoilsHeight);
                Inventory inventory = container.GetInventory();
                if (inventory != null)
                {
                    inventory.m_width = Mathf.Max(inventory.m_width, container.m_width);
                    inventory.m_height = Mathf.Max(inventory.m_height, container.m_height);
                }
            }
        }

        /// <summary>
        /// Repairs need the station at the item's recipe level, counted up to 4 (vanilla gets there
        /// with extensions such as the forge's anvils). Arena stations count as level 4, so every
        /// armory item can be repaired without building extensions.
        /// </summary>
        public const int StationLevel = 4;

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.GetLevel))]
        private static class StationAtFullLevel
        {
            private static void Postfix(CraftingStation __instance, ref int __result)
            {
                if (__result < StationLevel && IsArena(__instance.m_nview)) __result = StationLevel;
            }
        }

        [HarmonyPatch(typeof(Piece), nameof(Piece.Awake))]
        private static class PieceAwake
        {
            private static void Postfix(Piece __instance)
            {
                if (!IsProtected(__instance.m_nview)) return;
                Harden(__instance.gameObject);
                if (__instance.m_nview.GetZDO().GetString(RoleKey) == ArenaLayout.RoleTable) KnownArenas.Register(__instance.m_nview);
            }
        }

        /// <summary>
        /// Rain and strong wind put out a fire with no roof over it. The arena's fires burn on: the
        /// braziers are the warm spots in a blizzard, and the armory's torches stay lit.
        /// </summary>
        [HarmonyPatch(typeof(Fireplace), nameof(Fireplace.CheckWet))]
        private static class FiresStayLit
        {
            private static bool Prefix(Fireplace __instance)
            {
                if (!IsArena(__instance.m_nview)) return true;
                __instance.m_wet = false;
                return false;
            }
        }

        /// <summary>Hits on arena pieces do nothing: no damage, no damage numbers.</summary>
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Damage))]
        private static class NoHits
        {
            private static bool Prefix(WearNTear __instance) => !IsProtected(__instance.m_nview);
        }

        /// <summary>Covers the damage that doesn't come from hits: fire, rain, ash, snow.</summary>
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.ApplyDamage))]
        private static class NoDamage
        {
            private static bool Prefix(WearNTear __instance, ref bool __result)
            {
                if (!IsProtected(__instance.m_nview)) return true;
                __result = false;
                return false;
            }
        }

        /// <summary>Hammer removal; <c>arena clear</c> destroys pieces directly instead.</summary>
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Remove))]
        private static class NoRemove
        {
            private static bool Prefix(WearNTear __instance) => !IsProtected(__instance.m_nview);
        }
    }
}
