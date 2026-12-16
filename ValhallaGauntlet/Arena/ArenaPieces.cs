using System.Reflection;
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

        /// <summary>A piece the round loop finds again (a wardrobe, the table), see <see cref="ArenaLayout"/>.</summary>
        public static readonly int RoleKey = "ValhallaGauntlet.Role".GetStableHashCode();

        /// <summary>On a locker's wardrobe and obliterator during a run: whose they are.</summary>
        public static readonly int OwnerKey = "ValhallaGauntlet.Owner".GetStableHashCode();

        // The build settings, stored on the table so the arena can be found and recomputed.
        public static readonly int CenterKey = "ValhallaGauntlet.Center".GetStableHashCode();
        public static readonly int YawKey = "ValhallaGauntlet.Yaw".GetStableHashCode();
        public static readonly int SegmentsKey = "ValhallaGauntlet.Segments".GetStableHashCode();
        public static readonly int RowsKey = "ValhallaGauntlet.Rows".GetStableHashCode();
        public static readonly int StationsKey = "ValhallaGauntlet.Stations".GetStableHashCode();

        /// <summary>The <see cref="ArenaLayout.Version"/> the arena was built to: 0 before there was one.</summary>
        public static readonly int LayoutKey = "ValhallaGauntlet.Layout".GetStableHashCode();

        /// <summary>Set (to 1) on the far end of the armory's portal (see <see cref="ArenaPortal"/>): kept intact too, but not part of the arena.</summary>
        public static readonly int OuterPortalKey = "ValhallaGauntlet.OuterPortal".GetStableHashCode();

        /// <summary>
        /// The tag the armory's portal and its far end share, which is how the game pairs portals.
        /// Nobody can change it on either.
        /// </summary>
        public const string PortalTag = "Valhalla Gauntlet";

        /// <summary>A locker's wardrobe holds at least this much (gear, food and spoils), whatever it's built from.</summary>
        private const int WardrobeWidth = 8;
        private const int WardrobeHeight = 4;

        public static bool IsArena(ZNetView nview)
        {
            if (!nview) return false;
            ZDO zdo = nview.GetZDO();
            return zdo != null && zdo.GetInt(ArenaKey) == 1;
        }

        /// <summary>An arena piece's role ("wardrobe:3", "table"), or "".</summary>
        public static string RoleOf(ZNetView nview)
        {
            ZDO zdo = nview ? nview.GetZDO() : null;
            return zdo != null && zdo.GetInt(ArenaKey) == 1 ? zdo.GetString(RoleKey) : "";
        }

        /// <summary>Whether <paramref name="role"/> is <paramref name="kind"/>'s, numbered: "wardrobe:3" is the wardrobe of station 3.</summary>
        public static bool TryNumbered(string role, string kind, out int number)
        {
            number = -1;
            if (string.IsNullOrEmpty(role) || role.Length <= kind.Length + 1 || !role.StartsWith(kind + ":")) return false;
            return int.TryParse(role.Substring(kind.Length + 1), out number) && number >= 0;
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
            string board = BoardText(role);
            if (board != null) zdo.Set(ZDOVars.s_text, board);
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

            // A locker's obliterator destroys outright: no coal or ore is left in it mid-run.
            foreach (Incinerator incinerator in piece.GetComponentsInChildren<Incinerator>())
            {
                incinerator.m_conversions?.Clear();
                incinerator.m_defaultResult = null;
            }

            string role = RoleOf(nview);
            SizeWardrobe(piece.GetComponentInChildren<Container>());

            // A sign says what this version says (an arena built by an older one may say something else).
            string board = BoardText(role);
            if (board != null && nview.IsOwner() && nview.GetZDO().GetString(ZDOVars.s_text) != board)
            {
                nview.GetZDO().Set(ZDOVars.s_text, board);
            }
        }

        /// <summary>Apply on creation AND before loading, independent of Piece/Container Awake order.</summary>
        internal static void SizeWardrobe(Container container)
        {
            if (!container) return;
            ZNetView view = container.m_nview;
            if (!view) view = container.m_rootObjectOverride
                ? container.m_rootObjectOverride.GetComponent<ZNetView>() : container.GetComponent<ZNetView>();
            if (!TryNumbered(RoleOf(view), ArenaLayout.RoleWardrobe, out _)) return;
            container.m_width = Mathf.Max(container.m_width, WardrobeWidth);
            container.m_height = Mathf.Max(container.m_height, WardrobeHeight);
            Inventory inventory = container.GetInventory();
            if (inventory == null) return;
            inventory.m_width = Mathf.Max(inventory.m_width, container.m_width);
            inventory.m_height = Mathf.Max(inventory.m_height, container.m_height);
        }

        [HarmonyPatch(typeof(Container), "Awake")]
        private static class WardrobeAwake
        {
            private static void Prefix(Container __instance) => SizeWardrobe(__instance);
            private static void Postfix(Container __instance) => SizeWardrobe(__instance);
        }

        [HarmonyPatch(typeof(Container), "Load")]
        private static class WardrobeLoad
        {
            private static void Prefix(Container __instance) => SizeWardrobe(__instance);
        }

        /// <summary>
        /// Repairs need the station at the item's recipe level, counted up to 4 (vanilla gets there
        /// with extensions such as the forge's anvils). Arena stations count as level 4, so every
        /// armory item can be repaired without building extensions.
        /// </summary>
        public const int StationLevel = 4;

        /// <summary>
        /// An upgrade to N stars needs the station at the recipe's level plus N - 1, so in a run the
        /// arena's stations count as level 8: every star of everything the armory hands out is in
        /// reach (the Deep North's gear, made at level 4, needs 7 for its last; the arena's own
        /// 8-star staves need 8).
        /// </summary>
        public const int RunStationLevel = 8;

        /// <summary>While the game notes the station levels a player knows, which a run leaves as they were.</summary>
        private static bool learning;

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.GetLevel))]
        private static class StationAtFullLevel
        {
            private static void Postfix(CraftingStation __instance, ref int __result)
            {
                int level = !learning && Run.RunSnapshot.ActiveRun != 0 ? RunStationLevel : StationLevel;
                if (__result < level && IsArena(__instance.m_nview)) __result = level;
            }
        }

        [HarmonyPatch(typeof(Player), "AddKnownStation")]
        private static class KnownLevelsUnchanged
        {
            private static void Prefix() => learning = true;

            private static void Finalizer() => learning = false;
        }

        [HarmonyPatch(typeof(Piece), nameof(Piece.Awake))]
        private static class PieceAwake
        {
            private static void Postfix(Piece __instance)
            {
                if (!IsProtected(__instance.m_nview)) return;
                Harden(__instance.gameObject);
                string role = __instance.m_nview.GetZDO().GetString(RoleKey);
                if (role == ArenaLayout.RoleTable) KnownArenas.Register(__instance.m_nview);
                if (role == ArenaLayout.RoleStationSign + ":2" && __instance.gameObject.activeInHierarchy)
                    __instance.StartCoroutine(AlignBlackForgeSign(__instance.transform, role));
            }
        }

        // Older arenas placed this board beside the forge. Align the loaded sign and its collider
        // on each peer without moving the saved network object or taking ownership of it.
        private static System.Collections.IEnumerator AlignBlackForgeSign(Transform board, string role)
        {
            // The table that establishes the arena's rotation can load after the sign.
            for (int attempt = 0; attempt < 12; attempt++)
            {
                yield return new WaitForSeconds(0.5f);
                var site = KnownArenas.SiteAt(board.position);
                if (site == null) continue;
                foreach (Placement p in site.Layout.Pieces)
                {
                    if (p.Role != role) continue;
                    Vector3 target = site.ToWorld(p.Position);
                    if (Vector3.Distance(board.position, target) < 3f) board.position = target;
                    yield break;
                }
                yield break;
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

        // Support loss and scripted destruction can bypass the ordinary damage pipeline.
        // Clear/rebuild and run clean-up remove network objects directly.
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Destroy), typeof(HitData), typeof(bool))]
        private static class KeepStructure
        {
            private static bool Prefix(WearNTear __instance) => !IsProtected(__instance.m_nview);
        }

        // The fighting floor is paved terrain, not a WearNTear piece. Guard the compiler
        // on its owner, including edits from a different peer. The builder levels directly.
        [HarmonyPatch(typeof(TerrainComp), nameof(TerrainComp.ApplyOperation))]
        private static class KeepGroundAtSource
        {
            // The player seeing the hit can have the table loaded before the terrain owner.
            private static bool Prefix(TerrainOp __0) =>
                !__0 || !KnownArenas.Near(__0.transform.position, __0.GetRadius());
        }

        [HarmonyPatch(typeof(TerrainComp), nameof(TerrainComp.DoOperation))]
        private static class KeepGround
        {
            private static bool Prefix(Vector3 __0, TerrainOp.Settings __2) =>
                ArenaBuilder.Leveling || !KnownArenas.Near(__0, __2.GetRadius());
        }

        [HarmonyPatch(typeof(TerrainModifier), nameof(TerrainModifier.Awake))]
        private static class KeepGroundLegacy
        {
            private static void Prefix(TerrainModifier __instance)
            {
                if (!KnownArenas.Near(__instance.transform.position, __instance.GetRadius())) return;
                __instance.m_level = __instance.m_smooth = __instance.m_paintCleared = false;
            }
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

        /// <summary>
        /// A locker's wardrobe and obliterator say whose they are: "Astrid's wardrobe". Between
        /// runs, and for a station nobody has, they're numbered.
        /// </summary>
        [HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
        private static class LockerNames
        {
            private static void Prefix(Container __instance)
            {
                string role = RoleOf(__instance.m_nview);
                string thing;
                if (TryNumbered(role, ArenaLayout.RoleWardrobe, out int station)) thing = "wardrobe";
                else if (TryNumbered(role, ArenaLayout.RoleObliterator, out station)) thing = "obliterator";
                else return;

                string owner = __instance.m_nview.GetZDO().GetString(OwnerKey);
                __instance.m_name = owner.Length > 0
                    ? $"{owner}'s {thing}"
                    : $"{char.ToUpperInvariant(thing[0])}{thing.Substring(1)} {station + 1}";
            }
        }

        /// <summary>
        /// Alternate use on a locker's obliterator pulls its lever for you, so it works however the
        /// lever stands against the wall: everything inside is gone. The lever still works too.
        /// </summary>
        [HarmonyPatch(typeof(Container), nameof(Container.Interact))]
        private static class ObliterateOnAltUse
        {
            // By position: the user, whether the key is held, and whether it's the alternate use.
            private static bool Prefix(Container __instance, Humanoid __0, bool __1, bool __2, ref bool __result)
            {
                if (!__2 || __1 || !TryNumbered(RoleOf(__instance.m_nview), ArenaLayout.RoleObliterator, out _)) return true;
                Incinerator incinerator = __instance.m_nview.GetComponentInChildren<Incinerator>(true);
                if (!incinerator || !incinerator.m_incinerateSwitch) return true;
                if (!__instance.m_nview.GetZDO().HasOwner()) __instance.m_nview.ClaimOwnership();
                __result = incinerator.m_incinerateSwitch.Interact(__0, false, false);
                return false;
            }
        }

        [HarmonyPatch(typeof(Container), nameof(Container.GetHoverText))]
        private static class ObliterateHint
        {
            private static void Postfix(Container __instance, ref string __result)
            {
                if (!TryNumbered(RoleOf(__instance.m_nview), ArenaLayout.RoleObliterator, out _)) return;
                __result = ArenaProps.Localize($"{__result}\n{ArenaProps.Key(true)} Obliterate everything inside");
            }
        }

        /// <summary>What one of the gauntlet's signs has on its board, from its role; null for anything else.</summary>
        internal static string BoardText(string role)
        {
            if (TryNumbered(role, ArenaLayout.RoleSign, out int curses)) return ArenaSigns.Title(curses);
            if (TryNumbered(role, ArenaLayout.RoleStationSign, out int station)) return StationSigns.Title(station);
            if (role == ArenaLayout.RoleEntranceSign) return "Armory";
            return role == ArenaLayout.RoleBukeSign ? "Buke Bucket" : null;
        }

        private static readonly FieldInfo signText = AccessTools.Field(typeof(Sign), "m_textWidget");

        /// <summary>
        /// Whether a curse sign's board is read from its <c>+z</c> side (false: from <c>-z</c>), from
        /// where its text faces. A world-space text is read looking along its forward.
        /// </summary>
        public static bool SignReadsFromFront(GameObject prefab)
        {
            Sign sign = prefab ? prefab.GetComponentInChildren<Sign>(true) : null;
            Component text = sign && signText != null ? signText.GetValue(sign) as Component : null;
            if (!text) return true;
            Vector3 readable = prefab.transform.InverseTransformDirection(-text.transform.forward);
            return readable.z >= 0f;
        }

        /// <summary>The curse signs can't be written on.</summary>
        [HarmonyPatch(typeof(Sign), nameof(Sign.Interact))]
        private static class SignsKeepTheirWords
        {
            // By position: the user and whether the key is held.
            private static bool Prefix(Sign __instance, Humanoid __0, bool __1, ref bool __result)
            {
                if (BoardText(RoleOf(__instance.m_nview)) == null) return true;
                if (!__1 && __0 == Player.m_localPlayer)
                    __0.Message(MessageHud.MessageType.Center, "The gauntlet's signs keep their words.");
                __result = false;
                return false;
            }
        }

        /// <summary>Looking at a curse or station sign shows what it explains (see <see cref="ArenaSigns"/>).</summary>
        [HarmonyPatch(typeof(Sign), nameof(Sign.GetHoverText))]
        private static class SignsExplain
        {
            private static void Postfix(Sign __instance, ref string __result)
            {
                if (TryNumbered(RoleOf(__instance.m_nview), ArenaLayout.RoleSign, out int n)) __result = ArenaSigns.Hover(n);
                else if (TryNumbered(RoleOf(__instance.m_nview), ArenaLayout.RoleStationSign, out int s)) __result = StationSigns.Hover(s);
                else if (RoleOf(__instance.m_nview) == ArenaLayout.RoleEntranceSign)
                    __result = "Armory\nThese doors lock for the whole run. Go through the inner gate to reach the rune stone.";
                else if (RoleOf(__instance.m_nview) == ArenaLayout.RoleBukeSign) __result = "Buke Bucket\nBukeperries clear your current food.";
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
