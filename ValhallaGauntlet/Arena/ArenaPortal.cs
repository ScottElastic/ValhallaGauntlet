using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// A way to the arena from somewhere else (the world's spawn, say). The armory has a portal
    /// (<see cref="ArenaLayout"/>), and <c>arena portal</c> puts up its other end where the host
    /// stands. Both are the game's own wooden portals, paired the game's way, by a tag they share
    /// (<see cref="ArenaPieces.PortalTag"/>), so the game does the travelling, near or far.
    /// Neither can be broken, taken down or retagged, and anything can go through them, metal
    /// included. There's one far end: putting up another takes the old one down.
    /// </summary>
    internal static class ArenaPortal
    {
        private const string Prefab = ArenaLayout.Portal;

        /// <summary>How far ahead of the player the far end goes up.</summary>
        private const float Ahead = 4f;

        /// <summary>
        /// The far end stays this far from the arena's walls: a fighter found that close outside them
        /// during a run is taken to have gone over them, and is put back in (see GauntletRun).
        /// </summary>
        public const float ClearOfArena = 40f;

        /// <summary><c>arena portal</c>: the far end of the armory's portal, a few metres ahead of the player, facing them.</summary>
        public static string Place()
        {
            Player player = Player.m_localPlayer;
            if (!player || !ZNetScene.instance) return "Load a world first.";
            if (!ZNet.instance.IsServer() && !SynchronizationManager.Instance.PlayerIsAdmin)
                return "Only the host or an admin can put up the gauntlet's portal.";

            GameObject prefab = ZNetScene.instance.GetPrefab(Prefab);
            if (!prefab) return $"There's no '{Prefab}' in this game to make the portal from.";

            Vector3 forward = player.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 spot = player.transform.position + forward * Ahead;
            if (KnownArenas.Near(spot, ClearOfArena))
                return $"That's at the arena (or within {ClearOfArena:0} m of its walls), which has its own portal, upstairs in the armory. " +
                       "Put this one up somewhere else (at the world's spawn, say).";
            if (ZoneSystem.instance.FindFloor(spot + Vector3.up * 2f, out float floor)) spot.y = floor;

            int removed = RemoveAll();

            // Facing the player: who comes through from the arena steps out where they stood.
            GameObject portal = Object.Instantiate(prefab, spot, Quaternion.LookRotation(-forward));
            ZDO zdo = portal.GetComponent<ZNetView>().GetZDO();
            zdo.Set(ArenaPieces.OuterPortalKey, 1);
            ArenaPieces.SetPortalTag(zdo);
            ArenaPieces.Harden(portal);

            string old = removed > 0 ? " The old one is gone." : "";
            Jotunn.Logger.LogInfo($"Put up the gauntlet's portal at {spot}.{old}");
            return $"Put up the gauntlet's portal here.{old} It takes you to the portal in the arena's armory, and back. " +
                   "An arena built before version 0.14.0 has none yet: type 'arena rebuild' near it.";
        }

        /// <summary><c>arena portal remove</c>.</summary>
        public static string Remove()
        {
            if (!Player.m_localPlayer || !ZNetScene.instance) return "Load a world first.";
            if (!ZNet.instance.IsServer() && !SynchronizationManager.Instance.PlayerIsAdmin)
                return "Only the host or an admin can take down the gauntlet's portal.";

            int removed = RemoveAll();
            return removed > 0 ? "Took down the gauntlet's portal. The armory's own stays." : "There's no gauntlet portal outside the arena.";
        }

        /// <summary>
        /// Takes down every far end this game knows of, loaded or not. Portals are kept on every
        /// game, wherever they are, so this finds them all.
        /// </summary>
        private static int RemoveAll()
        {
            var found = new List<ZDO>();
            int index = 0;
            while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(Prefab, found, ref index))
            {
            }

            int removed = 0;
            foreach (ZDO zdo in new HashSet<ZDO>(found))
            {
                if (!zdo.IsValid() || zdo.GetInt(ArenaPieces.OuterPortalKey) != 1) continue;
                ZNetView view = ZNetScene.instance.FindInstance(zdo);
                if (view)
                {
                    view.ClaimOwnership();
                    ZNetScene.instance.Destroy(view.gameObject);
                }
                else
                {
                    zdo.SetOwner(ZDOMan.GetSessionID());
                    ZDOMan.instance.DestroyZDO(zdo);
                }

                removed++;
            }

            return removed;
        }

        // ---- Patches, on every game

        /// <summary>The gauntlet's portals say where they go, and how to link them if they aren't.</summary>
        [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.GetHoverText))]
        private static class HoverText
        {
            private static void Postfix(TeleportWorld __instance, ref string __result)
            {
                ZNetView view = __instance.m_nview;
                bool armory = ArenaPieces.IsArena(view);
                if (!armory && !ArenaPieces.IsOuterPortal(view)) return;

                bool linked = __instance.HaveTarget();
                if (armory)
                {
                    __result = "Portal out of the gauntlet\n<size=14>" + (linked
                        ? "Walk through it to its other end, and come back the same way."
                        : $"It goes nowhere yet. The host puts up its other end (at the world's spawn, say) from the gauntlet panel: [{GauntletConfig.PanelKey.Value}], Arena Setup.") + "</size>";
                }
                else
                {
                    __result = "Portal to the Valhalla Gauntlet\n<size=14>" + (linked
                        ? "Walk through it to the arena's armory."
                        : $"It goes nowhere yet: the arena's armory needs its portal. The host rebuilds the arena from the gauntlet panel: [{GauntletConfig.PanelKey.Value}], Arena Setup.") + "</size>";
                }
            }
        }

        /// <summary>The game's portal lets you rename it, which would unpair it: not the gauntlet's.</summary>
        [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Interact))]
        private static class KeepTag
        {
            private static bool Prefix(TeleportWorld __instance, Humanoid human, bool hold, ref bool __result)
            {
                if (!ArenaPieces.IsProtected(__instance.m_nview)) return true;
                if (!hold && human == Player.m_localPlayer)
                    human.Message(MessageHud.MessageType.Center, "The gauntlet's portal keeps its name. Walk through it to travel.");
                __result = true;
                return false;
            }
        }
    }
}
