using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The armory is the fighters' break room: on every game it counts as a warm shelter, so
    /// players in it get the game's Resting, and then Rested, between waves (the game wants a
    /// fire nearby and a roof overhead, and the armory has no roof). Its comfort pieces (a hearth,
    /// rugs, seats, banners: see <see cref="ArenaLayout"/>) set how long Rested lasts. Rain stays
    /// out of it too.
    ///
    /// Every game keeps a list of the arena tables it has loaded, to tell where the armories are.
    /// </summary>
    internal static class Breakroom
    {
        /// <summary>A table further than this from a point can't have it in its armory.</summary>
        private const float Reach = 60f;

        private const float RefreshSeconds = 5f;

        private sealed class Known
        {
            public ZNetView Table;
            public ArenaSite Site;
            public float Refresh;
        }

        private static readonly List<Known> tables = new List<Known>();

        /// <summary>An arena's table has loaded (or been built) on this game.</summary>
        public static void Register(ZNetView table)
        {
            if (!table || tables.Exists(k => k.Table == table)) return;
            tables.Add(new Known { Table = table });
        }

        /// <summary>Whether a point is inside the armory of an arena this game has loaded.</summary>
        public static bool InArmory(Vector3 position)
        {
            for (int i = tables.Count - 1; i >= 0; i--)
            {
                Known known = tables[i];
                if (!known.Table || !known.Table.IsValid())
                {
                    tables.RemoveAt(i);
                    continue;
                }

                if (Utils.DistanceXZ(known.Table.transform.position, position) > Reach) continue;

                // The settings are written right after a new table is placed, so look again now and then.
                if (known.Site == null || Time.time >= known.Refresh)
                {
                    known.Site = ArenaSite.FromTable(known.Table);
                    known.Refresh = Time.time + RefreshSeconds;
                }

                if (known.Site != null && known.Site.InArmory(position)) return true;
            }

            return false;
        }

        /// <summary>The game measures shelter about once a second; in the armory it's a full roof.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UpdateCover))]
        private static class Shelter
        {
            private static void Postfix(Player __instance)
            {
                if (__instance != Player.m_localPlayer || !InArmory(__instance.transform.position)) return;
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
                if (__instance == Player.m_localPlayer && InArmory(__instance.transform.position)) __instance.m_nearFireTimer = 0f;
            }
        }
    }
}
