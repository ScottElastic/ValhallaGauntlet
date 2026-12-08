using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The armory is the fighters' break room: on every game it counts as a warm shelter, so
    /// players in it get the game's Resting, and then Rested, between waves (the game wants a
    /// fire nearby and a roof overhead, and the armory has no roof). Its comfort pieces (a hearth,
    /// rugs, seats, banners: see <see cref="ArenaLayout"/>) set how long Rested lasts. Rain stays
    /// out of it too.
    ///
    /// Where the armories are comes from <see cref="KnownArenas"/>.
    /// </summary>
    internal static class Breakroom
    {
        /// <summary>The game measures shelter about once a second; in the armory it's a full roof.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UpdateCover))]
        private static class Shelter
        {
            private static void Postfix(Player __instance)
            {
                if (__instance != Player.m_localPlayer || !KnownArenas.InArmory(__instance.transform.position)) return;
                __instance.m_coverPercentage = 1f;
                __instance.m_underRoof = true;
            }
        }

        /// <summary>A fire's warmth reaches you through its heat area; the whole armory counts as near the hearth.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UpdateEnvStatusEffects))]
        private static class Warmth
        {
            private static void Prefix(Player __instance)
            {
                if (__instance == Player.m_localPlayer && KnownArenas.InArmory(__instance.transform.position)) __instance.m_nearFireTimer = 0f;
            }
        }
    }
}
