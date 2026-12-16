using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The arenas this game has loaded, known by their tables, which register as they load or are
    /// built. Any game can ask whether a point is in an armory (the break room) or in or near an
    /// arena (no wild spawns).
    /// </summary>
    internal static class KnownArenas
    {
        /// <summary>No point of an arena is further than this from its table, which stands in the armory (the biggest arena reaches about 140 m).</summary>
        private const float TableReach = 160f;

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
        public static bool InArmory(Vector3 position) => Any(position, 0f, site => site.InArmory(position));

        /// <summary>Whether a point is inside an arena this game has loaded, or within <paramref name="margin"/> of its walls.</summary>
        public static bool Near(Vector3 position, float margin) => Any(position, margin, site => site.Contains(position, margin));

        internal static bool NearWalls(Vector3 position, float margin) =>
            Any(position, margin, site => site.Layout.NearFootprint(site.ToLocal(position), margin));

        /// <summary>The arena a point is in (or within <paramref name="margin"/> of), of those this game has loaded, or null.</summary>
        public static ArenaSite SiteAt(Vector3 position, float margin = 0f)
        {
            ArenaSite found = null;
            Any(position, margin, site =>
            {
                if (!site.Contains(position, margin)) return false;
                found = site;
                return true;
            });
            return found;
        }

        private static bool Any(Vector3 position, float margin, Func<ArenaSite, bool> test)
        {
            for (int i = tables.Count - 1; i >= 0; i--)
            {
                Known known = tables[i];
                if (!known.Table || !known.Table.IsValid())
                {
                    tables.RemoveAt(i);
                    continue;
                }

                if (Utils.DistanceXZ(known.Table.transform.position, position) > TableReach + margin) continue;

                // The settings are written right after a new table is placed, so look again now and then.
                if (known.Site == null || Time.time >= known.Refresh)
                {
                    known.Site = ArenaSite.FromTable(known.Table);
                    known.Refresh = Time.time + RefreshSeconds;
                }

                if (known.Site != null && test(known.Site)) return true;
            }

            return false;
        }

        /// <summary>
        /// No wild creatures spawn in an arena or within <see cref="WildMargin"/> of its walls: the
        /// game's spawner passes over the spot, as it does for a spot it can't use. Wild creatures
        /// that spawned against the outside of the walls used to join a wave they couldn't reach.
        /// </summary>
        private const float WildMargin = 20f;

        [HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.IsSpawnPointGood))]
        private static class NoWildSpawns
        {
            private static void Postfix(ref Vector3 spawnPoint, ref bool __result)
            {
                if (__result && Near(spawnPoint, WildMargin)) __result = false;
            }
        }
    }
}
