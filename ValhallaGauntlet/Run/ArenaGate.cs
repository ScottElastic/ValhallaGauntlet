using HarmonyLib;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The armory gate: open between waves, shut and locked while one is on, so nobody hides in
    /// the armory. The lock is a flag on the gate's network object, honoured by every player's game.
    /// </summary>
    internal static class ArenaGate
    {
        public static readonly int LockedKey = "ValhallaGauntlet.Locked".GetStableHashCode();

        public static void Set(Door gate, bool open, bool locked)
        {
            ZNetView nview = gate ? gate.m_nview : null;
            if (!nview || !nview.IsValid()) return;
            if (!nview.IsOwner()) nview.ClaimOwnership();

            ZDO zdo = nview.GetZDO();
            zdo.Set(LockedKey, locked);
            int state = zdo.GetInt(ZDOVars.s_state);
            if (open && state == 0) zdo.Set(ZDOVars.s_state, 1);
            else if (!open && state != 0) zdo.Set(ZDOVars.s_state, 0);
        }

        public static bool IsLocked(Door gate)
        {
            ZNetView nview = gate ? gate.m_nview : null;
            return nview && nview.IsValid() && nview.GetZDO().GetBool(LockedKey);
        }

        [HarmonyPatch(typeof(Door), nameof(Door.Interact))]
        private static class LockedGate
        {
            private static bool Prefix(Door __instance, Humanoid character, bool hold, ref bool __result)
            {
                if (hold || !ArenaPieces.IsArena(__instance.m_nview) || !IsLocked(__instance)) return true;
                character.Message(MessageHud.MessageType.Center, "The gate stays shut until the wave is beaten.");
                __result = true;
                return false;
            }
        }
    }
}
