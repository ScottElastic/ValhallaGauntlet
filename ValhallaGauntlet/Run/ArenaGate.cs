using HarmonyLib;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The inner gate locks during waves. Both exterior leaves lock for the whole run.
    /// The lock is a flag on each gate's network object, honoured by every player's game.
    /// </summary>
    internal static class ArenaGate
    {
        public static readonly int LockedKey = "ValhallaGauntlet.Locked".GetStableHashCode();

        public static void Set(Door gate, bool open, bool locked)
        {
            ZNetView nview = gate ? gate.m_nview : null;
            if (!nview || !nview.IsValid()) return;

            ZDO zdo = nview.GetZDO();
            int state = zdo.GetInt(ZDOVars.s_state);
            // Rechecking a loaded door should cause no network changes in steady state.
            if (zdo.GetBool(LockedKey) == locked && (state != 0) == open) return;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            zdo.Set(LockedKey, locked);
            if (open && state == 0) zdo.Set(ZDOVars.s_state, 1);
            else if (!open && state != 0) zdo.Set(ZDOVars.s_state, 0);
        }

        public static bool IsLocked(Door gate)
        {
            ZNetView nview = gate ? gate.m_nview : null;
            return nview && nview.IsValid() && nview.GetZDO().GetBool(LockedKey);
        }

        public static bool IsOutside(Door gate)
        {
            string role = ArenaPieces.RoleOf(gate.m_nview);
            return role == ArenaLayout.RoleOutsideLeft || role == ArenaLayout.RoleOutsideRight;
        }

        private const string OutsideLocked = "The armory doors stay locked until the run ends.";

        // The owner may receive a use request that was sent just before the doors locked.
        [HarmonyPatch(typeof(Door), "RPC_UseDoor")]
        private static class LockedRequest
        {
            private static bool Prefix(Door __instance) =>
                !IsLocked(__instance) || !ArenaPieces.IsArena(__instance.m_nview);
        }

        [HarmonyPatch(typeof(Door), nameof(Door.GetHoverText))]
        private static class OutsideHover
        {
            private static void Postfix(Door __instance, ref string __result)
            {
                if (!IsOutside(__instance)) return;
                __result = IsLocked(__instance) ? OutsideLocked : "Armory entrance\n" + __result;
            }
        }

        [HarmonyPatch(typeof(Door), nameof(Door.Interact))]
        private static class LockedGate
        {
            private static bool Prefix(Door __instance, Humanoid character, bool hold, ref bool __result)
            {
                if (!ArenaPieces.IsArena(__instance.m_nview) || !IsLocked(__instance)) return true;
                if (!hold) character.Message(MessageHud.MessageType.Center, IsOutside(__instance)
                    ? OutsideLocked : "The gate stays shut until the wave is beaten.");
                __result = true;
                return false;
            }
        }
    }
}
